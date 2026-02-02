using System;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Is Trigger State Active")]
    [Description("Checks if a persistent trigger state is currently active on a networked object. Use with 'On Late Join' to sync state.")]
    
    [Category("FishNet/Is Trigger State Active")]
    
    [Version(1, 0, 0)]
    
    [Image(typeof(IconToggleOn), ColorTheme.Type.Blue)]
    
    [Keywords("Network", "FishNet", "Trigger", "State", "Persistent", "Sync", "Active")]
    
    [Serializable]
    public class ConditionTriggerStateActive : Condition
    {
        [SerializeField] 
        private PropertyGetGameObject m_Target = GetGameObjectTarget.Create();
        
        [SerializeField]
        private PropertyGetString m_TriggerName = new PropertyGetString("Equip");
        
        protected override string Summary => $"{m_TriggerName} active on {m_Target}";
        
        protected override bool Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return false;
            
            string triggerName = m_TriggerName.Get(args);
            if (string.IsNullOrEmpty(triggerName)) return false;
            
            // Find NetworkObject
            NetworkObject nob = target.GetComponent<NetworkObject>();
            if (nob == null) nob = target.GetComponentInParent<NetworkObject>();
            if (nob == null) return false;
            
            // Find NetworkTriggerHelper (in VisualScripting namespace)
            var helper = nob.GetComponent<VisualScripting.NetworkTriggerHelper>();
            if (helper == null) return false;
            
            return helper.IsTriggerActive(triggerName);
        }
    }
}
