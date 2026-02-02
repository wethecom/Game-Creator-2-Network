using System;
using System.Collections.Generic;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Variables;

namespace GameCreator.Runtime.FishNet
{
    [AddComponentMenu("Game Creator/Network/Networked Variables")]
    public class NetworkedVariables : MonoBehaviour
    {
        [Header("Network")]
        [SerializeField] private NetworkObject _networkObject;
        
        [Header("Name Variables")]
        [SerializeField] private LocalNameVariables _nameVariables;
        [SerializeField] private List<string> _nameVariablesToSync = new List<string>();
        
        [Header("List Variables")]
        [SerializeField] private LocalListVariables _listVariables;
        
        [Header("Settings")]
        [SerializeField] private bool _autoSync = false;
        [SerializeField] private bool _debugMode = false;
        
        private NetworkedVariablesHelper _helper;
        private bool _ready;
        
        public LocalNameVariables NameVariables => _nameVariables;
        public LocalListVariables ListVariables => _listVariables;
        public NetworkObject NetworkObject => _networkObject;
        
        // EDITOR: --------------------------------------------------------------------------------
        
        #if UNITY_EDITOR
        private void OnValidate()
        {
            if (_networkObject == null)
                _networkObject = GetComponentInParent<NetworkObject>();
            
            if (_networkObject != null)
            {
                if (_networkObject.GetComponent<NetworkedVariablesHelper>() == null)
                {
                    UnityEditor.Undo.AddComponent<NetworkedVariablesHelper>(_networkObject.gameObject);
                    Debug.Log($"[NetworkedVariables] Added NetworkedVariablesHelper to {_networkObject.name}");
                }
            }
        }
        #endif
        
        // INITIALIZATION: ------------------------------------------------------------------------
        
        private void Awake()
        {
            if (_networkObject == null)
            {
                Debug.LogError($"[NetworkedVariables] No NetworkObject assigned on {gameObject.name}");
                return;
            }
            
            _helper = _networkObject.GetComponent<NetworkedVariablesHelper>();
            if (_helper == null)
            {
                Debug.LogError($"[NetworkedVariables] No NetworkedVariablesHelper on '{_networkObject.name}'!");
                return;
            }
        }
        
        private void Start()
        {
            _ready = true;
            
            if (_autoSync)
            {
                if (_nameVariables != null)
                    _nameVariables.Register(OnNameChanged);
                if (_listVariables != null)
                    _listVariables.Register(OnListChanged);
            }
        }
        
        private void OnDestroy()
        {
            if (_autoSync)
            {
                if (_nameVariables != null)
                    _nameVariables.Unregister(OnNameChanged);
                if (_listVariables != null)
                    _listVariables.Unregister(OnListChanged);
            }
        }
        
        private void OnNameChanged(string varName)
        {
            if (!_ready || _helper == null || !_helper.CanSync) return;
            if (_nameVariablesToSync.Count > 0 && !_nameVariablesToSync.Contains(varName)) return;
            
            if (_debugMode) Debug.Log($"[NetworkedVariables] Auto-sync: {varName}");
            SyncNameVariable(varName);
        }
        
        private void OnListChanged(ListVariableRuntime.Change change, int index)
        {
            if (!_ready || _helper == null || !_helper.CanSync) return;
            
            if (_debugMode) Debug.Log($"[NetworkedVariables] Auto-sync list");
            SyncList();
        }
        
        // PUBLIC API ============================================================================
        
        public void SyncAllNameVariables()
        {
            if (_helper == null || !_helper.CanSync || _nameVariables == null) return;
            
            var data = GetNameData();
            if (data.Count == 0) return;
            
            if (_debugMode) Debug.Log($"[NetworkedVariables] Sync {data.Count} name vars");
            _helper.SendNameVariables(data);
        }
        
        public void SyncNameVariable(string varName)
        {
            if (_helper == null || !_helper.CanSync || _nameVariables == null) return;
            
            object val = _nameVariables.Get(varName);
            if (val == null) return;
            
            string ser = Serialize(val);
            if (ser == null) return;
            
            if (_debugMode) Debug.Log($"[NetworkedVariables] Sync {varName} = {ser}");
            _helper.SendNameVariable(varName, ser);
        }
        
        public void SyncList()
        {
            if (_helper == null || !_helper.CanSync || _listVariables == null) return;
            
            var data = GetListData();
            if (_debugMode) Debug.Log($"[NetworkedVariables] Sync {data.Count} list items");
            _helper.SendList(data);
        }
        
        public void SyncListIndex(int index)
        {
            if (_helper == null || !_helper.CanSync || _listVariables == null) return;
            if (index < 0 || index >= _listVariables.Count) return;
            
            object val = _listVariables.Get(index);
            if (val == null) return;
            
            string ser = Serialize(val);
            if (ser == null) return;
            
            _helper.SendListIndex(index, ser);
        }
        
        public void RequestSync()
        {
            if (_helper == null) return;
            if (_nameVariables != null) _helper.RequestNameVariables();
            if (_listVariables != null) _helper.RequestList();
        }
        
        // CALLED BY HELPER ======================================================================
        
        internal Dictionary<string, string> GetNameData()
        {
            var data = new Dictionary<string, string>();
            if (_nameVariables == null || _nameVariablesToSync.Count == 0) return data;
            
            foreach (string name in _nameVariablesToSync)
            {
                if (string.IsNullOrEmpty(name)) continue;
                if (!_nameVariables.Exists(name)) continue;
                
                object val = _nameVariables.Get(name);
                string ser = Serialize(val);
                if (ser != null) data[name] = ser;
            }
            return data;
        }
        
        internal List<string> GetListData()
        {
            var data = new List<string>();
            if (_listVariables == null) return data;
            
            for (int i = 0; i < _listVariables.Count; i++)
                data.Add(Serialize(_listVariables.Get(i)) ?? "null:");
            
            return data;
        }
        
        internal void ApplyNameVariables(Dictionary<string, string> data)
        {
            if (_nameVariables == null) return;
            
            if (_debugMode) Debug.Log($"[NetworkedVariables] Applying {data.Count} name variables");
            
            foreach (var kv in data)
            {
                object val = Deserialize(kv.Value);
                if (val != null) _nameVariables.Set(kv.Key, val);
            }
        }
        
        internal void ApplyNameVariable(string name, string ser)
        {
            if (_nameVariables == null) return;
            object val = Deserialize(ser);
            if (val != null)
            {
                _nameVariables.Set(name, val);
                if (_debugMode) Debug.Log($"[NetworkedVariables] Applied {name} = {val}");
            }
        }
        
        internal void ApplyList(List<string> data)
        {
            if (_listVariables == null) return;
            
            if (_debugMode) Debug.Log($"[NetworkedVariables] Applying {data.Count} list items");
            
            _listVariables.Clear();
            foreach (string ser in data)
            {
                object val = Deserialize(ser);
                if (val != null) _listVariables.Push(val);
            }
        }
        
        internal void ApplyListIndex(int index, string ser)
        {
            if (_listVariables == null || index < 0 || index >= _listVariables.Count) return;
            object val = Deserialize(ser);
            if (val != null) _listVariables.Set(index, val);
        }
        
        // SERIALIZATION =========================================================================
        
        private string Serialize(object v)
        {
            if (v == null) return "null:";
            return v switch
            {
                float f => $"f:{f}",
                int i => $"i:{i}",
                bool b => $"b:{(b ? "1" : "0")}",
                string s => $"s:{s}",
                double d => $"d:{d}",
                Vector3 v3 => $"v3:{v3.x},{v3.y},{v3.z}",
                Vector2 v2 => $"v2:{v2.x},{v2.y}",
                Color c => $"c:{c.r},{c.g},{c.b},{c.a}",
                _ => null
            };
        }
        
        private object Deserialize(string s)
        {
            if (string.IsNullOrEmpty(s) || s.StartsWith("null:")) return null;
            int c = s.IndexOf(':');
            if (c < 0) return null;
            
            string t = s.Substring(0, c + 1);
            string v = s.Substring(c + 1);
            
            return t switch
            {
                "f:" => float.TryParse(v, out float f) ? f : 0f,
                "i:" => int.TryParse(v, out int i) ? i : 0,
                "b:" => v == "1",
                "s:" => v,
                "d:" => double.TryParse(v, out double d) ? d : 0d,
                "v3:" => ParseV3(v),
                "v2:" => ParseV2(v),
                "c:" => ParseColor(v),
                _ => null
            };
        }
        
        private Vector3 ParseV3(string v)
        {
            var p = v.Split(',');
            if (p.Length != 3) return Vector3.zero;
            float.TryParse(p[0], out float x);
            float.TryParse(p[1], out float y);
            float.TryParse(p[2], out float z);
            return new Vector3(x, y, z);
        }
        
        private Vector2 ParseV2(string v)
        {
            var p = v.Split(',');
            if (p.Length != 2) return Vector2.zero;
            float.TryParse(p[0], out float x);
            float.TryParse(p[1], out float y);
            return new Vector2(x, y);
        }
        
        private Color ParseColor(string v)
        {
            var p = v.Split(',');
            if (p.Length != 4) return Color.white;
            float.TryParse(p[0], out float r);
            float.TryParse(p[1], out float g);
            float.TryParse(p[2], out float b);
            float.TryParse(p[3], out float a);
            return new Color(r, g, b, a);
        }
    }
}
