#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using FishNet.Object;
using GameCreator.Runtime.Characters;
using GameCreator.Runtime.Characters.Network;

namespace GameCreator.Editor.Characters.Network
{
    [CustomEditor(typeof(NetworkedGC2Character))]
    public class NetworkedGC2CharacterEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();
            
            var networkedGC2 = target as NetworkedGC2Character;
            var character = networkedGC2.GetComponent<Character>();
            var networkObject = networkedGC2.GetComponent<NetworkObject>();
            
            bool hasNetworkedPlayer = character?.Player is NetworkedUnitPlayerDirectional;
            var networkAnimator = networkedGC2.GetComponent("NetworkAnimator");
            
            // Header
            Label header = new Label("Networked GC2 Character");
            header.style.fontSize = 14;
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.style.marginBottom = 10;
            root.Add(header);
            
            // Status
            root.Add(CreateStatus("Character", character != null));
            root.Add(CreateStatus("NetworkObject", networkObject != null));
            root.Add(CreateStatus("Networked Directional Player", hasNetworkedPlayer));
            
            // Trigger Helper check
            var triggerHelper = networkedGC2.GetComponent<GameCreator.Runtime.VisualScripting.NetworkTriggerHelper>();
            root.Add(CreateStatus("Trigger Helper", triggerHelper != null));
            
            if (triggerHelper == null)
            {
                Button addHelper = new Button(() => {
                    Undo.AddComponent<GameCreator.Runtime.VisualScripting.NetworkTriggerHelper>(networkedGC2.gameObject);
                });
                addHelper.text = "Add NetworkTriggerHelper";
                addHelper.style.marginTop = 5;
                root.Add(addHelper);
            }
            
            // Errors
            if (!hasNetworkedPlayer && character != null)
            {
                root.Add(CreateError("Set Player unit to 'Networked Directional' in Character component"));
            }
            
            if (networkAnimator != null)
            {
                root.Add(CreateError("Remove NetworkAnimator - conflicts with GC2"));
            }
            
            if (networkObject == null)
            {
                Button addNO = new Button(() => Undo.AddComponent<NetworkObject>(networkedGC2.gameObject));
                addNO.text = "Add NetworkObject";
                addNO.style.marginTop = 5;
                root.Add(addNO);
            }
            
            // Settings
            root.Add(CreateSeparator());
            root.Add(CreateHeader("Sync Settings"));
            root.Add(new PropertyField(serializedObject.FindProperty("_inputSyncRate"), "Input Rate (Hz)"));
            root.Add(new PropertyField(serializedObject.FindProperty("_positionSyncRate"), "Position Rate (Hz)"));
            root.Add(new PropertyField(serializedObject.FindProperty("_positionCorrectionThreshold"), "Correction Threshold"));
            
            root.Add(CreateSeparator());
            root.Add(CreateHeader("Dash (Non-Owners)"));
            root.Add(new PropertyField(serializedObject.FindProperty("_dashSpeed")));
            root.Add(new PropertyField(serializedObject.FindProperty("_dashGravity")));
            root.Add(new PropertyField(serializedObject.FindProperty("_dashDuration")));
            root.Add(new PropertyField(serializedObject.FindProperty("_dashFade")));
            
            root.Add(CreateSeparator());
            root.Add(new PropertyField(serializedObject.FindProperty("_debugMode"), "Debug Mode"));
            
            // Info
            root.Add(CreateInfo(
                "Automatically syncs:\n" +
                "• Movement input\n" +
                "• Jump (via Character.EventJump)\n" +
                "• Dash (via Dash.EventDashStart)\n\n" +
                "No GC2 modifications needed."
            ));
            
            return root;
        }
        
        private VisualElement CreateStatus(string name, bool ok)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 2 } };
            row.Add(new Label(ok ? "✓" : "✗") { style = { color = ok ? Color.green : Color.red, width = 20 } });
            row.Add(new Label(name));
            return row;
        }
        
        private VisualElement CreateHeader(string text)
        {
            return new Label(text) { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 5, marginBottom = 3 } };
        }
        
        private VisualElement CreateSeparator()
        {
            return new VisualElement { style = { height = 1, backgroundColor = new Color(0.3f, 0.3f, 0.3f), marginTop = 10, marginBottom = 10 } };
        }
        
        private VisualElement CreateError(string text)
        {
            var box = new HelpBox(text, HelpBoxMessageType.Error);
            box.style.marginTop = 5;
            return box;
        }
        
        private VisualElement CreateInfo(string text)
        {
            var box = new HelpBox(text, HelpBoxMessageType.Info);
            box.style.marginTop = 10;
            return box;
        }
    }
}
#endif
