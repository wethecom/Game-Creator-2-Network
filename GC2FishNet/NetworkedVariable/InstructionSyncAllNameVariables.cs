using System;
using System.Threading.Tasks;
using UnityEngine;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Sync All Name Variables")]
    [Description("Syncs all name variables in NetworkedVariables to clients.")]
    [Category("FishNet/Variables/Sync All Name Variables")]
    [Version(1, 0, 0)]
    [Image(typeof(IconDice), ColorTheme.Type.Blue)]
    [Keywords("Network", "FishNet", "Variables", "Sync", "Name")]
    
    [Serializable]
    public class InstructionSyncAllNameVariables : Instruction
    {
        [SerializeField] private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        
        public override string Title => $"Sync Name Variables on {m_Target}";
        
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
            
            nv.SyncAllNameVariables();
            return DefaultResult;
        }
    }
}
