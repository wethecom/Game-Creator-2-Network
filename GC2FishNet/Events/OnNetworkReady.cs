using System;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("On Network Ready")]
    [Category("FishNet/On Network Ready")]
    [Description("Triggers when you're connected to the network and this object is spawned. Use for any custom setup logic. Persistent trigger states are already auto-synced.")]
    
    [Version(1, 0, 0)]
    
    [Image(typeof(IconPlayer), ColorTheme.Type.Green)]
    
    [Keywords("Network", "FishNet", "Spawn", "Ready", "Connected", "Join", "Start")]
    
    [Serializable]
    public class OnNetworkReady : VisualScripting.Event
    {
        public enum ReadyFilter
        {
            [InspectorName("Always (Any Client)")]
            Any,
            [InspectorName("Only If Mine (Owner)")]
            OwnerOnly,
            [InspectorName("Only If Not Mine")]
            NotOwner
        }
        
        [SerializeField] 
        private ReadyFilter m_Filter = ReadyFilter.Any;
        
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
                Debug.LogError($"[OnNetworkReady] No FishNetSpawnListener found on {trigger.gameObject.name}. Add one to your NetworkObject.");
                return;
            }
            
            m_Handler = HandleSpawned;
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
        
        private void HandleSpawned(bool isOwner)
        {
            if (m_CachedTrigger == null) return;
            
            bool shouldFire = m_Filter switch
            {
                ReadyFilter.Any => true,
                ReadyFilter.OwnerOnly => isOwner,
                ReadyFilter.NotOwner => !isOwner,
                _ => true
            };
            
            if (shouldFire)
            {
                _ = m_CachedTrigger.Execute(m_CachedTrigger.gameObject);
            }
        }
    }
}
