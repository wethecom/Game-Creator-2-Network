using System;
using UnityEngine;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.Characters;

namespace GameCreator.Runtime.Characters.Network
{
    /// <summary>
    /// Returns the Character that triggered this action using NetworkObject.ObjectId.
    /// </summary>
    [Title("Trigger Owner Character")]
    [Category("Network/Trigger Owner Character")]
    [Description("Gets the Character that triggered this action")]
    
    [Image(typeof(IconCharacter), ColorTheme.Type.Yellow)]
    
    [Serializable]
    public class GetCharacterNetworkOwner : PropertyTypeGetGameObject
    {
        public override GameObject Get(Args args)
        {
            int objectId = NetworkPlayerRegistry.CurrentTriggerOwnerId;
            
            // Network execution - context was set by RPC
            if (objectId >= 0)
            {
                var nob = FindNetworkObject(objectId);
                if (nob != null)
                {
                    Character character = nob.GetComponent<Character>();
                    return character != null ? character.gameObject : null;
                }
            }
            
            // Local execution - find NetworkObject in hierarchy
            if (args.Self != null)
            {
                var nob = args.Self.GetComponentInParent<global::FishNet.Object.NetworkObject>();
                if (nob != null)
                {
                    Character character = nob.GetComponent<Character>();
                    return character != null ? character.gameObject : null;
                }
            }
            
            return null;
        }
        
        private global::FishNet.Object.NetworkObject FindNetworkObject(int objectId)
        {
            var nm = global::FishNet.InstanceFinder.NetworkManager;
            if (nm == null) return null;
            
            if (nm.ServerManager.Started && nm.ServerManager.Objects.Spawned.TryGetValue(objectId, out var nob))
                return nob;
                
            if (nm.ClientManager.Started && nm.ClientManager.Objects.Spawned.TryGetValue(objectId, out nob))
                return nob;
                
            return null;
        }

        public override string String => "Trigger Owner Character";
        
        public static PropertyGetGameObject Create => new PropertyGetGameObject(
            new GetCharacterNetworkOwner()
        );
    }
}
