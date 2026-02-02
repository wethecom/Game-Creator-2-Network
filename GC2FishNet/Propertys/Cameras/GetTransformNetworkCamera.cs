using System;
using UnityEngine;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Network Camera Direction")]
    [Description("Returns the transform showing where a character's camera is pointing")]
    [Version(1, 0, 0)]
    
    [Category("Network/Network Camera Direction")]
    [Image(typeof(IconCamera), ColorTheme.Type.Yellow)]
    
    [Serializable]
    public class GetTransformNetworkCamera : PropertyTypeGetPosition
    {
        public enum Data
        {
            Position,
            Forward,
            Rotation
        }
        
        [SerializeField] private PropertyGetGameObject m_Character = GetGameObjectSelf.Create();
        [SerializeField] private Data m_Data = Data.Forward;
        
        public override Vector3 Get(Args args)
        {
            GameObject target = this.m_Character.Get(args);
            if (target == null) return Vector3.zero;
            
            NetworkedCamera netCam = target.GetComponent<NetworkedCamera>();
            if (netCam == null) netCam = target.GetComponentInChildren<NetworkedCamera>();
            if (netCam == null) netCam = target.GetComponentInParent<NetworkedCamera>();
            
            if (netCam == null) return Vector3.zero;
            
            Transform camRef = netCam.CameraReference;
            
            switch (this.m_Data)
            {
                case Data.Position:
                    return camRef.position;
                case Data.Forward:
                    return camRef.forward;
                case Data.Rotation:
                    return camRef.eulerAngles;
                default:
                    return Vector3.zero;
            }
        }

        public override string String => $"Network Camera {this.m_Data} ({this.m_Character})";
        
        public static PropertyGetPosition Create => new PropertyGetPosition(
            new GetTransformNetworkCamera()
        );
    }
}
