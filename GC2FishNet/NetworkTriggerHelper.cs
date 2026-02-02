using System.Collections.Generic;
using UnityEngine;
using FishNet.Object;
using FishNet.Connection;
using FishNet.Object.Synchronizing;

namespace GameCreator.Runtime.VisualScripting
{
    /// <summary>
    /// RPC helper for NetworkedTrigger.
    /// Tracks persistent trigger states and replays them to late joiners.
    /// Auto-added by NetworkedTrigger if missing.
    /// </summary>
    [AddComponentMenu("Game Creator/Visual Scripting/Network Trigger Helper")]
    public class NetworkTriggerHelper : NetworkBehaviour
    {
        [Header("Debug")]
        [SerializeField] private bool _debugMode = false;
        
        // SYNCED STATE: --------------------------------------------------------------------------
        
        /// <summary>
        /// Active persistent trigger states. SyncList automatically syncs to late joiners.
        /// Format: "triggerName" - just the names of currently active persistent triggers
        /// </summary>
        private readonly SyncList<string> _activeTriggers = new SyncList<string>();
        
        // INITIALIZATION: ------------------------------------------------------------------------
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            
            // Replay all active persistent triggers for this client
            // This ensures late joiners see the correct world state
            if (_activeTriggers.Count > 0)
            {
                if (_debugMode)
                    Debug.Log($"[TriggerHelper] {gameObject.name}: Replaying {_activeTriggers.Count} persistent states");
                
                // Small delay to ensure everything is initialized
                StartCoroutine(ReplayTriggersDelayed());
            }
        }
        
        private System.Collections.IEnumerator ReplayTriggersDelayed()
        {
            // Wait a frame for all components to initialize
            yield return null;
            
            foreach (string triggerName in _activeTriggers)
            {
                if (_debugMode)
                    Debug.Log($"[TriggerHelper] {gameObject.name}: Replaying '{triggerName}'");
                    
                ExecuteTriggerLocally(triggerName);
            }
        }
        
        // BROADCAST (OWNER → SERVER → ALL): ------------------------------------------------------
        
        /// <summary>
        /// Called by owner when their trigger fires.
        /// Server broadcasts to all other clients and tracks persistent state.
        /// </summary>
        [ServerRpc]
        public void ServerBroadcastTrigger(string triggerName, int ownerObjectId, bool isPersistent, string clearsTrigger)
        {
            if (_debugMode) 
                Debug.Log($"[TriggerHelper] Server received: {triggerName} (persistent={isPersistent}, clears={clearsTrigger ?? "none"})");
            
            // Handle persistent state tracking
            if (isPersistent)
            {
                if (!_activeTriggers.Contains(triggerName))
                {
                    _activeTriggers.Add(triggerName);
                    
                    if (_debugMode)
                        Debug.Log($"[TriggerHelper] Added persistent state: {triggerName}");
                }
            }
            
            // Handle clearing another trigger's persistent state
            if (!string.IsNullOrEmpty(clearsTrigger))
            {
                if (_activeTriggers.Contains(clearsTrigger))
                {
                    _activeTriggers.Remove(clearsTrigger);
                    
                    if (_debugMode)
                        Debug.Log($"[TriggerHelper] Cleared persistent state: {clearsTrigger}");
                }
            }
            
            // Broadcast to all non-owners
            ClientReceiveTrigger(triggerName, ownerObjectId);
        }
        
        /// <summary>
        /// Received by all clients except owner.
        /// </summary>
        [ObserversRpc(ExcludeOwner = true)]
        private void ClientReceiveTrigger(string triggerName, int ownerObjectId)
        {
            if (_debugMode) 
                Debug.Log($"[TriggerHelper] Client received: {triggerName} on ObjectId:{ownerObjectId}");
            
            ExecuteTriggerLocally(triggerName);
        }
        
        // EXECUTION: -----------------------------------------------------------------------------
        
        private void ExecuteTriggerLocally(string triggerName)
        {
            NetworkObject nob = NetworkObject;
            if (nob == null)
            {
                Debug.LogWarning($"[TriggerHelper] NetworkObject not found");
                return;
            }
            
            var networkedTrigger = NetworkedTrigger.GetByNameOnObject(triggerName, nob);
            if (networkedTrigger == null)
            {
                if (_debugMode)
                    Debug.LogWarning($"[TriggerHelper] Trigger '{triggerName}' not found on this object");
                return;
            }
            
            networkedTrigger.ExecuteFromNetwork(triggerName);
        }
        
        // PUBLIC API: ----------------------------------------------------------------------------
        
        /// <summary>
        /// Check if a persistent trigger is currently active
        /// </summary>
        public bool IsTriggerActive(string triggerName)
        {
            return _activeTriggers.Contains(triggerName);
        }
        
        /// <summary>
        /// Get all currently active persistent triggers
        /// </summary>
        public IReadOnlyList<string> GetActiveTriggers()
        {
            return _activeTriggers.Collection;
        }
        
        /// <summary>
        /// Manually clear a persistent trigger state (server only)
        /// </summary>
        public void ClearTriggerState(string triggerName)
        {
            if (!IsServerInitialized) return;
            
            if (_activeTriggers.Contains(triggerName))
            {
                _activeTriggers.Remove(triggerName);
                
                if (_debugMode)
                    Debug.Log($"[TriggerHelper] Manually cleared: {triggerName}");
            }
        }
        
        /// <summary>
        /// Clear all persistent trigger states (server only)
        /// </summary>
        public void ClearAllTriggerStates()
        {
            if (!IsServerInitialized) return;
            
            _activeTriggers.Clear();
            
            if (_debugMode)
                Debug.Log($"[TriggerHelper] Cleared all persistent states");
        }
    }
}
