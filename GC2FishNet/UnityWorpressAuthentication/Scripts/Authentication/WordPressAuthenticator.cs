using FishNet.Authenticating;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Logging;
using FishNet.Managing.Server;
using FishNet.Transporting;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace FishNet.Authentication.WordPress
{
    /// <summary>
    /// Authenticator that uses WordPress as the authentication backend.
    /// Players login via browser, receive a token, then use it to authenticate with the game server.
    /// </summary>
    [AddComponentMenu("FishNet/Authentication/WordPress Authenticator")]
    public class WordPressAuthenticator : Authenticator
    {
        #region Public.
        /// <summary>
        /// Called when authenticator has concluded a result for a connection.
        /// </summary>
        public override event Action<NetworkConnection, bool> OnAuthenticationResult;

        /// <summary>
        /// Called when the browser login process completes on the client.
        /// </summary>
        public event Action<bool, WordPressUserData> OnLoginComplete;

        /// <summary>
        /// Called when login status changes.
        /// </summary>
        public event Action<LoginStatus> OnLoginStatusChanged;

        /// <summary>
        /// Current login status.
        /// </summary>
        public LoginStatus CurrentStatus { get; private set; } = LoginStatus.NotStarted;

        /// <summary>
        /// The authenticated user data (client-side, after login).
        /// </summary>
        public WordPressUserData LocalUserData { get; private set; }

        /// <summary>
        /// Whether the local client has a valid token.
        /// </summary>
        public bool HasToken => !string.IsNullOrEmpty(_cachedToken);
        #endregion

        #region Serialized.
        [Header("WordPress Settings")]
        [Tooltip("Base URL of your WordPress site (e.g., https://your-site.com)")]
        [SerializeField]
        private string _wordPressUrl = "https://your-site.com";

        [Tooltip("Server API key from WordPress Game Auth settings. Only needed on server builds.")]
        [SerializeField]
        private string _serverApiKey = "";

        [Header("Polling Settings")]
        [Tooltip("How often to check if login is complete (seconds).")]
        [SerializeField]
        private float _pollInterval = 1.5f;

        [Tooltip("Maximum time to wait for login (seconds).")]
        [SerializeField]
        private float _loginTimeout = 300f;

        [Header("Token Storage")]
        [Tooltip("Save token to PlayerPrefs for auto-login.")]
        [SerializeField]
        private bool _saveToken = true;

        [Tooltip("PlayerPrefs key for storing the token.")]
        [SerializeField]
        private string _tokenPrefsKey = "GameAuthToken";

        [Header("Host Authentication")]
        [Tooltip("Allow host to bypass normal authentication.")]
        [SerializeField]
        private bool _allowHostAuthentication = true;
        #endregion

        #region Private.
        private string _cachedToken;
        private string _currentSessionId;
        private Coroutine _pollCoroutine;
        private static string _hostHash = string.Empty;
        
        /// <summary>
        /// Stores user data for each authenticated connection.
        /// Key is the connection's ClientId.
        /// </summary>
        private readonly Dictionary<int, WordPressUserDataFull> _connectionUserData = new();
        #endregion

        #region Constants.
        private const string API_INIT = "/wp-json/game-auth/v1/init";
        private const string API_STATUS = "/wp-json/game-auth/v1/status/";
        private const string API_VALIDATE = "/wp-json/game-auth/v1/validate";
        private const string API_REVOKE = "/wp-json/game-auth/v1/revoke";
        #endregion

        #region Initialization.
        public override void InitializeOnce(NetworkManager networkManager)
        {
            base.InitializeOnce(networkManager);

            // Load cached token
            if (_saveToken && PlayerPrefs.HasKey(_tokenPrefsKey))
            {
                _cachedToken = PlayerPrefs.GetString(_tokenPrefsKey);
            }

            // Client: Listen for connection state
            NetworkManager.ClientManager.OnClientConnectionState += ClientManager_OnClientConnectionState;

            // Server: Register broadcast handlers
            NetworkManager.ServerManager.RegisterBroadcast<WordPressAuthBroadcast>(OnAuthBroadcast, false);
            NetworkManager.ServerManager.RegisterBroadcast<HostAuthBroadcast>(OnHostAuthBroadcast, false);

            // Client: Register response handler
            NetworkManager.ClientManager.RegisterBroadcast<AuthResponseBroadcast>(OnAuthResponse);

            // Server: Handle connection state for host hash
            NetworkManager.ServerManager.OnServerConnectionState += ServerManager_OnServerConnectionState;
            
            // Server: Clean up user data when clients disconnect
            NetworkManager.ServerManager.OnRemoteConnectionState += ServerManager_OnRemoteConnectionState;
        }
        
        private void ServerManager_OnRemoteConnectionState(NetworkConnection conn, RemoteConnectionStateArgs args)
        {
            // Clean up user data when client disconnects
            if (args.ConnectionState == RemoteConnectionState.Stopped)
            {
                ClearUserData(conn);
            }
        }

        private void OnDestroy()
        {
            if (_pollCoroutine != null)
            {
                StopCoroutine(_pollCoroutine);
            }
        }
        #endregion

        #region Server Connection State.
        private void ServerManager_OnServerConnectionState(ServerConnectionStateArgs args)
        {
            // Generate/clear host hash based on server state
            if (args.ConnectionState == LocalConnectionState.Started)
            {
                _hostHash = GenerateSecureHash(32);
            }
            else
            {
                _hostHash = string.Empty;
            }
        }

        private string GenerateSecureHash(int length)
        {
            const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var result = new char[length];
            var random = new System.Security.Cryptography.RNGCryptoServiceProvider();
            var buffer = new byte[sizeof(uint)];

            for (int i = 0; i < length; i++)
            {
                random.GetBytes(buffer);
                uint num = BitConverter.ToUInt32(buffer, 0);
                result[i] = chars[(int)(num % (uint)chars.Length)];
            }

            random.Dispose();
            return new string(result);
        }
        #endregion

        #region Client - Login Flow.
        /// <summary>
        /// Start the browser login process. Call this before connecting to the server.
        /// </summary>
        public void StartBrowserLogin()
        {
            if (CurrentStatus == LoginStatus.WaitingForLogin)
            {
                NetworkManager.Log("Login already in progress.");
                return;
            }

            SetStatus(LoginStatus.InitializingSession);
            StartCoroutine(InitializeLoginSession());
        }

        /// <summary>
        /// Cancel the current login attempt.
        /// </summary>
        public void CancelLogin()
        {
            if (_pollCoroutine != null)
            {
                StopCoroutine(_pollCoroutine);
                _pollCoroutine = null;
            }

            _currentSessionId = null;
            SetStatus(LoginStatus.Cancelled);
        }

        /// <summary>
        /// Clear saved token and logout.
        /// </summary>
        public void Logout()
        {
            if (!string.IsNullOrEmpty(_cachedToken))
            {
                // Optionally revoke token on server
                StartCoroutine(RevokeToken(_cachedToken));
            }

            _cachedToken = null;
            LocalUserData = null;

            if (_saveToken)
            {
                PlayerPrefs.DeleteKey(_tokenPrefsKey);
                PlayerPrefs.Save();
            }

            SetStatus(LoginStatus.NotStarted);
        }

        private IEnumerator InitializeLoginSession()
        {
            string url = _wordPressUrl.TrimEnd('/') + API_INIT;

            using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, ""))
            {
                request.SetRequestHeader("Content-Type", "application/json");

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    NetworkManager.LogError($"Failed to initialize login session: {request.error}");
                    SetStatus(LoginStatus.Failed);
                    OnLoginComplete?.Invoke(false, null);
                    yield break;
                }

                var response = JsonUtility.FromJson<InitSessionResponse>(request.downloadHandler.text);

                if (!response.success)
                {
                    NetworkManager.LogError("Failed to create login session.");
                    SetStatus(LoginStatus.Failed);
                    OnLoginComplete?.Invoke(false, null);
                    yield break;
                }

                _currentSessionId = response.session_id;

                // Open browser
                Application.OpenURL(response.login_url);
                NetworkManager.Log($"Opening browser for login...");

                SetStatus(LoginStatus.WaitingForLogin);

                // Start polling
                _pollCoroutine = StartCoroutine(PollForAuthentication());
            }
        }

        private IEnumerator PollForAuthentication()
        {
            float elapsed = 0f;
            string url = _wordPressUrl.TrimEnd('/') + API_STATUS + _currentSessionId;

            while (elapsed < _loginTimeout)
            {
                yield return new WaitForSeconds(_pollInterval);
                elapsed += _pollInterval;

                using (UnityWebRequest request = UnityWebRequest.Get(url))
                {
                    yield return request.SendWebRequest();

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        // Check for specific error codes
                        if (request.responseCode == 410) // Gone - session expired
                        {
                            NetworkManager.LogError("Login session expired.");
                            SetStatus(LoginStatus.SessionExpired);
                            OnLoginComplete?.Invoke(false, null);
                            yield break;
                        }

                        // Other errors - continue polling
                        continue;
                    }

                    var response = JsonUtility.FromJson<StatusResponse>(request.downloadHandler.text);

                    if (response.status == "authenticated" || response.status == "consumed")
                    {
                        // Success!
                        _cachedToken = response.token;
                        LocalUserData = response.user;

                        if (_saveToken)
                        {
                            PlayerPrefs.SetString(_tokenPrefsKey, _cachedToken);
                            PlayerPrefs.Save();
                        }

                        NetworkManager.Log($"Login successful! Welcome {LocalUserData.display_name}");
                        SetStatus(LoginStatus.Authenticated);
                        OnLoginComplete?.Invoke(true, LocalUserData);
                        yield break;
                    }
                }
            }

            // Timeout
            NetworkManager.LogError("Login timed out.");
            SetStatus(LoginStatus.Timeout);
            OnLoginComplete?.Invoke(false, null);
        }

        private IEnumerator RevokeToken(string token)
        {
            string url = _wordPressUrl.TrimEnd('/') + API_REVOKE;
            string json = JsonUtility.ToJson(new TokenRequest { token = token });

            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");

                yield return request.SendWebRequest();
                // We don't really care about the result
            }
        }

        private void SetStatus(LoginStatus status)
        {
            CurrentStatus = status;
            OnLoginStatusChanged?.Invoke(status);
        }
        #endregion

        #region Client - Connection & Authentication.
        private void ClientManager_OnClientConnectionState(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState != LocalConnectionState.Started)
                return;

            // Try host authentication first
            if (_allowHostAuthentication && TryAuthenticateAsHost())
            {
                return;
            }

            // Send token authentication
            if (string.IsNullOrEmpty(_cachedToken))
            {
                NetworkManager.LogError("No authentication token. Call StartBrowserLogin() first.");
                return;
            }

            WordPressAuthBroadcast broadcast = new()
            {
                Token = _cachedToken
            };

            NetworkManager.ClientManager.Broadcast(broadcast);
        }

        private bool TryAuthenticateAsHost()
        {
            if (!_allowHostAuthentication)
                return false;

            // Host hash only exists if we're also the server
            if (string.IsNullOrEmpty(_hostHash))
                return false;

            HostAuthBroadcast broadcast = new()
            {
                Hash = _hostHash
            };

            NetworkManager.ClientManager.Broadcast(broadcast);
            return true;
        }

        private void OnAuthResponse(AuthResponseBroadcast response, Channel channel)
        {
            if (response.Success)
            {
                NetworkManager.Log("Server authentication successful!");
            }
            else
            {
                NetworkManager.LogError($"Server authentication failed: {response.Message}");
            }
        }
        #endregion

        #region Server - Validate Authentication.
        private void OnHostAuthBroadcast(NetworkConnection conn, HostAuthBroadcast broadcast, Channel channel)
        {
            if (!_allowHostAuthentication)
            {
                conn.Disconnect(true);
                return;
            }

            if (conn.IsAuthenticated)
            {
                conn.Disconnect(true);
                return;
            }

            bool valid = !string.IsNullOrEmpty(_hostHash) && broadcast.Hash == _hostHash;

            SendAuthResponse(conn, valid, valid ? "Host authenticated" : "Invalid host hash");
            OnAuthenticationResult?.Invoke(conn, valid);
        }

        private void OnAuthBroadcast(NetworkConnection conn, WordPressAuthBroadcast broadcast, Channel channel)
        {
            if (conn.IsAuthenticated)
            {
                conn.Disconnect(true);
                return;
            }

            // Validate token with WordPress
            StartCoroutine(ValidateTokenWithWordPress(conn, broadcast.Token));
        }

        private IEnumerator ValidateTokenWithWordPress(NetworkConnection conn, string token)
        {
            string url = _wordPressUrl.TrimEnd('/') + API_VALIDATE;
            string json = JsonUtility.ToJson(new TokenRequest { token = token });

            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("X-Game-Server-Key", _serverApiKey);

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    NetworkManager.LogError($"Failed to validate token: {request.error}");
                    SendAuthResponse(conn, false, "Validation server error");
                    OnAuthenticationResult?.Invoke(conn, false);
                    yield break;
                }

                var response = JsonUtility.FromJson<ValidateResponse>(request.downloadHandler.text);

                if (response.valid)
                {
                    // Store user data for this connection
                    _connectionUserData[conn.ClientId] = response.user;
                    NetworkManager.Log($"Player authenticated: {response.user.username} (ID: {response.user.id})");
                }

                SendAuthResponse(conn, response.valid, response.valid ? "Authenticated" : response.error);
                OnAuthenticationResult?.Invoke(conn, response.valid);
            }
        }

        private void SendAuthResponse(NetworkConnection conn, bool success, string message)
        {
            AuthResponseBroadcast response = new()
            {
                Success = success,
                Message = message
            };

            NetworkManager.ServerManager.Broadcast(conn, response, false);
        }
        #endregion

        #region Utility.
        /// <summary>
        /// Get the WordPress user data for a connection (server-side).
        /// Returns null if the connection doesn't have associated user data.
        /// </summary>
        public WordPressUserDataFull GetUserData(NetworkConnection conn)
        {
            if (conn == null)
                return null;
                
            _connectionUserData.TryGetValue(conn.ClientId, out WordPressUserDataFull userData);
            return userData;
        }
        
        /// <summary>
        /// Remove stored user data when a client disconnects.
        /// Call this from your disconnect handler.
        /// </summary>
        public void ClearUserData(NetworkConnection conn)
        {
            if (conn != null)
            {
                _connectionUserData.Remove(conn.ClientId);
            }
        }
        
        /// <summary>
        /// Remove stored user data by client ID.
        /// </summary>
        public void ClearUserData(int clientId)
        {
            _connectionUserData.Remove(clientId);
        }

        /// <summary>
        /// Set the WordPress URL at runtime.
        /// </summary>
        public void SetWordPressUrl(string url)
        {
            _wordPressUrl = url;
        }

        /// <summary>
        /// Set the server API key at runtime.
        /// </summary>
        public void SetServerApiKey(string key)
        {
            _serverApiKey = key;
        }
        #endregion
    }

    #region Enums.
    public enum LoginStatus
    {
        NotStarted,
        InitializingSession,
        WaitingForLogin,
        Authenticated,
        Failed,
        Timeout,
        SessionExpired,
        Cancelled
    }
    #endregion

    #region Data Classes.
    [Serializable]
    public class WordPressUserData
    {
        public int id;
        public string username;
        public string display_name;
        public string email;
    }

    [Serializable]
    public class WordPressUserMeta
    {
        public string[] roles;
        public string registered;
    }

    [Serializable]
    public class WordPressUserDataFull : WordPressUserData
    {
        public WordPressUserMeta meta;
    }
    #endregion

    #region API Response Classes.
    [Serializable]
    internal class InitSessionResponse
    {
        public bool success;
        public string session_id;
        public string login_url;
        public int expires_in;
    }

    [Serializable]
    internal class StatusResponse
    {
        public string status;
        public string token;
        public WordPressUserData user;
    }

    [Serializable]
    internal class ValidateResponse
    {
        public bool valid;
        public string error;
        public WordPressUserDataFull user;
    }

    [Serializable]
    internal class TokenRequest
    {
        public string token;
    }
    #endregion
}
