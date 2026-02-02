using System;
using UnityEngine;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Network Camera")]
    [Description("Returns the synced camera reference for a character (where they are looking)")]
    [Version(1, 0, 0)]
    
    [Category("Network/Network Camera")]
    [Image(typeof(IconCamera), ColorTheme.Type.Yellow)]
    
    [Serializable]
    public class GetGameObjectNetworkCamera : PropertyTypeGetGameObject
    {
        [SerializeField] private PropertyGetGameObject m_Character = GetGameObjectSelf.Create();
        
        public override GameObject Get(Args args)
        {
            GameObject target = this.m_Character.Get(args);
            if (target == null) return null;
            
            NetworkedCamera netCam = target.GetComponent<NetworkedCamera>();
            if (netCam == null) netCam = target.GetComponentInChildren<NetworkedCamera>();
            if (netCam == null) netCam = target.GetComponentInParent<NetworkedCamera>();
            
            if (netCam == null) return null;
            
            return netCam.gameObject;
        }

        public override string String => $"Network Camera ({this.m_Character})";
        
        public static PropertyGetGameObject Create => new PropertyGetGameObject(
            new GetGameObjectNetworkCamera()
        );
    }
}
