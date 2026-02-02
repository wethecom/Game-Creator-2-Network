using System;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Is Local Player")]
    [Category("FishNet/Is Local Player")]
    [Description("Returns true if the target NetworkObject is owned by the local client")]
    
    [Image(typeof(IconPlayer), ColorTheme.Type.Green)]
    
    [Keywords("Network", "FishNet", "Owner", "Local", "Player", "Mine")]
    
    [Serializable]
    public class ConditionIsLocalPlayer : Condition
    {
        [SerializeField]
        private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        
        protected override string Summary => $"{m_Target} is Local Player";
        
        protected override bool Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return false;
            
            NetworkBehaviour nb = target.GetComponentInParent<NetworkBehaviour>();
            if (nb == null) return false;
            
            return nb.IsOwner;
        }
    }
    
    [Title("Is Spawned")]
    [Category("FishNet/Is Spawned")]
    [Description("Returns true if the target NetworkObject is currently spawned on the network")]
    
    [Image(typeof(IconPlayer), ColorTheme.Type.Blue)]
    
    [Keywords("Network", "FishNet", "Spawned", "Active", "Initialized")]
    
    [Serializable]
    public class ConditionIsSpawned : Condition
    {
        [SerializeField]
        private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        
        protected override string Summary => $"{m_Target} is Spawned";
        
        protected override bool Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return false;
            
            NetworkBehaviour nb = target.GetComponentInParent<NetworkBehaviour>();
            if (nb == null) return false;
            
            return nb.IsSpawned;
        }
    }
    
    [Title("Is Server")]
    [Category("FishNet/Is Server")]
    [Description("Returns true if currently running as server (host or dedicated server)")]
    
    [Image(typeof(IconCubeSolid), ColorTheme.Type.Yellow)]
    
    [Keywords("Network", "FishNet", "Server", "Host", "Authority")]
    
    [Serializable]
    public class ConditionIsServer : Condition
    {
        [SerializeField]
        private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        
        protected override string Summary => "Is Server";
        
        protected override bool Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return false;
            
            NetworkBehaviour nb = target.GetComponentInParent<NetworkBehaviour>();
            if (nb == null) return false;
            
            return nb.IsServerInitialized;
        }
    }
}
