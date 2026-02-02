using System;
using UnityEngine;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.VisualScripting;

namespace GameCreator.Runtime.FishNet
{
    [Title("Is Bag Syncing")]
    [Description("Returns true if a NetworkedBag is currently applying sync data from the network. Use to prevent triggers from running during sync.")]
    [Category("FishNet/Inventory/Is Bag Syncing")]
    [Keywords("Network", "FishNet", "Inventory", "Bag", "Sync")]
    
    [Image(typeof(IconAlpha), ColorTheme.Type.Yellow)]
    
    [Serializable]
    public class ConditionIsBagSyncing : Condition
    {
        protected override string Summary => "is Bag Syncing";
        
        protected override bool Run(Args args)
        {
            return NetworkedBag.IsSyncing;
        }
    }
}
