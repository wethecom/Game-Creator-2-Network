using System;
using UnityEngine;
using FishNet.Object;
using FishNet.Connection;
using GameCreator.Runtime.Characters;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.Characters.Network
{
    /// <summary>
    /// FishNet networking for Game Creator 2 Characters.
    /// 
    /// REQUIRES: Character's Player unit set to "Networked Directional"
    /// 
    /// Syncs: Movement input, Position correction
    /// 
    /// Jump/Dash/etc should be synced via NetworkedTrigger on the trigger that fires them.
    /// </summary>
    [AddComponentMenu("Game Creator/Characters/Networked GC2 Character")]
    [RequireComponent(typeof(Character))]
    public class NetworkedGC2Character : NetworkBehaviour
    {
        // SERIALIZED FIELDS: ---------------------------------------------------------------------
        
        [Header("Sync Settings")]
        [SerializeField] private float _inputSyncRate = 30f;
        [SerializeField] private float _positionSyncRate = 10f;
        [SerializeField] private float _positionCorrectionThreshold = 0.5f;
        
        [Header("Debug")]
        [SerializeField] private bool _debugMode = false;
        
        // PRIVATE FIELDS: ------------------------------------------------------------------------
        
        private Character _character;
        private NetworkedUnitPlayerDirectional _networkedPlayer;
        
        private float _lastInputSyncTime;
        private float _lastPositionSyncTime;
        
        private Vector3 _lastSentDirection;
        private Vector3 _lastSentPosition;
        
        private bool _iAmTheOwner;
        private bool _setupComplete;
        
        // PROPERTIES: ----------------------------------------------------------------------------
        
        public Character Character => _character;
        public bool IsMine => _iAmTheOwner;
        
        // INITIALIZATION: ------------------------------------------------------------------------
        
        private void Awake()
        {
            _character = GetComponent<Character>();
        }
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            
            _iAmTheOwner = IsOwner;
            
            if (_debugMode) 
                Debug.Log($"[NetworkedGC2] OnStartClient: {gameObject.name}, IsOwner: {_iAmTheOwner}, ObjectId: {ObjectId}");
            
            _networkedPlayer = _character.Player as NetworkedUnitPlayerDirectional;
            
            if (_networkedPlayer == null)
            {
                Debug.LogError($"[NetworkedGC2] Player unit must be 'Networked Directional'! Object: {gameObject.name}");
                return;
            }
            
            if (_iAmTheOwner)
                SetupAsOwner();
            else
                SetupAsNonOwner();
            
            _setupComplete = true;
        }
        
        private void SetupAsOwner()
        {
            if (_debugMode) 
                Debug.Log($"[NetworkedGC2] SetupAsOwner: {gameObject.name}");
            
            _networkedPlayer.SetAsNetworkOwner();
            
            _character.IsPlayer = true;
            _character.Player.IsControllable = true;
            
            // Register as THE local player for GC2
            ShortcutPlayer.Change(gameObject);
            
            if (_debugMode)
                Debug.Log($"[NetworkedGC2] Owner setup complete: {gameObject.name}");
        }
        
        private void SetupAsNonOwner()
        {
            if (_debugMode) 
                Debug.Log($"[NetworkedGC2] SetupAsNonOwner: {gameObject.name}");
            
            _networkedPlayer.SetAsNetworkProxy();
            
            // NOT the local player - no input
            _character.IsPlayer = false;
            _character.Player.IsControllable = false;
            
            if (_debugMode)
                Debug.Log($"[NetworkedGC2] Non-owner setup complete: {gameObject.name}");
        }
        
        // UPDATE: --------------------------------------------------------------------------------
        
        private void Update()
        {
            if (!_setupComplete || _networkedPlayer == null) return;
            if (!IsSpawned) return;
            
            if (_iAmTheOwner)
                OwnerUpdate();
        }
        
        private void OwnerUpdate()
        {
            // Send input
            float inputInterval = 1f / _inputSyncRate;
            if (Time.time - _lastInputSyncTime >= inputInterval)
            {
                _lastInputSyncTime = Time.time;
                SendInputToServer();
            }
            
            // Send position
            float posInterval = 1f / _positionSyncRate;
            if (Time.time - _lastPositionSyncTime >= posInterval)
            {
                _lastPositionSyncTime = Time.time;
                SendPositionToServer();
            }
        }
        
        // INPUT SYNC: ----------------------------------------------------------------------------
        
        private void SendInputToServer()
        {
            Vector3 direction = _networkedPlayer.GetWorldInputDirection();
            
            if (Vector3.Distance(direction, _lastSentDirection) > 0.01f)
            {
                _lastSentDirection = direction;
                ServerReceiveInput(direction);
            }
        }
        
        [ServerRpc]
        private void ServerReceiveInput(Vector3 direction)
        {
            ObserversReceiveInput(direction);
        }
        
        [ObserversRpc(ExcludeOwner = true)]
        private void ObserversReceiveInput(Vector3 direction)
        {
            if (_networkedPlayer != null)
                _networkedPlayer.SetNetworkDirection(direction);
        }
        
        // POSITION SYNC: -------------------------------------------------------------------------
        
        private void SendPositionToServer()
        {
            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;
            
            if (Vector3.Distance(pos, _lastSentPosition) > 0.01f)
            {
                _lastSentPosition = pos;
                ServerReceivePosition(pos, rot);
            }
        }
        
        [ServerRpc]
        private void ServerReceivePosition(Vector3 position, Quaternion rotation)
        {
            ObserversReceivePosition(position, rotation);
        }
        
        [ObserversRpc(ExcludeOwner = true, BufferLast = true)]
        private void ObserversReceivePosition(Vector3 position, Quaternion rotation)
        {
            float distance = Vector3.Distance(transform.position, position);
            if (distance > _positionCorrectionThreshold)
            {
                transform.position = position;
                transform.rotation = rotation;
            }
        }
        
        // PUBLIC API: ----------------------------------------------------------------------------
        
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            transform.position = position;
            transform.rotation = rotation;
            
            _networkedPlayer?.ClearNetworkInput();
            
            if (IsServerInitialized)
                ObserversTeleport(position, rotation);
            else if (_iAmTheOwner)
                ServerTeleport(position, rotation);
        }
        
        [ServerRpc]
        private void ServerTeleport(Vector3 position, Quaternion rotation)
        {
            transform.position = position;
            transform.rotation = rotation;
            ObserversTeleport(position, rotation);
        }
        
        [ObserversRpc(BufferLast = true)]
        private void ObserversTeleport(Vector3 position, Quaternion rotation)
        {
            transform.position = position;
            transform.rotation = rotation;
            _networkedPlayer?.ClearNetworkInput();
        }
    }
}
