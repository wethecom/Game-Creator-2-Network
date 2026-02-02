#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

namespace GameCreator.Editor.Characters.Network
{
    /// <summary>
    /// Editor tool to check patch status and restore original Character.cs if needed.
    /// 
    /// SETUP: Replace your GC2 Character.cs with the provided patched version.
    /// Location: Plugins/GameCreator/Packages/Core/Runtime/Characters/Components/Character.cs
    /// </summary>
    public static class GC2NetworkPatcher
    {
        private const string PATCH_MARKER = "// [GC2_FISHNET_PATCH]";
        private const string BACKUP_EXTENSION = ".gc2backup";
        
        [MenuItem("Tools/GC2 FishNet/Check Patch Status", false, 100)]
        public static void CheckPatchStatus()
        {
            string characterPath = FindCharacterCS();
            if (string.IsNullOrEmpty(characterPath))
            {
                EditorUtility.DisplayDialog("GC2 FishNet", 
                    "Could not find Character.cs!\n\nMake sure Game Creator 2 is installed.", "OK");
                return;
            }
            
            string content = File.ReadAllText(characterPath);
            bool isPatched = content.Contains(PATCH_MARKER);
            string backupPath = characterPath + BACKUP_EXTENSION;
            bool hasBackup = File.Exists(backupPath);
            
            string status = isPatched ? "✓ PATCHED" : "✗ NOT PATCHED";
            string backup = hasBackup ? "✓ Backup exists" : "○ No backup";
            
            string message = $"Character.cs Status: {status}\n{backup}\n\nPath:\n{characterPath}";
            
            if (!isPatched)
            {
                message += "\n\n" +
                    "To patch:\n" +
                    "1. Download the patched Character.cs\n" +
                    "2. Replace your GC2 Character.cs with it\n" +
                    "3. (Optional) Keep original as backup";
            }
            
            EditorUtility.DisplayDialog("GC2 FishNet", message, "OK");
        }
        
        [MenuItem("Tools/GC2 FishNet/Create Backup of Character.cs", false, 101)]
        public static void CreateBackup()
        {
            string characterPath = FindCharacterCS();
            if (string.IsNullOrEmpty(characterPath))
            {
                EditorUtility.DisplayDialog("GC2 FishNet", 
                    "Could not find Character.cs!", "OK");
                return;
            }
            
            string backupPath = characterPath + BACKUP_EXTENSION;
            
            if (File.Exists(backupPath))
            {
                if (!EditorUtility.DisplayDialog("GC2 FishNet", 
                    "Backup already exists. Overwrite?", "Yes", "No"))
                {
                    return;
                }
            }
            
            File.Copy(characterPath, backupPath, true);
            
            EditorUtility.DisplayDialog("GC2 FishNet", 
                $"Backup created!\n\n{Path.GetFileName(backupPath)}", "OK");
            
            Debug.Log($"[GC2 FishNet] Backup created: {backupPath}");
        }
        
        [MenuItem("Tools/GC2 FishNet/Restore Original Character.cs", false, 102)]
        public static void RestoreOriginal()
        {
            string characterPath = FindCharacterCS();
            if (string.IsNullOrEmpty(characterPath))
            {
                EditorUtility.DisplayDialog("GC2 FishNet", 
                    "Could not find Character.cs!", "OK");
                return;
            }
            
            string backupPath = characterPath + BACKUP_EXTENSION;
            
            if (!File.Exists(backupPath))
            {
                EditorUtility.DisplayDialog("GC2 FishNet", 
                    "No backup found!\n\n" +
                    "You may need to reimport Game Creator 2 to restore the original.", "OK");
                return;
            }
            
            if (!EditorUtility.DisplayDialog("GC2 FishNet", 
                "Restore original Character.cs from backup?\n\n" +
                "This will remove network functionality.", "Restore", "Cancel"))
            {
                return;
            }
            
            File.Copy(backupPath, characterPath, true);
            File.Delete(backupPath);
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog("GC2 FishNet", 
                "Character.cs restored to original!\n\nNetwork features disabled.", "OK");
            
            Debug.Log("[GC2 FishNet] Character.cs restored from backup");
        }
        
        [MenuItem("Tools/GC2 FishNet/Show Character.cs Location", false, 103)]
        public static void ShowLocation()
        {
            string characterPath = FindCharacterCS();
            if (string.IsNullOrEmpty(characterPath))
            {
                EditorUtility.DisplayDialog("GC2 FishNet", 
                    "Could not find Character.cs!", "OK");
                return;
            }
            
            // Select in project
            var asset = AssetDatabase.LoadAssetAtPath<MonoScript>(characterPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
            
            Debug.Log($"[GC2 FishNet] Character.cs location: {characterPath}");
        }
        
        // Find Character.cs in the project
        public static string FindCharacterCS()
        {
            string[] guids = AssetDatabase.FindAssets("Character t:Script");
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                
                if (path.Contains("GameCreator") && 
                    path.Contains("Characters") &&
                    path.EndsWith("Character.cs") &&
                    !path.Contains("Network") &&
                    !path.Contains("Networked"))
                {
                    string content = File.ReadAllText(path);
                    if (content.Contains("public class Character : MonoBehaviour, ISpatialHash"))
                    {
                        return path;
                    }
                }
            }
            
            return null;
        }
        
        public static bool IsPatched()
        {
            string path = FindCharacterCS();
            if (string.IsNullOrEmpty(path)) return false;
            
            string content = File.ReadAllText(path);
            return content.Contains(PATCH_MARKER);
        }
    }
}
#endif
