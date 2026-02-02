using System;
using System.Threading.Tasks;
using UnityEngine;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Sync List Variables")]
    [Description("Syncs the entire list in NetworkedVariables to clients.")]
    [Category("FishNet/Variables/Sync List Variables")]
    [Version(1, 0, 0)]
    [Image(typeof(IconAlpha), ColorTheme.Type.Blue)]
    [Keywords("Network", "FishNet", "Variables", "Sync", "List")]
    
    [Serializable]
    public class InstructionSyncListVariables : Instruction
    {
        [SerializeField] private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        
        public override string Title => $"Sync List on {m_Target}";
        
        protected override Task Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return DefaultResult;
            
            var nv = target.GetComponent<NetworkedVariables>();
            if (nv == null) nv = target.GetComponentInParent<NetworkedVariables>();
            
            if (nv == null)
            {
                Debug.LogWarning($"[SyncVariables] No NetworkedVariables on {target.name}");
                return DefaultResult;
            }
            
            nv.SyncList();
            return DefaultResult;
        }
    }
}
