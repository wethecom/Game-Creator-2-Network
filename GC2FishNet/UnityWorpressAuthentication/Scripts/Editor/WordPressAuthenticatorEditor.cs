#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace FishNet.Authentication.WordPress.Editing
{
    [CustomEditor(typeof(WordPressAuthenticator), true)]
    [CanEditMultipleObjects]
    public class WordPressAuthenticatorEditor : Editor
    {
        private SerializedProperty _wordPressUrl;
        private SerializedProperty _serverApiKey;
        private SerializedProperty _pollInterval;
        private SerializedProperty _loginTimeout;
        private SerializedProperty _saveToken;
        private SerializedProperty _tokenPrefsKey;
        private SerializedProperty _allowHostAuthentication;

        private bool _showServerSettings = true;
        private bool _showClientSettings = true;
        private bool _showAdvanced = false;

        private void OnEnable()
        {
            _wordPressUrl = serializedObject.FindProperty("_wordPressUrl");
            _serverApiKey = serializedObject.FindProperty("_serverApiKey");
            _pollInterval = serializedObject.FindProperty("_pollInterval");
            _loginTimeout = serializedObject.FindProperty("_loginTimeout");
            _saveToken = serializedObject.FindProperty("_saveToken");
            _tokenPrefsKey = serializedObject.FindProperty("_tokenPrefsKey");
            _allowHostAuthentication = serializedObject.FindProperty("_allowHostAuthentication");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // Script field
            GUI.enabled = false;
            EditorGUILayout.ObjectField("Script:", MonoScript.FromMonoBehaviour((WordPressAuthenticator)target), typeof(WordPressAuthenticator), false);
            GUI.enabled = true;

            EditorGUILayout.Space();

            // WordPress Settings
            EditorGUILayout.LabelField("WordPress Configuration", EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            
            EditorGUILayout.PropertyField(_wordPressUrl, new GUIContent("WordPress URL", "Base URL of your WordPress site"));
            
            // Validate URL
            if (!string.IsNullOrEmpty(_wordPressUrl.stringValue))
            {
                if (!_wordPressUrl.stringValue.StartsWith("http"))
                {
                    EditorGUILayout.HelpBox("URL should start with https:// or http://", MessageType.Warning);
                }
                else if (!_wordPressUrl.stringValue.StartsWith("https"))
                {
                    EditorGUILayout.HelpBox("Consider using HTTPS for production.", MessageType.Info);
                }
            }
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();

            // Server Settings
            _showServerSettings = EditorGUILayout.Foldout(_showServerSettings, "Server Settings", true, EditorStyles.foldoutHeader);
            if (_showServerSettings)
            {
                EditorGUI.indentLevel++;
                
                EditorGUILayout.PropertyField(_serverApiKey, new GUIContent("Server API Key", "Get this from WordPress > Settings > Game Auth"));
                
                if (string.IsNullOrEmpty(_serverApiKey.stringValue))
                {
                    EditorGUILayout.HelpBox("Server API Key is required for the game server to validate tokens.", MessageType.Warning);
                }
                
                EditorGUILayout.PropertyField(_allowHostAuthentication, new GUIContent("Allow Host Auth", "Allow host (server+client) to bypass authentication"));
                
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.Space();

            // Client Settings
            _showClientSettings = EditorGUILayout.Foldout(_showClientSettings, "Client Settings", true, EditorStyles.foldoutHeader);
            if (_showClientSettings)
            {
                EditorGUI.indentLevel++;
                
                EditorGUILayout.PropertyField(_pollInterval, new GUIContent("Poll Interval", "Seconds between status checks"));
                EditorGUILayout.PropertyField(_loginTimeout, new GUIContent("Login Timeout", "Maximum seconds to wait for login"));
                
                EditorGUILayout.Space();
                
                EditorGUILayout.PropertyField(_saveToken, new GUIContent("Remember Login", "Save token for automatic login"));
                
                if (_saveToken.boolValue)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(_tokenPrefsKey, new GUIContent("Storage Key"));
                    EditorGUI.indentLevel--;
                }
                
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.Space();

            // Advanced / Debug
            _showAdvanced = EditorGUILayout.Foldout(_showAdvanced, "Debug", true, EditorStyles.foldoutHeader);
            if (_showAdvanced)
            {
                EditorGUI.indentLevel++;
                
                if (Application.isPlaying)
                {
                    var auth = (WordPressAuthenticator)target;
                    
                    EditorGUILayout.LabelField("Status:", auth.CurrentStatus.ToString());
                    EditorGUILayout.LabelField("Has Token:", auth.HasToken.ToString());
                    
                    if (auth.LocalUserData != null)
                    {
                        EditorGUILayout.LabelField("User:", auth.LocalUserData.display_name);
                        EditorGUILayout.LabelField("User ID:", auth.LocalUserData.id.ToString());
                    }
                    
                    EditorGUILayout.Space();
                    
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Start Login"))
                    {
                        auth.StartBrowserLogin();
                    }
                    if (GUILayout.Button("Logout"))
                    {
                        auth.Logout();
                    }
                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    EditorGUILayout.HelpBox("Debug info available in Play Mode.", MessageType.Info);
                }
                
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.Space();

            // Help box with setup instructions
            EditorGUILayout.HelpBox(
                "Setup Instructions:\n" +
                "1. Install the Game Auth plugin on your WordPress site\n" +
                "2. Copy the Server API Key from WordPress > Settings > Game Auth\n" +
                "3. Set your WordPress URL above\n" +
                "4. Assign this authenticator to your ServerManager",
                MessageType.Info);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif
