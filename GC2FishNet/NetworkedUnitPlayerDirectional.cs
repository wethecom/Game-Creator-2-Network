using System;
using UnityEngine;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.Characters
{
    [Title("Networked Directional")]
    [Image(typeof(IconGamepadCross), ColorTheme.Type.Blue)]
    
    [Category("Networked Directional")]
    [Description(
        "Networked version of Directional player input. " +
        "Owner reads local input, non-owners receive input from network. " +
        "Use with NetworkedGC2Character component."
    )]

    [Serializable]
    public class NetworkedUnitPlayerDirectional : TUnitPlayer
    {
        // EXPOSED MEMBERS: -----------------------------------------------------------------------

        [SerializeField] private InputPropertyValueVector2 m_InputMove;

        // NETWORK MEMBERS: -----------------------------------------------------------------------
        
        [NonSerialized] private bool m_IsNetworkOwner = true;
        [NonSerialized] private Vector3 m_NetworkDirection = Vector3.zero; // World-space direction
        [NonSerialized] private bool m_NetworkInputActive = false;

        // INITIALIZERS: --------------------------------------------------------------------------

        public NetworkedUnitPlayerDirectional()
        {
            this.m_InputMove = InputValueVector2MotionPrimary.Create();
        }
        
        // OVERRIDERS: ----------------------------------------------------------------------------

        public override void OnStartup(Character character)
        {
            base.OnStartup(character);
            this.m_InputMove.OnStartup();
        }
        
        public override void OnDispose(Character character)
        {
            base.OnDispose(character);
            this.m_InputMove.OnDispose();
        }

        public override void OnDisable()
        {
            base.OnDisable();
            this.Character.Motion?.MoveToDirection(Vector3.zero, Space.World, 0);
        }

        // UPDATE METHODS: ------------------------------------------------------------------------

        public override void OnUpdate()
        {
            base.OnUpdate();
            this.m_InputMove.OnUpdate();

            this.InputDirection = Vector3.zero;
            
            if (this.m_IsNetworkOwner)
            {
                // OWNER: Read local input, compute world-space direction
                if (!this.Character.IsPlayer) return;
                
                Vector2 rawInput = this.m_IsControllable 
                    ? this.m_InputMove.Read()
                    : Vector2.zero;
                
                this.InputDirection = this.GetMoveDirection(rawInput);
            }
            else
            {
                // NON-OWNER: Use network direction directly (already world-space)
                this.InputDirection = this.m_NetworkInputActive 
                    ? this.m_NetworkDirection 
                    : Vector3.zero;
            }
            
            float speed = this.Character.Motion?.LinearSpeed ?? 0f;
            this.Character.Motion?.MoveToDirection(this.InputDirection * speed, Space.World, 0);
        }

        protected virtual Vector3 GetMoveDirection(Vector2 input)
        {
            Vector3 direction = new Vector3(input.x, 0f, input.y);
            
            Quaternion cameraRotation = this.Camera != null
                ? Quaternion.Euler(0f, this.Camera.rotation.eulerAngles.y, 0f)
                : Quaternion.identity;
            
            Vector3 moveDirection = cameraRotation * direction;
            
            moveDirection.Scale(Vector3Plane.NormalUp);
            moveDirection.Normalize();
            
            return moveDirection * direction.magnitude;
        }
        
        // NETWORK METHODS: -----------------------------------------------------------------------
        
        /// <summary>
        /// Set up as network owner (reads local input)
        /// </summary>
        public void SetAsNetworkOwner()
        {
            this.m_IsNetworkOwner = true;
            this.m_NetworkInputActive = false;
        }
        
        /// <summary>
        /// Set up as network proxy (receives network input)
        /// </summary>
        public void SetAsNetworkProxy()
        {
            this.m_IsNetworkOwner = false;
            this.m_NetworkInputActive = false;
        }
        
        /// <summary>
        /// Get the current world-space input direction (for owner to send)
        /// </summary>
        public Vector3 GetWorldInputDirection()
        {
            return this.InputDirection;
        }
        
        /// <summary>
        /// Set the network input direction (world-space, for non-owner)
        /// </summary>
        public void SetNetworkDirection(Vector3 worldDirection)
        {
            this.m_NetworkDirection = worldDirection;
            this.m_NetworkInputActive = worldDirection.sqrMagnitude > 0.001f;
        }
        
        /// <summary>
        /// Clear network input (stop movement)
        /// </summary>
        public void ClearNetworkInput()
        {
            this.m_NetworkDirection = Vector3.zero;
            this.m_NetworkInputActive = false;
        }
        
        // STRING: --------------------------------------------------------------------------------

        public override string ToString() => "Networked Directional";
    }
}
