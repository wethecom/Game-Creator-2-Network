using System;
using System.Threading.Tasks;
using UnityEngine;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Sync Name Variable")]
    [Description("Syncs a single name variable to clients.")]
    [Category("FishNet/Variables/Sync Name Variable")]
    [Version(1, 0, 0)]
    [Image(typeof(IconDice), ColorTheme.Type.Green)]
    [Keywords("Network", "FishNet", "Variables", "Sync", "Name", "Single")]
    
    [Serializable]
    public class InstructionSyncNameVariable : Instruction
    {
        [SerializeField] private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        [SerializeField] private PropertyGetString m_VariableName = new PropertyGetString("Health");
        
        public override string Title => $"Sync [{m_VariableName}] on {m_Target}";
        
        protected override Task Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return DefaultResult;
            
            string varName = m_VariableName.Get(args);
            if (string.IsNullOrEmpty(varName)) return DefaultResult;
            
            var nv = target.GetComponent<NetworkedVariables>();
            if (nv == null) nv = target.GetComponentInParent<NetworkedVariables>();
            
            if (nv == null)
            {
                Debug.LogWarning($"[SyncVariables] No NetworkedVariables on {target.name}");
                return DefaultResult;
            }
            
            nv.SyncNameVariable(varName);
            return DefaultResult;
        }
    }
}
