using FishNet.Broadcast;

namespace FishNet.Authentication.WordPress
{
    /// <summary>
    /// Sent from client to server with the WordPress authentication token.
    /// </summary>
    public struct WordPressAuthBroadcast : IBroadcast
    {
        public string Token;
    }

    /// <summary>
    /// Sent from client to server for host authentication bypass.
    /// </summary>
    public struct HostAuthBroadcast : IBroadcast
    {
        public string Hash;
    }

    /// <summary>
    /// Sent from server to client with authentication result.
    /// </summary>
    public struct AuthResponseBroadcast : IBroadcast
    {
        public bool Success;
        public string Message;
    }
}
