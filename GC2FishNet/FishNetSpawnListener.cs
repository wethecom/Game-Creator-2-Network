using System;
using UnityEngine;
using FishNet.Object;

namespace GameCreator.Runtime.FishNet
{
    /// <summary>
    /// Add this component to your NetworkObject prefab.
    /// Bridges FishNet callbacks to Game Creator 2 triggers.
    /// Handles late subscribers by invoking immediately if already spawned.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("FishNet/Game Creator/FishNet Spawn Listener")]
    public class FishNetSpawnListener : NetworkBehaviour
    {
        // Events (backing fields)
        private event Action<bool> _onSpawnedClient;
        private event Action _onSpawnedServer;
        
        /// <summary>
        /// Fired when this object spawns on the client. Parameter is true if local player owns this object.
        /// Late subscribers are invoked immediately if already spawned.
        /// </summary>
        public event Action<bool> OnSpawnedClient
        {
            add
            {
                _onSpawnedClient += value;
                // If already spawned on client, invoke immediately for late subscriber
                if (_clientSpawned && value != null)
                {
                    value.Invoke(IsOwner);
                }
            }
            remove => _onSpawnedClient -= value;
        }
        
        /// <summary>
        /// Fired when this object spawns on the server.
        /// Late subscribers are invoked immediately if already spawned.
        /// </summary>
        public event Action OnSpawnedServer
        {
            add
            {
                _onSpawnedServer += value;
                // If already spawned on server, invoke immediately for late subscriber
                if (_serverSpawned && value != null)
                {
                    value.Invoke();
                }
            }
            remove => _onSpawnedServer -= value;
        }
        
        /// <summary>
        /// Fired when this object despawns on the client. Parameter is true if local player owned this object.
        /// </summary>
        public event Action<bool> OnDespawnedClient;
        
        /// <summary>
        /// Fired when this object despawns on the server.
        /// </summary>
        public event Action OnDespawnedServer;
        
        /// <summary>
        /// Fired when ownership changes on the client. Parameter is true if local player now owns this object.
        /// </summary>
        public event Action<bool> OnOwnershipChangedClient;
        
        // State tracking
        private bool _clientSpawned;
        private bool _serverSpawned;
        private bool _wasOwnerOnSpawn;
        
        /// <summary>
        /// True if this is the local player's object (we own it).
        /// </summary>
        public bool IsLocalPlayer => IsOwner;
        
        /// <summary>
        /// True if spawned and initialized on the client.
        /// </summary>
        public bool IsSpawnedOnClient => _clientSpawned;
        
        /// <summary>
        /// True if spawned and initialized on the server.
        /// </summary>
        public bool IsSpawnedOnServer => _serverSpawned;
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            _clientSpawned = true;
            _wasOwnerOnSpawn = IsOwner;
            _onSpawnedClient?.Invoke(IsOwner);
        }
        
        public override void OnStartServer()
        {
            base.OnStartServer();
            _serverSpawned = true;
            _onSpawnedServer?.Invoke();
        }
        
        public override void OnStopClient()
        {
            // Use IsOwner if still valid, otherwise fall back to tracked value
            bool wasOwner = IsSpawned ? IsOwner : _wasOwnerOnSpawn;
            OnDespawnedClient?.Invoke(wasOwner);
            _clientSpawned = false;
            base.OnStopClient();
        }
        
        public override void OnStopServer()
        {
            OnDespawnedServer?.Invoke();
            _serverSpawned = false;
            base.OnStopServer();
        }
        
        public override void OnOwnershipClient(global::FishNet.Connection.NetworkConnection prevOwner)
        {
            base.OnOwnershipClient(prevOwner);
            _wasOwnerOnSpawn = IsOwner; // Update tracked ownership
            OnOwnershipChangedClient?.Invoke(IsOwner);
        }
    }
}
