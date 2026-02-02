#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using FishNet.Object;

namespace GameCreator.Editor.VisualScripting
{
    [CustomEditor(typeof(GameCreator.Runtime.VisualScripting.NetworkedTrigger))]
    public class NetworkedTriggerEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();
            
            var networkedTrigger = target as GameCreator.Runtime.VisualScripting.NetworkedTrigger;
            
            // Triggers list
            root.Add(CreateHeader("Triggers"));
            root.Add(new PropertyField(serializedObject.FindProperty("m_Triggers"), ""));
            
            root.Add(CreateInfo(
                "Add triggers with unique names.\n" +
                "Example: 'Jump', 'AimUp', 'AimDown', 'Attack'"
            ));
            
            // Check for NetworkObject
            var nob = networkedTrigger.GetComponentInParent<NetworkObject>();
            if (nob == null)
            {
                root.Add(CreateWarning("No NetworkObject found in parent hierarchy!"));
            }
            
            // Debug
            root.Add(CreateHeader("Debug"));
            root.Add(new PropertyField(serializedObject.FindProperty("m_DebugMode"), "Debug Mode"));
            
            // How it works
            root.Add(CreateHeader("How It Works"));
            root.Add(CreateInfo(
                "1. Add triggers to the list with unique names\n" +
                "2. NetworkTriggerHelper is auto-added if missing\n" +
                "3. When trigger fires locally, it syncs to all clients\n" +
                "4. Each client executes the correct trigger by name"
            ));
            
            return root;
        }
        
        private Label CreateHeader(string text)
        {
            return new Label(text) { 
                style = { 
                    unityFontStyleAndWeight = FontStyle.Bold, 
                    marginTop = 10, 
                    marginBottom = 5 
                } 
            };
        }
        
        private HelpBox CreateWarning(string text)
        {
            return new HelpBox(text, HelpBoxMessageType.Warning) { style = { marginTop = 5 } };
        }
        
        private HelpBox CreateInfo(string text)
        {
            return new HelpBox(text, HelpBoxMessageType.Info) { style = { marginTop = 5 } };
        }
    }
}
#endif
