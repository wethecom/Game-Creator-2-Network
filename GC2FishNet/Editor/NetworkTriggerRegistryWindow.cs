#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using FishNet.Object;

namespace GameCreator.Editor.VisualScripting
{
    /// <summary>
    /// Editor window showing all NetworkObjects and their NetworkedTriggers.
    /// Scans project prefabs (like FishNet's DefaultPrefabsFinder) and optionally scene objects.
    /// Tools > GC2 FishNet > Trigger Registry
    /// </summary>
    public class NetworkTriggerRegistryWindow : EditorWindow
    {
        private enum ViewMode { Prefabs, Scene, Both }
        
        private Vector2 _scrollPosition;
        private string _searchFilter = "";
        private ViewMode _viewMode = ViewMode.Prefabs;
        private bool _showOnlyWithTriggers = true;
        private bool _showOnlyIssues = false;
        
        // Cached data
        private List<NetworkObjectEntry> _entries = new List<NetworkObjectEntry>();
        private HashSet<string> _duplicateNames = new HashSet<string>();
        private int _totalTriggers = 0;
        private int _issueCount = 0;
        
        private class NetworkObjectEntry
        {
            public GameObject GameObject;
            public string AssetPath; // null if scene object
            public bool IsPrefab;
            public List<TriggerInfo> Triggers = new List<TriggerInfo>();
            public bool Foldout = true;
        }
        
        private class TriggerInfo
        {
            public string Name;
            public int EntryIndex; // Index in NetworkedTrigger.Triggers list
            public GameCreator.Runtime.VisualScripting.NetworkedTrigger NetworkedTrigger;
            public GameCreator.Runtime.VisualScripting.Trigger Trigger;
            public bool IsDuplicate;
            public bool IsMissingName;
            public bool IsMissingTrigger;
        }
        
        [MenuItem("Tools/GC2 FishNet/Trigger Registry", false, 200)]
        public static void ShowWindow()
        {
            var window = GetWindow<NetworkTriggerRegistryWindow>("Trigger Registry");
            window.minSize = new Vector2(500, 300);
            window.RefreshData();
        }
        
        private void OnEnable()
        {
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            RefreshData();
        }
        
        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
        }
        
        private void OnHierarchyChanged()
        {
            if (_viewMode != ViewMode.Prefabs)
            {
                RefreshData();
                Repaint();
            }
        }
        
        private void OnFocus()
        {
            RefreshData();
        }
        
        private void RefreshData()
        {
            _entries.Clear();
            _duplicateNames.Clear();
            _totalTriggers = 0;
            _issueCount = 0;
            
            if (_viewMode == ViewMode.Prefabs || _viewMode == ViewMode.Both)
            {
                ScanPrefabs();
            }
            
            if (_viewMode == ViewMode.Scene || _viewMode == ViewMode.Both)
            {
                ScanScene();
            }
            
            // Sort entries
            _entries = _entries.OrderBy(e => e.GameObject.name).ToList();
            
            // Find duplicates within each prefab/object
            FindDuplicates();
        }
        
        private void ScanPrefabs()
        {
            // Find all prefabs with NetworkObject (like FishNet's DefaultPrefabsFinder)
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                
                if (prefab == null) continue;
                
                // Check for NetworkObject
                NetworkObject nob = prefab.GetComponent<NetworkObject>();
                if (nob == null) continue;
                
                // Check for NetworkedTrigger
                var networkedTriggers = prefab.GetComponentsInChildren<GameCreator.Runtime.VisualScripting.NetworkedTrigger>(true);
                
                var entry = new NetworkObjectEntry
                {
                    GameObject = prefab,
                    AssetPath = path,
                    IsPrefab = true
                };
                
                foreach (var nt in networkedTriggers)
                {
                    for (int i = 0; i < nt.Triggers.Count; i++)
                    {
                        var triggerEntry = nt.Triggers[i];
                        var info = new TriggerInfo
                        {
                            Name = triggerEntry.Name,
                            EntryIndex = i,
                            NetworkedTrigger = nt,
                            Trigger = triggerEntry.Trigger,
                            IsMissingName = string.IsNullOrEmpty(triggerEntry.Name),
                            IsMissingTrigger = triggerEntry.Trigger == null
                        };
                        
                        entry.Triggers.Add(info);
                        _totalTriggers++;
                    }
                }
                
                _entries.Add(entry);
            }
        }
        
        private void ScanScene()
        {
            var networkObjects = FindObjectsByType<NetworkObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            
            foreach (var nob in networkObjects)
            {
                // Skip if it's a prefab instance and we're showing both (avoid duplicates)
                if (_viewMode == ViewMode.Both)
                {
                    var prefabStatus = PrefabUtility.GetPrefabInstanceStatus(nob.gameObject);
                    if (prefabStatus == PrefabInstanceStatus.Connected)
                        continue;
                }
                
                var networkedTriggers = nob.GetComponentsInChildren<GameCreator.Runtime.VisualScripting.NetworkedTrigger>(true);
                
                var entry = new NetworkObjectEntry
                {
                    GameObject = nob.gameObject,
                    AssetPath = null,
                    IsPrefab = false
                };
                
                foreach (var nt in networkedTriggers)
                {
                    for (int i = 0; i < nt.Triggers.Count; i++)
                    {
                        var triggerEntry = nt.Triggers[i];
                        var info = new TriggerInfo
                        {
                            Name = triggerEntry.Name,
                            EntryIndex = i,
                            NetworkedTrigger = nt,
                            Trigger = triggerEntry.Trigger,
                            IsMissingName = string.IsNullOrEmpty(triggerEntry.Name),
                            IsMissingTrigger = triggerEntry.Trigger == null
                        };
                        
                        entry.Triggers.Add(info);
                        _totalTriggers++;
                    }
                }
                
                _entries.Add(entry);
            }
        }
        
        private void FindDuplicates()
        {
            foreach (var entry in _entries)
            {
                var nameCounts = new Dictionary<string, int>();
                
                foreach (var trigger in entry.Triggers)
                {
                    if (!string.IsNullOrEmpty(trigger.Name))
                    {
                        if (nameCounts.ContainsKey(trigger.Name))
                            nameCounts[trigger.Name]++;
                        else
                            nameCounts[trigger.Name] = 1;
                    }
                }
                
                foreach (var trigger in entry.Triggers)
                {
                    if (!string.IsNullOrEmpty(trigger.Name) && nameCounts[trigger.Name] > 1)
                    {
                        trigger.IsDuplicate = true;
                    }
                    
                    if (trigger.IsDuplicate || trigger.IsMissingName || trigger.IsMissingTrigger)
                        _issueCount++;
                }
            }
        }
        
        private void OnGUI()
        {
            DrawToolbar();
            DrawStats();
            DrawList();
        }
        
        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            
            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(55)))
            {
                RefreshData();
            }
            
            GUILayout.Space(5);
            
            // View mode
            EditorGUI.BeginChangeCheck();
            _viewMode = (ViewMode)EditorGUILayout.EnumPopup(_viewMode, EditorStyles.toolbarPopup, GUILayout.Width(70));
            if (EditorGUI.EndChangeCheck())
            {
                RefreshData();
            }
            
            GUILayout.Space(5);
            
            // Search
            EditorGUI.BeginChangeCheck();
            _searchFilter = EditorGUILayout.TextField(_searchFilter, EditorStyles.toolbarSearchField, GUILayout.Width(120));
            if (EditorGUI.EndChangeCheck())
            {
                Repaint();
            }
            
            GUILayout.Space(5);
            
            _showOnlyWithTriggers = GUILayout.Toggle(_showOnlyWithTriggers, "Has Triggers", EditorStyles.toolbarButton, GUILayout.Width(80));
            _showOnlyIssues = GUILayout.Toggle(_showOnlyIssues, "Issues", EditorStyles.toolbarButton, GUILayout.Width(50));
            
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }
        
        private void DrawStats()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            
            string sourceLabel = _viewMode == ViewMode.Prefabs ? "Prefabs" : 
                                 _viewMode == ViewMode.Scene ? "Scene Objects" : "All";
            GUILayout.Label($"{sourceLabel}: {_entries.Count}", EditorStyles.miniLabel);
            GUILayout.Label($"Triggers: {_totalTriggers}", EditorStyles.miniLabel);
            
            if (_issueCount > 0)
            {
                var oldColor = GUI.color;
                GUI.color = new Color(1f, 0.7f, 0.7f);
                GUILayout.Label($"Issues: {_issueCount}", EditorStyles.miniLabel);
                GUI.color = oldColor;
            }
            else
            {
                var oldColor = GUI.color;
                GUI.color = new Color(0.7f, 1f, 0.7f);
                GUILayout.Label("No Issues", EditorStyles.miniLabel);
                GUI.color = oldColor;
            }
            
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }
        
        private void DrawList()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            
            foreach (var entry in _entries)
            {
                if (!ShouldShowEntry(entry))
                    continue;
                
                DrawNetworkObjectEntry(entry);
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private bool ShouldShowEntry(NetworkObjectEntry entry)
        {
            if (_showOnlyWithTriggers && entry.Triggers.Count == 0)
                return false;
            
            if (_showOnlyIssues && !entry.Triggers.Any(t => t.IsDuplicate || t.IsMissingName || t.IsMissingTrigger))
                return false;
            
            if (!string.IsNullOrEmpty(_searchFilter))
            {
                string filter = _searchFilter.ToLower();
                
                if (entry.GameObject.name.ToLower().Contains(filter))
                    return true;
                
                if (entry.Triggers.Any(t => !string.IsNullOrEmpty(t.Name) && t.Name.ToLower().Contains(filter)))
                    return true;
                
                return false;
            }
            
            return true;
        }
        
        private void DrawNetworkObjectEntry(NetworkObjectEntry entry)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // Header
            EditorGUILayout.BeginHorizontal();
            
            bool hasTriggers = entry.Triggers.Count > 0;
            
            if (hasTriggers)
            {
                entry.Foldout = EditorGUILayout.Foldout(entry.Foldout, "", true);
                GUILayout.Space(-15);
            }
            
            // Icon for prefab vs scene
            var oldColor = GUI.color;
            GUI.color = entry.IsPrefab ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.9f, 0.6f);
            GUILayout.Label(entry.IsPrefab ? "◆" : "○", GUILayout.Width(14));
            GUI.color = oldColor;
            
            // Name - click to select
            if (GUILayout.Button(entry.GameObject.name, EditorStyles.boldLabel))
            {
                Selection.activeGameObject = entry.GameObject;
                EditorGUIUtility.PingObject(entry.GameObject);
            }
            
            GUILayout.FlexibleSpace();
            
            if (hasTriggers)
            {
                GUILayout.Label($"({entry.Triggers.Count})", EditorStyles.miniLabel);
            }
            
            EditorGUILayout.EndHorizontal();
            
            // Triggers list
            if (hasTriggers && entry.Foldout)
            {
                foreach (var trigger in entry.Triggers)
                {
                    DrawTriggerInfo(entry, trigger);
                }
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawTriggerInfo(NetworkObjectEntry entry, TriggerInfo info)
        {
            EditorGUILayout.BeginHorizontal();
            
            GUILayout.Space(24);
            
            // Status icon
            var oldColor = GUI.color;
            if (info.IsDuplicate)
            {
                GUI.color = new Color(1f, 0.6f, 0.2f);
                GUILayout.Label("⚠", GUILayout.Width(16));
            }
            else if (info.IsMissingName || info.IsMissingTrigger)
            {
                GUI.color = Color.red;
                GUILayout.Label("✗", GUILayout.Width(16));
            }
            else
            {
                GUI.color = Color.green;
                GUILayout.Label("✓", GUILayout.Width(16));
            }
            GUI.color = oldColor;
            
            // Editable name field
            EditorGUI.BeginChangeCheck();
            string newName = EditorGUILayout.TextField(info.Name, GUILayout.Width(120));
            if (EditorGUI.EndChangeCheck() && newName != info.Name)
            {
                SetTriggerName(entry, info, newName);
            }
            
            GUILayout.Space(5);
            
            // Arrow
            GUILayout.Label("→", GUILayout.Width(16));
            
            // Trigger reference - clickable to find
            if (info.IsMissingTrigger)
            {
                oldColor = GUI.color;
                GUI.color = Color.red;
                GUILayout.Label("Missing!", EditorStyles.miniLabel, GUILayout.Width(60));
                GUI.color = oldColor;
            }
            else if (info.Trigger != null)
            {
                // Clickable trigger name (blue to indicate clickable)
                var style = new GUIStyle(EditorStyles.miniLabel);
                style.normal.textColor = new Color(0.4f, 0.7f, 1f);
                if (GUILayout.Button(info.Trigger.name, style))
                {
                    Selection.activeGameObject = info.Trigger.gameObject;
                    EditorGUIUtility.PingObject(info.Trigger);
                }
                
                // Find button
                if (GUILayout.Button("☞", GUILayout.Width(20)))
                {
                    Selection.activeGameObject = info.Trigger.gameObject;
                    EditorGUIUtility.PingObject(info.Trigger);
                }
            }
            
            GUILayout.FlexibleSpace();
            
            // Issue labels
            if (info.IsDuplicate)
            {
                oldColor = GUI.color;
                GUI.color = new Color(1f, 0.6f, 0.2f);
                GUILayout.Label("DUPLICATE", EditorStyles.miniBoldLabel);
                GUI.color = oldColor;
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        private void SetTriggerName(NetworkObjectEntry entry, TriggerInfo info, string newName)
        {
            if (info.NetworkedTrigger == null) return;
            if (info.EntryIndex < 0 || info.EntryIndex >= info.NetworkedTrigger.Triggers.Count) return;
            
            // Record undo
            Undo.RecordObject(info.NetworkedTrigger, "Change Trigger Name");
            
            // Update the name
            info.NetworkedTrigger.Triggers[info.EntryIndex].Name = newName;
            info.Name = newName;
            
            // Mark dirty
            EditorUtility.SetDirty(info.NetworkedTrigger);
            
            // If prefab, save it
            if (entry.IsPrefab && !string.IsNullOrEmpty(entry.AssetPath))
            {
                PrefabUtility.SavePrefabAsset(entry.GameObject);
            }
            
            // Refresh to update duplicate detection
            RefreshData();
        }
    }
}
#endif
