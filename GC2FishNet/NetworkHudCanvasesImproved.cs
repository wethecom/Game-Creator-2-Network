using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.Events;

namespace FishNet.Example
{
    /// <summary>
    /// Improved Network HUD with clear play mode selection and observer support.
    /// </summary>
    public class NetworkHudCanvasesImproved : MonoBehaviour
    {
        #region Types
        /// <summary>
        /// How the player wants to connect to the game.
        /// </summary>
        public enum PlayMode
        {
            /// <summary>Host a game and play (Server + Client with player spawn).</summary>
            Host,
            /// <summary>Join someone else's game (Client with player spawn).</summary>
            Join,
            /// <summary>Watch a game without playing (Client without player spawn).</summary>
            Spectate,
            /// <summary>Run a dedicated server (Server only, no player spawn).</summary>
            DedicatedServer
        }
        #endregion

        #region Serialized
        [Header("Auto-Start Settings")]
        [Tooltip("Enable to automatically connect on game start using the saved play mode.")]
        [SerializeField]
        private bool _autoStart = false;

        [Tooltip("The play mode to use when auto-starting (ignored if auto-start is disabled).")]
        [SerializeField]
        private PlayMode _autoStartMode = PlayMode.Host;

        [Tooltip("Remember the player's last choice and auto-start setting between sessions.")]
        [SerializeField]
        private bool _rememberChoice = true;

        [Header("Connection Settings")]
        [Tooltip("Default server address to connect to.")]
        [SerializeField]
        private string _defaultAddress = "localhost";

        [Tooltip("Default port to connect on.")]
        [SerializeField]
        private ushort _defaultPort = 7770;

        [Header("UI Settings")]
        [Tooltip("Show the Dedicated Server option in the menu (hidden in WebGL builds regardless).")]
        [SerializeField]
        private bool _showDedicatedServerOption = false;

        [Tooltip("Show the address/port fields in the menu.")]
        [SerializeField]
        private bool _showAddressFields = true;

        [Tooltip("Hide the menu after successfully connecting.")]
        [SerializeField]
        private bool _hideMenuOnConnect = true;

        [Tooltip("Key to toggle menu visibility after connecting.")]
        [SerializeField]
        private KeyCode _toggleMenuKey = KeyCode.Escape;

        [Header("Status Colors")]
        [SerializeField]
        private Color _disconnectedColor = new Color(0.8f, 0.2f, 0.2f);
        [SerializeField]
        private Color _connectingColor = new Color(0.9f, 0.7f, 0.1f);
        [SerializeField]
        private Color _connectedColor = new Color(0.2f, 0.8f, 0.2f);

        [Header("Events")]
        [Tooltip("Called when play mode changes. Use this to configure your player spawner.")]
        public UnityEvent<PlayMode> OnPlayModeChanged;
        #endregion

        #region Static Access
        /// <summary>
        /// The currently selected play mode. Check this from your player spawner
        /// to determine if a player should be spawned.
        /// </summary>
        public static PlayMode CurrentPlayMode { get; private set; } = PlayMode.Host;

        /// <summary>
        /// Returns true if the current play mode should spawn a player.
        /// Use this in your player spawning logic.
        /// </summary>
        public static bool ShouldSpawnPlayer => CurrentPlayMode == PlayMode.Host || CurrentPlayMode == PlayMode.Join;

        /// <summary>
        /// Returns true if we're in spectator/observer mode.
        /// </summary>
        public static bool IsSpectating => CurrentPlayMode == PlayMode.Spectate;

        /// <summary>
        /// Returns true if we're running as a dedicated server.
        /// </summary>
        public static bool IsDedicatedServer => CurrentPlayMode == PlayMode.DedicatedServer;
        #endregion

        #region Private
        private NetworkManager _networkManager;
        private LocalConnectionState _clientState = LocalConnectionState.Stopped;
        private LocalConnectionState _serverState = LocalConnectionState.Stopped;
        private bool _menuVisible = true;
        private PlayMode _selectedMode = PlayMode.Host;
        
        // Connection settings
        private string _serverAddress = "localhost";
        private string _portString = "7770";
        private ushort _port = 7770;

        // PlayerPrefs keys
        private const string PREF_AUTO_START = "NetworkHUD_AutoStart";
        private const string PREF_PLAY_MODE = "NetworkHUD_PlayMode";
        private const string PREF_ADDRESS = "NetworkHUD_Address";
        private const string PREF_PORT = "NetworkHUD_Port";

        // UI Layout
        private Rect _windowRect;
        private bool _initialized = false;
        #endregion

        #region Unity Callbacks
        private void Start()
        {
            _networkManager = FindFirstObjectByType<NetworkManager>();
            if (_networkManager == null)
            {
                Debug.LogError("NetworkHudCanvasesImproved: NetworkManager not found. HUD will not function.");
                return;
            }

            // Subscribe to connection events
            _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            _networkManager.ClientManager.OnClientConnectionState += OnClientConnectionState;

            // Initialize address and port from defaults
            _serverAddress = _defaultAddress;
            _port = _defaultPort;
            _portString = _defaultPort.ToString();

            // Load saved preferences
            if (_rememberChoice)
            {
                LoadPreferences();
            }
            else
            {
                _selectedMode = _autoStartMode;
            }

            CurrentPlayMode = _selectedMode;
            _initialized = true;

            // Auto-start if enabled
            if (_autoStart)
            {
                StartConnection(_selectedMode);
            }
        }

        private void OnDestroy()
        {
            if (_networkManager == null)
                return;

            _networkManager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            _networkManager.ClientManager.OnClientConnectionState -= OnClientConnectionState;
        }

        private void Update()
        {
            // Toggle menu visibility
            if (Input.GetKeyDown(_toggleMenuKey))
            {
                _menuVisible = !_menuVisible;
            }
        }

        private void OnGUI()
        {
            if (!_initialized || _networkManager == null)
                return;

            if (!_menuVisible)
            {
                DrawMinimizedUI();
                return;
            }

            // Scale UI for different resolutions
            Vector2 defaultResolution = new Vector2(1920f, 1080f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / defaultResolution.x, Screen.height / defaultResolution.y, 1));

            // Center the window
            float windowWidth = 280f;
            float windowHeight = GetWindowHeight();
            _windowRect = new Rect(
                (defaultResolution.x - windowWidth) / 2f,
                (defaultResolution.y - windowHeight) / 2f,
                windowWidth,
                windowHeight
            );

            _windowRect = GUI.Window(0, _windowRect, DrawMenuWindow, "");
        }
        #endregion

        #region UI Drawing
        private float GetWindowHeight()
        {
            float height = 280f; // Base height
            if (_showDedicatedServerOption && Application.platform != RuntimePlatform.WebGLPlayer)
                height += 50f;
            if (_showAddressFields)
                height += 70f; // Address and port fields
            if (IsConnected())
                height += 40f; // Disconnect button
            return height;
        }

        private void DrawMenuWindow(int windowId)
        {
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20,
                fixedHeight = 45f
            };

            GUIStyle statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter
            };

            GUIStyle checkboxStyle = new GUIStyle(GUI.skin.toggle)
            {
                fontSize = 16
            };

            GUILayout.Space(15f);

            // Title
            GUILayout.Label("MULTIPLAYER", titleStyle);
            GUILayout.Space(20f);

            // Connection buttons (only show if not connected)
            if (!IsConnected())
            {
                DrawConnectionButtons(buttonStyle);
            }
            else
            {
                DrawConnectedState(buttonStyle, statusStyle);
            }

            GUILayout.Space(15f);

            // Auto-start toggle
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            bool newAutoStart = GUILayout.Toggle(_autoStart, " Auto-start as: ", checkboxStyle);
            if (newAutoStart != _autoStart)
            {
                _autoStart = newAutoStart;
                SavePreferences();
            }

            // Mode dropdown for auto-start
            string[] modeNames = GetAvailableModeNames();
            int currentIndex = GetModeIndex(_selectedMode);
            int newIndex = GUILayout.SelectionGrid(currentIndex, modeNames, modeNames.Length, GUILayout.Width(140f));
            if (newIndex != currentIndex)
            {
                _selectedMode = GetModeFromIndex(newIndex);
                SavePreferences();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(15f);

            // Status indicator
            DrawStatusIndicator(statusStyle);

            GUILayout.Space(10f);

            // Help text
            GUIStyle helpStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Italic
            };
            GUILayout.Label($"Press [{_toggleMenuKey}] to toggle menu", helpStyle);
        }

        private void DrawConnectionButtons(GUIStyle buttonStyle)
        {
            // Address and port fields
            if (_showAddressFields)
            {
                DrawAddressFields();
                GUILayout.Space(10f);
            }

            // Host Button
            if (GUILayout.Button("🎮  Host Game", buttonStyle))
            {
                StartConnection(PlayMode.Host);
            }
            DrawModeDescription("Start a game that others can join. You play too.");

            GUILayout.Space(8f);

            // Join Button
            if (GUILayout.Button("🔗  Join Game", buttonStyle))
            {
                StartConnection(PlayMode.Join);
            }
            DrawModeDescription("Connect to someone else's game and play.");

            GUILayout.Space(8f);

            // Spectate Button
            if (GUILayout.Button("👁  Spectate", buttonStyle))
            {
                StartConnection(PlayMode.Spectate);
            }
            DrawModeDescription("Watch a game without playing.");

            // Dedicated Server Button (hidden on WebGL)
            if (_showDedicatedServerOption && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                GUILayout.Space(8f);
                if (GUILayout.Button("🖥  Dedicated Server", buttonStyle))
                {
                    StartConnection(PlayMode.DedicatedServer);
                }
                DrawModeDescription("Run a server without playing.");
            }
        }

        private void DrawAddressFields()
        {
            GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft
            };

            GUIStyle textFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft
            };

            // Server Address
            GUILayout.BeginHorizontal();
            GUILayout.Label("Address:", labelStyle, GUILayout.Width(65f));
            string newAddress = GUILayout.TextField(_serverAddress, textFieldStyle, GUILayout.Height(28f));
            if (newAddress != _serverAddress)
            {
                _serverAddress = newAddress;
                SavePreferences();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5f);

            // Port
            GUILayout.BeginHorizontal();
            GUILayout.Label("Port:", labelStyle, GUILayout.Width(65f));
            string newPortString = GUILayout.TextField(_portString, 5, textFieldStyle, GUILayout.Width(70f), GUILayout.Height(28f));
            if (newPortString != _portString)
            {
                _portString = newPortString;
                if (ushort.TryParse(_portString, out ushort parsedPort))
                {
                    _port = parsedPort;
                    SavePreferences();
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void DrawConnectedState(GUIStyle buttonStyle, GUIStyle statusStyle)
        {
            // Show current mode
            string modeText = CurrentPlayMode switch
            {
                PlayMode.Host => "🎮 Hosting Game",
                PlayMode.Join => "🔗 Playing",
                PlayMode.Spectate => "👁 Spectating",
                PlayMode.DedicatedServer => "🖥 Server Running",
                _ => "Connected"
            };

            GUIStyle connectedStyle = new GUIStyle(statusStyle)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };
            GUILayout.Label(modeText, connectedStyle);

            // Show address info
            GUIStyle addressStyle = new GUIStyle(statusStyle)
            {
                fontSize = 14
            };
            addressStyle.normal.textColor = Color.gray;

            string addressInfo = CurrentPlayMode switch
            {
                PlayMode.Host => $"Hosting on port {_port}",
                PlayMode.DedicatedServer => $"Server on port {_port}",
                _ => $"Connected to {_serverAddress}:{_port}"
            };
            GUILayout.Label(addressInfo, addressStyle);

            GUILayout.Space(15f);

            // Disconnect button
            GUIStyle disconnectStyle = new GUIStyle(buttonStyle);
            disconnectStyle.normal.textColor = _disconnectedColor;
            if (GUILayout.Button("Disconnect", disconnectStyle))
            {
                Disconnect();
            }
        }

        private void DrawModeDescription(string text)
        {
            GUIStyle descStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            descStyle.normal.textColor = Color.gray;
            GUILayout.Label(text, descStyle);
        }

        private void DrawStatusIndicator(GUIStyle statusStyle)
        {
            string statusText;
            Color statusColor;

            if (IsConnected())
            {
                statusText = "● Connected";
                statusColor = _connectedColor;
            }
            else if (IsConnecting())
            {
                statusText = "● Connecting...";
                statusColor = _connectingColor;
            }
            else
            {
                statusText = "● Disconnected";
                statusColor = _disconnectedColor;
            }

            GUIStyle coloredStatus = new GUIStyle(statusStyle);
            coloredStatus.normal.textColor = statusColor;
            GUILayout.Label(statusText, coloredStatus);
        }

        private void DrawMinimizedUI()
        {
            // Small status indicator in corner when menu is hidden
            Vector2 defaultResolution = new Vector2(1920f, 1080f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / defaultResolution.x, Screen.height / defaultResolution.y, 1));

            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };

            string modeIcon = CurrentPlayMode switch
            {
                PlayMode.Host => "🎮",
                PlayMode.Join => "🔗",
                PlayMode.Spectate => "👁",
                PlayMode.DedicatedServer => "🖥",
                _ => "?"
            };

            Color statusColor = IsConnected() ? _connectedColor : (IsConnecting() ? _connectingColor : _disconnectedColor);
            GUI.color = statusColor;
            GUI.Box(new Rect(10, 10, 40, 40), modeIcon, style);
            GUI.color = Color.white;
        }
        #endregion

        #region Connection Logic
        private void StartConnection(PlayMode mode)
        {
            if (_networkManager == null)
                return;

            CurrentPlayMode = mode;
            _selectedMode = mode;
            OnPlayModeChanged?.Invoke(mode);
            SavePreferences();

            // Apply address and port to the transport
            ApplyConnectionSettings();

            switch (mode)
            {
                case PlayMode.Host:
                    // Start server, then client will auto-connect
                    _networkManager.ServerManager.StartConnection();
                    _networkManager.ClientManager.StartConnection();
                    break;

                case PlayMode.Join:
                case PlayMode.Spectate:
                    // Just connect as client - spawning is handled by ShouldSpawnPlayer
                    _networkManager.ClientManager.StartConnection();
                    break;

                case PlayMode.DedicatedServer:
                    // Server only
                    _networkManager.ServerManager.StartConnection();
                    break;
            }

            Debug.Log($"NetworkHUD: Starting as {mode} (Address: {_serverAddress}:{_port}, ShouldSpawnPlayer: {ShouldSpawnPlayer})");
        }

        private void ApplyConnectionSettings()
        {
            // Get the transport and apply settings
            Transport transport = _networkManager.TransportManager.Transport;
            if (transport == null)
            {
                Debug.LogWarning("NetworkHUD: No transport found to apply connection settings.");
                return;
            }

            // Set client address (for connecting to servers)
            transport.SetClientAddress(_serverAddress);
            
            // Set port (used for both server and client)
            transport.SetPort(_port);
        }

        private void Disconnect()
        {
            if (_networkManager == null)
                return;

            // Stop both server and client
            if (_serverState != LocalConnectionState.Stopped)
                _networkManager.ServerManager.StopConnection(true);

            if (_clientState != LocalConnectionState.Stopped)
                _networkManager.ClientManager.StopConnection();

            _menuVisible = true;
        }

        private bool IsConnected()
        {
            return _clientState == LocalConnectionState.Started ||
                   _serverState == LocalConnectionState.Started;
        }

        private bool IsConnecting()
        {
            return _clientState == LocalConnectionState.Starting ||
                   _serverState == LocalConnectionState.Starting;
        }
        #endregion

        #region Event Handlers
        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            _serverState = args.ConnectionState;

            if (_hideMenuOnConnect && args.ConnectionState == LocalConnectionState.Started)
            {
                _menuVisible = false;
            }

            if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                _menuVisible = true;
            }
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            _clientState = args.ConnectionState;

            if (_hideMenuOnConnect && args.ConnectionState == LocalConnectionState.Started)
            {
                _menuVisible = false;
            }

            if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                _menuVisible = true;
            }
        }
        #endregion

        #region Preferences
        private void SavePreferences()
        {
            if (!_rememberChoice)
                return;

            PlayerPrefs.SetInt(PREF_AUTO_START, _autoStart ? 1 : 0);
            PlayerPrefs.SetInt(PREF_PLAY_MODE, (int)_selectedMode);
            PlayerPrefs.SetString(PREF_ADDRESS, _serverAddress);
            PlayerPrefs.SetInt(PREF_PORT, _port);
            PlayerPrefs.Save();
        }

        private void LoadPreferences()
        {
            if (PlayerPrefs.HasKey(PREF_AUTO_START))
            {
                _autoStart = PlayerPrefs.GetInt(PREF_AUTO_START) == 1;
            }

            if (PlayerPrefs.HasKey(PREF_PLAY_MODE))
            {
                _selectedMode = (PlayMode)PlayerPrefs.GetInt(PREF_PLAY_MODE);
            }
            else
            {
                _selectedMode = _autoStartMode;
            }

            if (PlayerPrefs.HasKey(PREF_ADDRESS))
            {
                _serverAddress = PlayerPrefs.GetString(PREF_ADDRESS);
            }

            if (PlayerPrefs.HasKey(PREF_PORT))
            {
                _port = (ushort)PlayerPrefs.GetInt(PREF_PORT);
                _portString = _port.ToString();
            }
        }
        #endregion

        #region Helper Methods
        private string[] GetAvailableModeNames()
        {
            if (_showDedicatedServerOption && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                return new[] { "Host", "Join", "Spectate", "Server" };
            }
            return new[] { "Host", "Join", "Spectate" };
        }

        private int GetModeIndex(PlayMode mode)
        {
            return mode switch
            {
                PlayMode.Host => 0,
                PlayMode.Join => 1,
                PlayMode.Spectate => 2,
                PlayMode.DedicatedServer => 3,
                _ => 0
            };
        }

        private PlayMode GetModeFromIndex(int index)
        {
            return index switch
            {
                0 => PlayMode.Host,
                1 => PlayMode.Join,
                2 => PlayMode.Spectate,
                3 => PlayMode.DedicatedServer,
                _ => PlayMode.Host
            };
        }
        #endregion

        #region Public API
        /// <summary>
        /// Gets or sets the server address.
        /// </summary>
        public string ServerAddress
        {
            get => _serverAddress;
            set
            {
                _serverAddress = value;
                SavePreferences();
            }
        }

        /// <summary>
        /// Gets or sets the server port.
        /// </summary>
        public ushort Port
        {
            get => _port;
            set
            {
                _port = value;
                _portString = value.ToString();
                SavePreferences();
            }
        }

        /// <summary>
        /// Programmatically start a connection with the specified mode.
        /// </summary>
        public void Connect(PlayMode mode)
        {
            StartConnection(mode);
        }

        /// <summary>
        /// Programmatically start a connection with the specified mode, address, and port.
        /// </summary>
        public void Connect(PlayMode mode, string address, ushort port)
        {
            _serverAddress = address;
            _port = port;
            _portString = port.ToString();
            StartConnection(mode);
        }

        /// <summary>
        /// Programmatically disconnect.
        /// </summary>
        public void DisconnectFromServer()
        {
            Disconnect();
        }

        /// <summary>
        /// Show or hide the menu.
        /// </summary>
        public void SetMenuVisible(bool visible)
        {
            _menuVisible = visible;
        }
        #endregion
    }
}
