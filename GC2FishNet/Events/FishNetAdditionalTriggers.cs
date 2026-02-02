using System;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("On FishNet Despawn")]
    [Category("FishNet/On FishNet Despawn")]
    [Description("Triggers when this networked object despawns. Requires FishNetSpawnListener on the NetworkObject.")]
    
    [Image(typeof(IconPlayer), ColorTheme.Type.Red)]
    
    [Keywords("Network", "FishNet", "Despawn", "Destroy", "Remove", "Player")]
    
    [Serializable]
    public class FishNetDespawnTrigger : VisualScripting.Event
    {
        private enum DespawnFilter
        {
            Any,
            LocalPlayerOnly,
            RemotePlayersOnly,
            ServerOnly,
            ClientOnly
        }
        
        [SerializeField] 
        private DespawnFilter m_Filter = DespawnFilter.Any;
        
        [NonSerialized] private FishNetSpawnListener m_Listener;
        [NonSerialized] private new Trigger m_Trigger;
        [NonSerialized] private Action<bool> m_ClientHandler;
        [NonSerialized] private Action m_ServerHandler;
        
        protected override void OnStart(Trigger trigger)
        {
            base.OnStart(trigger);
            m_Trigger = trigger;
            
            m_Listener = trigger.gameObject.GetComponentInParent<FishNetSpawnListener>();
            if (m_Listener == null)
            {
                Debug.LogError($"[FishNetDespawnTrigger] No FishNetSpawnListener found on {trigger.gameObject.name}.");
                return;
            }
            
            m_ClientHandler = HandleDespawnedClient;
            m_ServerHandler = HandleDespawnedServer;
            
            m_Listener.OnDespawnedClient += m_ClientHandler;
            m_Listener.OnDespawnedServer += m_ServerHandler;
        }
        
        protected override void OnDisable(Trigger trigger)
        {
            base.OnDisable(trigger);
            
            if (m_Listener != null)
            {
                if (m_ClientHandler != null) m_Listener.OnDespawnedClient -= m_ClientHandler;
                if (m_ServerHandler != null) m_Listener.OnDespawnedServer -= m_ServerHandler;
            }
            
            m_Listener = null;
            m_Trigger = null;
            m_ClientHandler = null;
            m_ServerHandler = null;
        }
        
        private void HandleDespawnedClient(bool wasOwner)
        {
            if (m_Trigger == null) return;
            
            switch (m_Filter)
            {
                case DespawnFilter.Any:
                case DespawnFilter.ClientOnly:
                    _ = m_Trigger.Execute(m_Trigger.gameObject);
                    break;
                    
                case DespawnFilter.LocalPlayerOnly:
                    if (wasOwner) _ = m_Trigger.Execute(m_Trigger.gameObject);
                    break;
                    
                case DespawnFilter.RemotePlayersOnly:
                    if (!wasOwner) _ = m_Trigger.Execute(m_Trigger.gameObject);
                    break;
            }
        }
        
        private void HandleDespawnedServer()
        {
            if (m_Trigger == null) return;
            
            if (m_Filter == DespawnFilter.Any || m_Filter == DespawnFilter.ServerOnly)
            {
                _ = m_Trigger.Execute(m_Trigger.gameObject);
            }
        }
    }
    
    [Title("On Ownership Changed")]
    [Category("FishNet/On Ownership Changed")]
    [Description("Triggers when ownership changes. Requires FishNetSpawnListener on the NetworkObject.")]
    
    [Image(typeof(IconPlayer), ColorTheme.Type.Yellow)]
    
    [Keywords("Network", "FishNet", "Owner", "Ownership", "Changed", "Gained", "Lost")]
    
    [Serializable]
    public class FishNetOwnershipChangedTrigger : VisualScripting.Event
    {
        private enum OwnershipFilter
        {
            Any,
            GainedOwnership,
            LostOwnership
        }
        
        [SerializeField] 
        private OwnershipFilter m_Filter = OwnershipFilter.Any;
        
        [NonSerialized] private FishNetSpawnListener m_Listener;
        [NonSerialized] private new Trigger m_Trigger;
        [NonSerialized] private Action<bool> m_Handler;
        [NonSerialized] private bool m_WasOwner;
        
        protected override void OnStart(Trigger trigger)
        {
            base.OnStart(trigger);
            m_Trigger = trigger;
            
            m_Listener = trigger.gameObject.GetComponentInParent<FishNetSpawnListener>();
            if (m_Listener == null)
            {
                Debug.LogError($"[FishNetOwnershipChangedTrigger] No FishNetSpawnListener found on {trigger.gameObject.name}.");
                return;
            }
            
            NetworkBehaviour nb = trigger.gameObject.GetComponentInParent<NetworkBehaviour>();
            m_WasOwner = nb != null && nb.IsOwner;
            
            m_Handler = HandleOwnershipChanged;
            m_Listener.OnOwnershipChangedClient += m_Handler;
        }
        
        protected override void OnDisable(Trigger trigger)
        {
            base.OnDisable(trigger);
            
            if (m_Listener != null && m_Handler != null)
            {
                m_Listener.OnOwnershipChangedClient -= m_Handler;
            }
            
            m_Listener = null;
            m_Trigger = null;
            m_Handler = null;
        }
        
        private void HandleOwnershipChanged(bool isNowOwner)
        {
            if (m_Trigger == null) return;
            
            bool gained = !m_WasOwner && isNowOwner;
            bool lost = m_WasOwner && !isNowOwner;
            m_WasOwner = isNowOwner;
            
            switch (m_Filter)
            {
                case OwnershipFilter.Any:
                    _ = m_Trigger.Execute(m_Trigger.gameObject);
                    break;
                    
                case OwnershipFilter.GainedOwnership:
                    if (gained) _ = m_Trigger.Execute(m_Trigger.gameObject);
                    break;
                    
                case OwnershipFilter.LostOwnership:
                    if (lost) _ = m_Trigger.Execute(m_Trigger.gameObject);
                    break;
            }
        }
    }
}
