using System;
using System.Threading.Tasks;
using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Invoke Networked Trigger")]
    [Description("Invokes a NetworkedTrigger by name on a target object. Executes locally only (does not broadcast to network).")]
    
    [Category("FishNet/Invoke Networked Trigger")]
    
    [Version(1, 0, 0)]
    
    [Image(typeof(IconTriggers), ColorTheme.Type.Yellow)]
    
    [Keywords("Network", "FishNet", "Trigger", "Execute", "Fire", "Invoke", "Run")]
    
    [Serializable]
    public class InstructionInvokeNetworkedTrigger : Instruction
    {
        [SerializeField] 
        private PropertyGetGameObject m_Target = GetGameObjectTarget.Create();
        
        [SerializeField]
        private PropertyGetString m_TriggerName = new PropertyGetString("Equip");
        
        public override string Title => $"Invoke {m_TriggerName} on {m_Target}";
        
        protected override Task Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return DefaultResult;
            
            string triggerName = m_TriggerName.Get(args);
            if (string.IsNullOrEmpty(triggerName)) return DefaultResult;
            
            // Find NetworkObject
            NetworkObject nob = target.GetComponent<NetworkObject>();
            if (nob == null) nob = target.GetComponentInParent<NetworkObject>();
            if (nob == null)
            {
                Debug.LogWarning($"[InvokeNetworkedTrigger] No NetworkObject found on {target.name}");
                return DefaultResult;
            }
            
            // Find the NetworkedTrigger with this name (in VisualScripting namespace)
            var networkedTrigger = VisualScripting.NetworkedTrigger.GetByNameOnObject(triggerName, nob);
            if (networkedTrigger == null)
            {
                Debug.LogWarning($"[InvokeNetworkedTrigger] Trigger '{triggerName}' not found on {target.name}");
                return DefaultResult;
            }
            
            // Execute locally
            networkedTrigger.ExecuteFromNetwork(triggerName);
            
            return DefaultResult;
        }
    }
}
