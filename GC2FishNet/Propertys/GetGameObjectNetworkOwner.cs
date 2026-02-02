using System;
using UnityEngine;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.Characters.Network
{
    /// <summary>
    /// Returns the GameObject that triggered this action using NetworkObject.ObjectId.
    /// </summary>
    [Title("Trigger Owner GameObject")]
    [Category("Network/Trigger Owner GameObject")]
    [Description("Gets the GameObject that triggered this action")]
    
    [Image(typeof(IconCubeSolid), ColorTheme.Type.Yellow)]
    
    [Serializable]
    public class GetGameObjectNetworkOwner : PropertyTypeGetGameObject
    {
        public override GameObject Get(Args args)
        {
            int objectId = NetworkPlayerRegistry.CurrentTriggerOwnerId;
            
            // Network execution - context was set by RPC
            if (objectId >= 0)
            {
                var nm = global::FishNet.InstanceFinder.NetworkManager;
                if (nm != null)
                {
                    if (nm.ServerManager.Started && nm.ServerManager.Objects.Spawned.TryGetValue(objectId, out var nob))
                        return nob.gameObject;
                        
                    if (nm.ClientManager.Started && nm.ClientManager.Objects.Spawned.TryGetValue(objectId, out nob))
                        return nob.gameObject;
                }
            }
            
            // Local execution - find NetworkObject in hierarchy
            if (args.Self != null)
            {
                var nob = args.Self.GetComponentInParent<global::FishNet.Object.NetworkObject>();
                if (nob != null)
                    return nob.gameObject;
            }
            
            return null;
        }

        public override string String => "Trigger Owner GameObject";
        
        public static PropertyGetGameObject Create => new PropertyGetGameObject(
            new GetGameObjectNetworkOwner()
        );
    }
}
