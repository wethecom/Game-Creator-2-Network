using System;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.Characters;
using UnityEngine;

namespace GameCreator.Runtime.Common.Network
{
    [Title("Trigger Activator")]
    [Category("Network/Trigger Activator")]
    
    [Description("Returns the GameObject that activated the trigger (works correctly in multiplayer)")]
    [Image(typeof(IconPlayer), ColorTheme.Type.Yellow)]

    [Serializable]
    public class GetGameObjectTriggerActivator : PropertyTypeGetGameObject
    {
        public override GameObject Get(Args args)
        {
            if (args == null)
            {
                Debug.LogWarning("[GetTriggerActivator] Args is null");
                return null;
            }
            
            // Args.Target is who activated the trigger
            if (args.Target != null)
            {
                return args.Target;
            }
            
            // Fallback to Self (the trigger's GameObject)
            if (args.Self != null)
            {
                return args.Self;
            }
            
            Debug.LogWarning("[GetTriggerActivator] Both Target and Self are null");
            return null;
        }

        public override GameObject Get(GameObject gameObject)
        {
            // Without Args context, return the gameObject passed in
            return gameObject;
        }

        public static PropertyGetGameObject Create()
        {
            return new PropertyGetGameObject(new GetGameObjectTriggerActivator());
        }

        public override string String => "Trigger Activator";
        
        public override GameObject EditorValue => null;
    }
}
