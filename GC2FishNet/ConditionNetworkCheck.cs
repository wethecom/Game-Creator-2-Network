using System;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Network Check")]
    [Description("Check network state - who is running this code")]
    [Version(1, 0, 0)]
    
    [Category("Network/Network Check")]
    [Image(typeof(IconPlayer), ColorTheme.Type.Yellow)]
    
    [Serializable]
    public class ConditionNetworkCheck : Condition
    {
        public enum CheckType
        {
            [InspectorName("Is My Character (Local)")]
            Local,
            
            [InspectorName("Is Host")]
            Host,
            
            [InspectorName("Is My Character AND Host")]
            HostLocal
        }
        
        [SerializeField] private CheckType m_Check = CheckType.Local;
        [SerializeField] private PropertyGetGameObject m_Character = GetGameObjectSelf.Create();
        
        protected override string Summary => this.m_Check switch
        {
            CheckType.Local => $"{this.m_Character} is my character",
            CheckType.Host => "I am the host",
            CheckType.HostLocal => $"{this.m_Character} is my character AND I am host",
            _ => "Network Check"
        };
        
        protected override bool Run(Args args)
        {
            var nm = global::FishNet.InstanceFinder.NetworkManager;
            if (nm == null) return false;
            
            switch (this.m_Check)
            {
                case CheckType.Local:
                    return this.IsMyCharacter(args);
                    
                case CheckType.Host:
                    return nm.IsServerStarted;
                    
                case CheckType.HostLocal:
                    return nm.IsServerStarted && this.IsMyCharacter(args);
                    
                default:
                    return false;
            }
        }
        
        private bool IsMyCharacter(Args args)
        {
            GameObject target = this.m_Character.Get(args);
            if (target == null) return false;
            
            NetworkObject nob = target.GetComponent<NetworkObject>();
            if (nob == null) nob = target.GetComponentInParent<NetworkObject>();
            
            if (nob == null) return false;
            if (!nob.IsSpawned) return false;
            
            return nob.IsOwner;
        }
    }
}
