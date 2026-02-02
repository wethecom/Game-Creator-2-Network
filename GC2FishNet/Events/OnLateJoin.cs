using System;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("On Late Join")]
    [Category("FishNet/On Late Join")]
    [Description("Fires locally on YOUR machine when you join an existing session. Does NOT send anything to the host or other clients. Use this to read state and mirror the world visually - equip weapons, turn on lights, open doors, etc. Each NetworkObject with this trigger sets itself up for you.")]
    
    [Version(1, 0, 0)]
    
    [Image(typeof(IconPlayer), ColorTheme.Type.Yellow)]
    
    [Keywords("Network", "FishNet", "Late", "Join", "Local", "Mirror", "Setup", "Visual")]
    
    [Serializable]
    public class OnLateJoin : VisualScripting.Event
    {
        // Runtime only
        [NonSerialized] private FishNetSpawnListener m_Listener;
        [NonSerialized] private Trigger m_CachedTrigger;
        [NonSerialized] private Action<bool> m_Handler;
        
        protected override void OnStart(Trigger trigger)
        {
            base.OnStart(trigger);
            m_CachedTrigger = trigger;
            
            m_Listener = trigger.gameObject.GetComponentInParent<FishNetSpawnListener>();
            if (m_Listener == null)
            {
                Debug.LogError($"[OnLateJoin] No FishNetSpawnListener found on {trigger.gameObject.name}. Add one to your NetworkObject.");
                return;
            }
            
            m_Handler = HandleSpawnedClient;
            m_Listener.OnSpawnedClient += m_Handler;
        }
        
        protected override void OnDisable(Trigger trigger)
        {
            base.OnDisable(trigger);
            
            if (m_Listener != null && m_Handler != null)
            {
                m_Listener.OnSpawnedClient -= m_Handler;
            }
            
            m_Listener = null;
            m_CachedTrigger = null;
            m_Handler = null;
        }
        
        private void HandleSpawnedClient(bool isOwner)
        {
            if (m_CachedTrigger == null) return;
            
            // Only fire if we're a client joining a host (not the host themselves)
            var nm = global::FishNet.InstanceFinder.NetworkManager;
            if (nm == null) return;
            
            // If server is started on this instance, we're the host - not a late joiner
            if (nm.IsServerStarted) return;
            
            // We're a client joining - this object needs to set itself up for us
            // Small delay to ensure SyncLists are populated
            m_CachedTrigger.StartCoroutine(FireDelayed());
        }
        
        private System.Collections.IEnumerator FireDelayed()
        {
            yield return null;
            
            if (m_CachedTrigger != null)
            {
                _ = m_CachedTrigger.Execute(m_CachedTrigger.gameObject);
            }
        }
    }
}
