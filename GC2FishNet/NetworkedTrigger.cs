using System;
using System.Collections.Generic;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.VisualScripting
{
    /// <summary>
    /// Network synchronization for GC2 Triggers.
    /// Add one component, assign multiple triggers with unique names.
    /// 
    /// Persistent triggers are replayed to late-joining players.
    /// </summary>
    [AddComponentMenu("Game Creator/Visual Scripting/Networked Trigger")]
    public class NetworkedTrigger : MonoBehaviour
    {
        [Serializable]
        public class TriggerEntry
        {
            [Tooltip("Unique name for this trigger (e.g., 'Equip', 'Attack', 'Jump')")]
            public string Name;
            
            [Tooltip("The GC2 Trigger component")]
            public Trigger Trigger;
            
            [Tooltip("If true, this trigger state is remembered and replayed to late joiners")]
            public bool IsPersistent;
            
            [Tooltip("Optional: Another trigger name that clears this persistent state (e.g., 'Unequip' clears 'Equip')")]
            public string ClearedBy;
        }
        
        // SERIALIZED FIELDS: ---------------------------------------------------------------------
        
        [Header("Triggers")]
        [SerializeField] private List<TriggerEntry> m_Triggers = new List<TriggerEntry>();
        
        [Header("Debug")]
        [SerializeField] private bool m_DebugMode = false;
        
        // PRIVATE FIELDS: ------------------------------------------------------------------------
        
        private bool m_IsNetworkExecution;
        private NetworkTriggerHelper m_Helper;
        private NetworkObject m_NetworkObject;
        private Dictionary<Trigger, Action> m_Subscriptions = new Dictionary<Trigger, Action>();
        
        // PROPERTIES: ----------------------------------------------------------------------------
        
        public List<TriggerEntry> Triggers => m_Triggers;
        public bool DebugMode => m_DebugMode;
        
        // STATIC LOOKUP: -------------------------------------------------------------------------
        
        /// <summary>
        /// Find trigger by name on a specific NetworkObject
        /// </summary>
        public static NetworkedTrigger GetByNameOnObject(string triggerName, NetworkObject networkObject)
        {
            if (networkObject == null || string.IsNullOrEmpty(triggerName)) return null;
            
            var networkedTriggers = networkObject.GetComponentsInChildren<NetworkedTrigger>(true);
            foreach (var nt in networkedTriggers)
            {
                foreach (var entry in nt.m_Triggers)
                {
                    if (entry.Name == triggerName)
                        return nt;
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// Get the Trigger component by name
        /// </summary>
        public Trigger GetTriggerByName(string triggerName)
        {
            foreach (var entry in m_Triggers)
            {
                if (entry.Name == triggerName)
                    return entry.Trigger;
            }
            return null;
        }
        
        /// <summary>
        /// Get the TriggerEntry by name
        /// </summary>
        public TriggerEntry GetEntryByName(string triggerName)
        {
            foreach (var entry in m_Triggers)
            {
                if (entry.Name == triggerName)
                    return entry;
            }
            return null;
        }
        
        /// <summary>
        /// Find which trigger name is cleared by the given trigger
        /// </summary>
        public string GetTriggerClearedBy(string triggerName)
        {
            foreach (var entry in m_Triggers)
            {
                if (entry.IsPersistent && entry.ClearedBy == triggerName)
                    return entry.Name;
            }
            return null;
        }
        
        // INITIALIZATION: ------------------------------------------------------------------------
        
        private void Awake()
        {
            m_NetworkObject = GetComponentInParent<NetworkObject>();
            
            // Auto-add NetworkTriggerHelper if missing
            if (m_NetworkObject != null)
            {
                m_Helper = m_NetworkObject.GetComponent<NetworkTriggerHelper>();
                if (m_Helper == null)
                {
                    m_Helper = m_NetworkObject.gameObject.AddComponent<NetworkTriggerHelper>();
                    if (m_DebugMode)
                        Debug.Log($"[NetworkedTrigger] Auto-added NetworkTriggerHelper to {m_NetworkObject.name}");
                }
            }
        }
        
        private void OnEnable()
        {
            foreach (var entry in m_Triggers)
            {
                if (entry.Trigger != null)
                {
                    string name = entry.Name;
                    Action callback = () => OnTriggerBeforeExecute(name);
                    m_Subscriptions[entry.Trigger] = callback;
                    entry.Trigger.EventBeforeExecute += callback;
                }
            }
        }
        
        private void OnDisable()
        {
            foreach (var kvp in m_Subscriptions)
            {
                if (kvp.Key != null)
                    kvp.Key.EventBeforeExecute -= kvp.Value;
            }
            m_Subscriptions.Clear();
        }
        
        // TRIGGER INTERCEPTION: ------------------------------------------------------------------
        
        private void OnTriggerBeforeExecute(string triggerName)
        {
            if (m_IsNetworkExecution) return;
            if (m_NetworkObject == null || !m_NetworkObject.IsSpawned) return;
            if (!m_NetworkObject.IsOwner) return;
            
            if (m_Helper == null)
            {
                if (m_DebugMode)
                    Debug.LogWarning($"[NetworkedTrigger] No NetworkTriggerHelper found");
                return;
            }
            
            // Check if this trigger is persistent
            var entry = GetEntryByName(triggerName);
            bool isPersistent = entry != null && entry.IsPersistent;
            
            // Check if this trigger clears another persistent trigger
            string clears = GetTriggerClearedBy(triggerName);
            
            if (m_DebugMode)
                Debug.Log($"[NetworkedTrigger] Broadcasting: {triggerName} (persistent={isPersistent}, clears={clears ?? "none"})");
            
            m_Helper.ServerBroadcastTrigger(triggerName, m_NetworkObject.ObjectId, isPersistent, clears);
        }
        
        // NETWORK EXECUTION: ---------------------------------------------------------------------
        
        /// <summary>
        /// Called by NetworkTriggerHelper when receiving RPC.
        /// </summary>
        public void ExecuteFromNetwork(string triggerName)
        {
            Trigger trigger = GetTriggerByName(triggerName);
            if (trigger == null)
            {
                if (m_DebugMode)
                    Debug.LogWarning($"[NetworkedTrigger] Trigger not found: {triggerName}");
                return;
            }
            
            if (m_DebugMode)
                Debug.Log($"[NetworkedTrigger] ExecuteFromNetwork: {triggerName}");
            
            m_IsNetworkExecution = true;
            trigger.Invoke();
            m_IsNetworkExecution = false;
        }
    }
}
