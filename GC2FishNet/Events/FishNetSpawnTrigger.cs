using System;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("On FishNet Spawn")]
    [Category("FishNet/On FishNet Spawn")]
    [Description("Triggers when this networked object spawns on the client or server. Requires FishNetSpawnListener component on the NetworkObject.")]
    
    [Version(1, 0, 0)]
    
    [Image(typeof(IconPlayer), ColorTheme.Type.Blue)]
    
    [Keywords("Network", "FishNet", "Spawn", "Player", "Local", "Owner", "Client", "Server")]
    
    [Serializable]
    public class FishNetSpawnTrigger : VisualScripting.Event
    {
        private enum SpawnFilter
        {
            Any,
            LocalPlayerOnly,
            RemotePlayersOnly,
            ServerOnly,
            ClientOnly
        }
        
        [SerializeField] 
        private SpawnFilter m_Filter = SpawnFilter.LocalPlayerOnly;
        
        // Runtime only - not serialized
        [NonSerialized] private FishNetSpawnListener m_Listener;
        [NonSerialized] private Trigger m_CachedTrigger;
        [NonSerialized] private Action<bool> m_ClientHandler;
        [NonSerialized] private Action m_ServerHandler;
        
        protected override void OnStart(Trigger trigger)
        {
            base.OnStart(trigger);
            m_CachedTrigger = trigger;
            
            m_Listener = trigger.gameObject.GetComponentInParent<FishNetSpawnListener>();
            if (m_Listener == null)
            {
                Debug.LogError($"[FishNetSpawnTrigger] No FishNetSpawnListener found on {trigger.gameObject.name}. Add one to your NetworkObject.");
                return;
            }
            
            m_ClientHandler = HandleSpawnedClient;
            m_ServerHandler = HandleSpawnedServer;
            
            m_Listener.OnSpawnedClient += m_ClientHandler;
            m_Listener.OnSpawnedServer += m_ServerHandler;
        }
        
        protected override void OnDisable(Trigger trigger)
        {
            base.OnDisable(trigger);
            
            if (m_Listener != null)
            {
                if (m_ClientHandler != null) m_Listener.OnSpawnedClient -= m_ClientHandler;
                if (m_ServerHandler != null) m_Listener.OnSpawnedServer -= m_ServerHandler;
            }
            
            m_Listener = null;
            m_CachedTrigger = null;
            m_ClientHandler = null;
            m_ServerHandler = null;
        }
        
        private void HandleSpawnedClient(bool isOwner)
        {
            if (m_CachedTrigger == null) return;
            
            switch (m_Filter)
            {
                case SpawnFilter.Any:
                case SpawnFilter.ClientOnly:
                    _ = m_CachedTrigger.Execute(m_CachedTrigger.gameObject);
                    break;
                    
                case SpawnFilter.LocalPlayerOnly:
                    if (isOwner) _ = m_CachedTrigger.Execute(m_CachedTrigger.gameObject);
                    break;
                    
                case SpawnFilter.RemotePlayersOnly:
                    if (!isOwner) _ = m_CachedTrigger.Execute(m_CachedTrigger.gameObject);
                    break;
            }
        }
        
        private void HandleSpawnedServer()
        {
            if (m_CachedTrigger == null) return;
            
            if (m_Filter == SpawnFilter.Any || m_Filter == SpawnFilter.ServerOnly)
            {
                _ = m_CachedTrigger.Execute(m_CachedTrigger.gameObject);
            }
        }
    }
}
