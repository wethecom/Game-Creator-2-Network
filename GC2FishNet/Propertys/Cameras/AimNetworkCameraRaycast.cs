using System;
using GameCreator.Runtime.Cameras;
using GameCreator.Runtime.Common;
using UnityEngine;

namespace GameCreator.Runtime.Shooter
{
    [Title("Network Camera Center with Raycast")]
    [Description("Aims towards the first intersected object from the synced network camera")]
    
    [Category("Network Camera Center with Raycast")]
    [Image(typeof(IconCamera), ColorTheme.Type.Yellow, typeof(OverlayPhysics))]
    
    [Serializable]
    public class AimNetworkCameraRaycast : TAim
    {
        // CONSTANTS: -----------------------------------------------------------------------------

        private const float INFINITY = 999f; 
        
        // EXPOSED MEMBERS: -----------------------------------------------------------------------

        [SerializeField] private PropertyGetGameObject m_Character = GetGameObjectSelf.Create();
        [SerializeField] private LayerMask m_LayerMask = Physics.DefaultRaycastLayers;
        
        // PUBLIC METHODS: ------------------------------------------------------------------------
        
        public override Vector3 GetPoint(Args args)
        {
            Vector3 defaultDirection = Vector3.forward * INFINITY;
            
            // Get character to find NetworkedCamera
            GameObject character = this.m_Character.Get(args);
            if (character == null)
            {
                return args.Self.transform.TransformPoint(defaultDirection);
            }
            
            // Find NetworkedCamera
            GameCreator.Runtime.VisualScripting.NetworkedCamera netCam = 
                character.GetComponent<GameCreator.Runtime.VisualScripting.NetworkedCamera>();
            if (netCam == null) 
                netCam = character.GetComponentInChildren<GameCreator.Runtime.VisualScripting.NetworkedCamera>();
            if (netCam == null) 
                netCam = character.GetComponentInParent<GameCreator.Runtime.VisualScripting.NetworkedCamera>();
            
            if (netCam == null)
            {
                return args.Self.transform.TransformPoint(defaultDirection);
            }
            
            Transform camera = netCam.CameraReference;
            if (camera == null)
            {
                return args.Self.transform.TransformPoint(defaultDirection);
            }
            
            Vector3 cameraDirection = camera.TransformDirection(Vector3.forward);
            
            Ray cameraRay = new Ray(camera.position, cameraDirection);
            Vector3 raySource = args.Self.transform.position.ProjectPointOntoRay(cameraRay);
            
            bool isHit = Physics.Raycast(
                raySource,
                cameraDirection.normalized,
                out RaycastHit hit,
                INFINITY,
                this.m_LayerMask,
                QueryTriggerInteraction.Ignore
            );
            
            return isHit ? hit.point : camera.TransformPoint(defaultDirection);
        }
    }
}
