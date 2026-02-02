using System;
using System.Threading.Tasks;
using UnityEngine;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;
using GameCreator.Runtime.Inventory;

namespace GameCreator.Runtime.FishNet
{
    [Title("Sync Bag")]
    [Description("Syncs the entire bag inventory to all clients. Warning: May conflict with Auto Sync if enabled on NetworkedBag.")]
    [Category("FishNet/Inventory/Sync Bag")]
    [Version(1, 0, 0)]
    [Image(typeof(IconAlpha), ColorTheme.Type.Blue)]
    [Keywords("Network", "FishNet", "Inventory", "Bag", "Sync")]
    
    [Serializable]
    public class InstructionSyncBag : Instruction
    {
        [SerializeField] private PropertyGetGameObject m_Target = GetGameObjectSelf.Create();
        
        public override string Title => $"Sync Bag on {m_Target}";
        
        protected override Task Run(Args args)
        {
            GameObject target = m_Target.Get(args);
            if (target == null) return DefaultResult;
            
            var networkedBag = target.GetComponent<NetworkedBag>();
            if (networkedBag == null) networkedBag = target.GetComponentInParent<NetworkedBag>();
            if (networkedBag == null) networkedBag = target.GetComponentInChildren<NetworkedBag>();
            
            if (networkedBag == null)
            {
                Debug.LogWarning($"[SyncBag] No NetworkedBag on {target.name}");
                return DefaultResult;
            }
            
            #if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (networkedBag.AutoSync)
            {
                Debug.LogWarning($"[SyncBag] Auto Sync is enabled on {target.name}. Manual sync may cause duplicate syncs.");
            }
            #endif
            
            networkedBag.SyncBag();
            return DefaultResult;
        }
    }
}
