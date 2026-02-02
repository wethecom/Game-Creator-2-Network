using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FishNet.Authentication.WordPress.Example
{
    /// <summary>
    /// Example UI manager demonstrating the WordPress authentication flow.
    /// Attach this to a Canvas with the required UI elements.
    /// </summary>
    public class LoginUIManager : MonoBehaviour
    {
        #region Serialized.
        [Header("References")]
        [SerializeField]
        private NetworkManager _networkManager;

        [SerializeField]
        private WordPressAuthenticator _authenticator;

        [Header("Panels")]
        [SerializeField]
        private GameObject _loginPanel;

        [SerializeField]
        private GameObject _waitingPanel;

        [SerializeField]
        private GameObject _authenticatedPanel;

        [SerializeField]
        private GameObject _connectingPanel;

        [Header("Login Panel")]
        [SerializeField]
        private Button _loginButton;

        [SerializeField]
        private TMP_Text _statusText;

        [Header("Waiting Panel")]
        [SerializeField]
        private Button _cancelButton;

        [SerializeField]
        private TMP_Text _waitingText;

        [Header("Authenticated Panel")]
        [SerializeField]
        private TMP_Text _welcomeText;

        [SerializeField]
        private Button _playButton;

        [SerializeField]
        private Button _logoutButton;

        [Header("Connecting Panel")]
        [SerializeField]
        private TMP_Text _connectingText;

        [Header("Server Settings")]
        [SerializeField]
        private string _serverAddress = "localhost";

        [SerializeField]
        private ushort _serverPort = 7777;
        #endregion

        #region Private.
        private float _waitingTimer;
        #endregion

        #region Unity Callbacks.
        private void Start()
        {
            // Setup button listeners
            _loginButton?.onClick.AddListener(OnLoginClicked);
            _cancelButton?.onClick.AddListener(OnCancelClicked);
            _playButton?.onClick.AddListener(OnPlayClicked);
            _logoutButton?.onClick.AddListener(OnLogoutClicked);

            // Subscribe to authenticator events
            if (_authenticator != null)
            {
                _authenticator.OnLoginStatusChanged += OnLoginStatusChanged;
                _authenticator.OnLoginComplete += OnLoginComplete;
            }

            // Subscribe to network events
            if (_networkManager != null)
            {
                _networkManager.ClientManager.OnClientConnectionState += OnClientConnectionState;
            }

            // Check if we already have a token
            if (_authenticator != null && _authenticator.HasToken)
            {
                ShowPanel(PanelType.Authenticated);
                UpdateWelcomeText();
            }
            else
            {
                ShowPanel(PanelType.Login);
            }
        }

        private void Update()
        {
            // Update waiting animation
            if (_waitingPanel != null && _waitingPanel.activeSelf && _waitingText != null)
            {
                _waitingTimer += Time.deltaTime;
                int dots = Mathf.FloorToInt(_waitingTimer % 4);
                _waitingText.text = "Waiting for login" + new string('.', dots);
            }
        }

        private void OnDestroy()
        {
            if (_authenticator != null)
            {
                _authenticator.OnLoginStatusChanged -= OnLoginStatusChanged;
                _authenticator.OnLoginComplete -= OnLoginComplete;
            }

            if (_networkManager != null)
            {
                _networkManager.ClientManager.OnClientConnectionState -= OnClientConnectionState;
            }
        }
        #endregion

        #region Button Handlers.
        private void OnLoginClicked()
        {
            _authenticator?.StartBrowserLogin();
        }

        private void OnCancelClicked()
        {
            _authenticator?.CancelLogin();
            ShowPanel(PanelType.Login);
            SetStatusText("Login cancelled.");
        }

        private void OnPlayClicked()
        {
            // Connect to game server
            ShowPanel(PanelType.Connecting);
            SetConnectingText("Connecting to server...");

            _networkManager.ClientManager.StartConnection(_serverAddress, _serverPort);
        }

        private void OnLogoutClicked()
        {
            _authenticator?.Logout();
            ShowPanel(PanelType.Login);
            SetStatusText("Logged out.");
        }
        #endregion

        #region Event Handlers.
        private void OnLoginStatusChanged(LoginStatus status)
        {
            switch (status)
            {
                case LoginStatus.NotStarted:
                    ShowPanel(PanelType.Login);
                    SetStatusText("");
                    break;

                case LoginStatus.InitializingSession:
                    SetStatusText("Initializing...");
                    break;

                case LoginStatus.WaitingForLogin:
                    ShowPanel(PanelType.Waiting);
                    _waitingTimer = 0f;
                    break;

                case LoginStatus.Authenticated:
                    ShowPanel(PanelType.Authenticated);
                    UpdateWelcomeText();
                    break;

                case LoginStatus.Failed:
                    ShowPanel(PanelType.Login);
                    SetStatusText("Login failed. Please try again.");
                    break;

                case LoginStatus.Timeout:
                    ShowPanel(PanelType.Login);
                    SetStatusText("Login timed out. Please try again.");
                    break;

                case LoginStatus.SessionExpired:
                    ShowPanel(PanelType.Login);
                    SetStatusText("Session expired. Please try again.");
                    break;

                case LoginStatus.Cancelled:
                    ShowPanel(PanelType.Login);
                    SetStatusText("Login cancelled.");
                    break;
            }
        }

        private void OnLoginComplete(bool success, WordPressUserData userData)
        {
            if (success)
            {
                Debug.Log($"Login complete! User: {userData.display_name}");
            }
            else
            {
                Debug.LogError("Login failed!");
            }
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            switch (args.ConnectionState)
            {
                case LocalConnectionState.Starting:
                    SetConnectingText("Connecting...");
                    break;

                case LocalConnectionState.Started:
                    SetConnectingText("Authenticating with server...");
                    // The authenticator will handle sending the token
                    // Once authenticated, you'd typically load your game scene
                    break;

                case LocalConnectionState.Stopping:
                    SetConnectingText("Disconnecting...");
                    break;

                case LocalConnectionState.Stopped:
                    // Check if we still have a token (disconnect vs auth failure)
                    if (_authenticator != null && _authenticator.HasToken)
                    {
                        ShowPanel(PanelType.Authenticated);
                        SetStatusText("Disconnected from server.");
                    }
                    else
                    {
                        ShowPanel(PanelType.Login);
                        SetStatusText("Authentication failed.");
                    }
                    break;
            }
        }
        #endregion

        #region UI Helpers.
        private enum PanelType
        {
            Login,
            Waiting,
            Authenticated,
            Connecting
        }

        private void ShowPanel(PanelType panel)
        {
            _loginPanel?.SetActive(panel == PanelType.Login);
            _waitingPanel?.SetActive(panel == PanelType.Waiting);
            _authenticatedPanel?.SetActive(panel == PanelType.Authenticated);
            _connectingPanel?.SetActive(panel == PanelType.Connecting);
        }

        private void SetStatusText(string text)
        {
            if (_statusText != null)
            {
                _statusText.text = text;
            }
        }

        private void SetConnectingText(string text)
        {
            if (_connectingText != null)
            {
                _connectingText.text = text;
            }
        }

        private void UpdateWelcomeText()
        {
            if (_welcomeText != null && _authenticator?.LocalUserData != null)
            {
                _welcomeText.text = $"Welcome, {_authenticator.LocalUserData.display_name}!";
            }
        }
        #endregion
    }
}
