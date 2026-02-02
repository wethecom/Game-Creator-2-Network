using System;
using System.Threading.Tasks;
using UnityEngine;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Sync List Index")]
    [Description("Syncs a single list index to clients.")]
    [Category("FishNet/Variables/Sync List Index")]
    [Version(1, 0, 0)]
    [Image(typeof(IconAlpha), ColorTheme.Type.Green)]
    [Keywords("Network", "FishNet", "Variables", "Sync", "List", "Index")]
    
    [Serializable]
    public class InstructionSyncListIndex : Instruction
    {
        [SerializeField] private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        [SerializeField] private PropertyGetInteger m_Index = new PropertyGetInteger(0);
        
        public override string Title => $"Sync List [{m_Index}] on {m_Target}";
        
        protected override Task Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return DefaultResult;
            
            int index = (int)m_Index.Get(args);
            
            var nv = target.GetComponent<NetworkedVariables>();
            if (nv == null) nv = target.GetComponentInParent<NetworkedVariables>();
            
            if (nv == null)
            {
                Debug.LogWarning($"[SyncVariables] No NetworkedVariables on {target.name}");
                return DefaultResult;
            }
            
            nv.SyncListIndex(index);
            return DefaultResult;
        }
    }
}
