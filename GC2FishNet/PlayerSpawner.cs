using System.Collections.Generic;
using UnityEngine;
using FishNet;
using FishNet.Object;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using GameCreator.Runtime.Characters;

namespace GameCreator.Runtime.Characters.Network
{
    /// <summary>
    /// Spawns networked GC2 Characters for connecting players.
    /// Handles spawn points, late joiners, and observer mode.
    /// </summary>
    [AddComponentMenu("Game Creator/Network/Player Spawner")]
    public class PlayerSpawner : MonoBehaviour
    {
        // SERIALIZED FIELDS: ---------------------------------------------------------------------
        
        [Header("Player Prefab")]
        [SerializeField, Tooltip("The player prefab with Character + NetworkObject + NetworkedGC2Character")]
        private NetworkObject _playerPrefab;
        
        [Header("Spawn Points")]
        [SerializeField, Tooltip("Available spawn points. If empty, spawns at this transform.")]
        private Transform[] _spawnPoints;
        
        [SerializeField, Tooltip("How to select spawn points")]
        private SpawnMode _spawnMode = SpawnMode.RoundRobin;
        
        [Header("Options")]
        [SerializeField, Tooltip("Spawn player automatically when client connects")]
        private bool _autoSpawn = true;

        [SerializeField, Tooltip("Delay before spawning (seconds)")]
        private float _spawnDelay = 0.1f;
        
        [Header("Debug")]
        [SerializeField] private bool _debugMode = false;
        
        // ENUMS: ---------------------------------------------------------------------------------
        
        public enum SpawnMode
        {
            RoundRobin,     // Cycle through spawn points
            Random,         // Random spawn point
            FirstAvailable  // First unoccupied spawn point
        }
        
        // PRIVATE FIELDS: ------------------------------------------------------------------------
        
        private NetworkManager _networkManager;
        private Dictionary<NetworkConnection, NetworkObject> _spawnedPlayers = new Dictionary<NetworkConnection, NetworkObject>();
        private int _roundRobinIndex = 0;
        private HashSet<int> _occupiedSpawnPoints = new HashSet<int>();
        
        // PROPERTIES: ----------------------------------------------------------------------------
        
        public NetworkObject PlayerPrefab => _playerPrefab;
        public int PlayerCount => _spawnedPlayers.Count;
        
        // EVENTS: --------------------------------------------------------------------------------
        
        public event System.Action<NetworkConnection, NetworkObject> OnPlayerSpawned;
        public event System.Action<NetworkConnection> OnPlayerDespawned;
        
        // INITIALIZATION: ------------------------------------------------------------------------
        
        private void Awake()
        {
            _networkManager = InstanceFinder.NetworkManager;

            if (_networkManager == null)
            {
                _networkManager = FindFirstObjectByType<NetworkManager>();
            }
        }
        
        private void OnEnable()
        {
            if (_networkManager == null) return;
            
            _networkManager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            _networkManager.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
        }
        
        private void OnDisable()
        {
            if (_networkManager == null) return;
            
            _networkManager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            _networkManager.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
        }
        
        // CONNECTION HANDLING: -------------------------------------------------------------------
        
        private void OnRemoteConnectionState(NetworkConnection conn, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
            {
                // Client disconnected - despawn their player
                DespawnPlayer(conn);
            }
        }
        
        private void OnClientLoadedStartScenes(NetworkConnection conn, bool asServer)
        {
            if (!asServer) return;
            if (!_autoSpawn) return;
            
            // Delay spawn slightly to ensure client is fully ready
            if (_spawnDelay > 0)
            {
                StartCoroutine(DelayedSpawn(conn, _spawnDelay));
            }
            else
            {
                SpawnPlayer(conn);
            }
        }
        
        private System.Collections.IEnumerator DelayedSpawn(NetworkConnection conn, float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (conn != null && conn.IsActive)
            {
                SpawnPlayer(conn);
            }
        }
        
        // SPAWN METHODS: -------------------------------------------------------------------------
        
        /// <summary>
        /// Spawn a player for the given connection
        /// </summary>
        public NetworkObject SpawnPlayer(NetworkConnection conn)
        {
            if (_playerPrefab == null)
            {
                Debug.LogError("[PlayerSpawner] No player prefab assigned!");
                return null;
            }
            
            if (_spawnedPlayers.ContainsKey(conn))
            {
                if (_debugMode)
                    Debug.Log($"[PlayerSpawner] Player already spawned for connection {conn.ClientId}");
                return _spawnedPlayers[conn];
            }
            
            // Get spawn position
            Vector3 spawnPos;
            Quaternion spawnRot;
            GetSpawnPoint(out spawnPos, out spawnRot);
            
            // Spawn the player
            NetworkObject player = _networkManager.GetPooledInstantiated(_playerPrefab, spawnPos, spawnRot, true);
            
            if (player == null)
            {
                player = Instantiate(_playerPrefab, spawnPos, spawnRot);
            }
            
            // Spawn on network with ownership
            _networkManager.ServerManager.Spawn(player, conn);
            
            // Track spawned player
            _spawnedPlayers[conn] = player;
            
            if (_debugMode)
                Debug.Log($"[PlayerSpawner] Spawned player for connection {conn.ClientId} at {spawnPos}");
            
            OnPlayerSpawned?.Invoke(conn, player);
            
            return player;
        }
        
        /// <summary>
        /// Despawn a player for the given connection
        /// </summary>
        public void DespawnPlayer(NetworkConnection conn)
        {
            if (!_spawnedPlayers.TryGetValue(conn, out NetworkObject player))
                return;
            
            _spawnedPlayers.Remove(conn);
            
            if (player != null && player.IsSpawned)
            {
                _networkManager.ServerManager.Despawn(player);
            }
            
            if (_debugMode)
                Debug.Log($"[PlayerSpawner] Despawned player for connection {conn.ClientId}");
            
            OnPlayerDespawned?.Invoke(conn);
        }
        
        /// <summary>
        /// Respawn a player at a new spawn point
        /// </summary>
        public void RespawnPlayer(NetworkConnection conn)
        {
            if (!_spawnedPlayers.TryGetValue(conn, out NetworkObject player))
                return;
            
            if (player == null) return;
            
            Vector3 spawnPos;
            Quaternion spawnRot;
            GetSpawnPoint(out spawnPos, out spawnRot);
            
            // Get NetworkedGC2Character and teleport
            var netChar = player.GetComponent<NetworkedGC2Character>();
            if (netChar != null)
            {
                netChar.Teleport(spawnPos, spawnRot);
            }
            else
            {
                player.transform.position = spawnPos;
                player.transform.rotation = spawnRot;
            }
            
            // Revive if dead
            var character = player.GetComponent<Character>();
            if (character != null && character.IsDead)
            {
                character.IsDead = false;
            }
            
            if (_debugMode)
                Debug.Log($"[PlayerSpawner] Respawned player for connection {conn.ClientId} at {spawnPos}");
        }
        
        // SPAWN POINT SELECTION: -----------------------------------------------------------------
        
        private void GetSpawnPoint(out Vector3 position, out Quaternion rotation)
        {
            if (_spawnPoints == null || _spawnPoints.Length == 0)
            {
                position = transform.position;
                rotation = transform.rotation;
                return;
            }
            
            int index = 0;
            
            switch (_spawnMode)
            {
                case SpawnMode.RoundRobin:
                    index = _roundRobinIndex;
                    _roundRobinIndex = (_roundRobinIndex + 1) % _spawnPoints.Length;
                    break;
                    
                case SpawnMode.Random:
                    index = Random.Range(0, _spawnPoints.Length);
                    break;
                    
                case SpawnMode.FirstAvailable:
                    index = GetFirstAvailableSpawnPoint();
                    break;
            }
            
            Transform spawnPoint = _spawnPoints[index];
            
            if (spawnPoint != null)
            {
                position = spawnPoint.position;
                rotation = spawnPoint.rotation;
            }
            else
            {
                position = transform.position;
                rotation = transform.rotation;
            }
        }
        
        private int GetFirstAvailableSpawnPoint()
        {
            // Simple implementation - in production you'd check for nearby players
            for (int i = 0; i < _spawnPoints.Length; i++)
            {
                if (!_occupiedSpawnPoints.Contains(i))
                {
                    _occupiedSpawnPoints.Add(i);
                    return i;
                }
            }
            
            // All occupied, use round robin
            _occupiedSpawnPoints.Clear();
            return 0;
        }
        
        // PUBLIC API: ----------------------------------------------------------------------------
        
        /// <summary>
        /// Get the spawned player for a connection
        /// </summary>
        public NetworkObject GetPlayer(NetworkConnection conn)
        {
            _spawnedPlayers.TryGetValue(conn, out NetworkObject player);
            return player;
        }
        
        /// <summary>
        /// Get all spawned players
        /// </summary>
        public IEnumerable<NetworkObject> GetAllPlayers()
        {
            return _spawnedPlayers.Values;
        }
        
        /// <summary>
        /// Check if a connection has a spawned player
        /// </summary>
        public bool HasPlayer(NetworkConnection conn)
        {
            return _spawnedPlayers.ContainsKey(conn);
        }
        
        // GIZMOS: --------------------------------------------------------------------------------
        
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            
            if (_spawnPoints != null)
            {
                foreach (var point in _spawnPoints)
                {
                    if (point != null)
                    {
                        Gizmos.DrawWireSphere(point.position, 0.5f);
                        Gizmos.DrawRay(point.position, point.forward);
                    }
                }
            }
            else
            {
                Gizmos.DrawWireSphere(transform.position, 0.5f);
                Gizmos.DrawRay(transform.position, transform.forward);
            }
        }
    }
}
