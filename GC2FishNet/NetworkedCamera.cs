using UnityEngine;
using FishNet.Object;

namespace GameCreator.Runtime.VisualScripting
{
    /// <summary>
    /// Dummy camera that mirrors owner's Main Camera and syncs to all clients.
    /// Syncs LOCAL offset from character so it works regardless of world position.
    /// </summary>
    [AddComponentMenu("Game Creator/Visual Scripting/Networked Camera")]
    public class NetworkedCamera : NetworkBehaviour
    {
        [Header("Sync Settings")]
        [SerializeField] private float m_SyncRate = 30f;
        
        [Header("Debug")]
        [SerializeField] private bool m_DebugMode = false;
        
        // PRIVATE FIELDS: ------------------------------------------------------------------------
        
        private Camera m_MainCamera;
        private Transform m_CharacterRoot;
        private float m_LastSyncTime;
        private Vector3 m_LastSentLocalPos;
        private Quaternion m_LastSentLocalRot;
        
        // PROPERTIES: ----------------------------------------------------------------------------
        
        /// <summary>
        /// Returns the correct camera transform:
        /// - Owner: Main Camera (the real one)
        /// - Non-owner: This transform (synced dummy)
        /// </summary>
        public Transform CameraReference
        {
            get
            {
                if (IsSpawned && IsOwner && m_MainCamera != null)
                    return m_MainCamera.transform;
                
                return this.transform;
            }
        }
        
        // INITIALIZATION: ------------------------------------------------------------------------
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            
            // Find the character root (NetworkObject's transform)
            NetworkObject nob = GetComponentInParent<NetworkObject>();
            m_CharacterRoot = nob != null ? nob.transform : transform.parent;
            
            if (IsOwner)
            {
                m_MainCamera = Camera.main;
                
                if (m_DebugMode)
                    Debug.Log($"[NetworkedCamera] Owner - syncing Main Camera offset");
            }
            else
            {
                if (m_DebugMode)
                    Debug.Log($"[NetworkedCamera] Non-owner - receiving camera sync");
            }
        }
        
        private void Update()
        {
            if (!IsSpawned) return;
            if (!IsOwner) return;
            if (m_MainCamera == null)
            {
                m_MainCamera = Camera.main;
                if (m_MainCamera == null) return;
            }
            
            // Mirror main camera locally (world position)
            transform.position = m_MainCamera.transform.position;
            transform.rotation = m_MainCamera.transform.rotation;
            
            // Sync to others
            float interval = 1f / m_SyncRate;
            if (Time.time - m_LastSyncTime >= interval)
            {
                m_LastSyncTime = Time.time;
                SyncToOthers();
            }
        }
        
        // NETWORK SYNC: --------------------------------------------------------------------------
        
        private void SyncToOthers()
        {
            if (m_CharacterRoot == null) return;
            
            // Convert to local space relative to character
            Vector3 localPos = m_CharacterRoot.InverseTransformPoint(m_MainCamera.transform.position);
            Quaternion localRot = Quaternion.Inverse(m_CharacterRoot.rotation) * m_MainCamera.transform.rotation;
            
            if (Vector3.Distance(localPos, m_LastSentLocalPos) > 0.01f ||
                Quaternion.Angle(localRot, m_LastSentLocalRot) > 0.5f)
            {
                m_LastSentLocalPos = localPos;
                m_LastSentLocalRot = localRot;
                ServerSendCameraSync(localPos, localRot);
            }
        }
        
        [ServerRpc]
        private void ServerSendCameraSync(Vector3 localPosition, Quaternion localRotation)
        {
            if (m_DebugMode)
                Debug.Log($"[NetworkedCamera] Server received sync: pos={localPosition}, rot={localRotation.eulerAngles}");
            
            ClientReceiveCameraSync(localPosition, localRotation);
        }
        
        [ObserversRpc(ExcludeOwner = true)]
        private void ClientReceiveCameraSync(Vector3 localPosition, Quaternion localRotation)
        {
            if (m_CharacterRoot == null) return;
            
            // Convert back to world space relative to character's current position
            transform.position = m_CharacterRoot.TransformPoint(localPosition);
            transform.rotation = m_CharacterRoot.rotation * localRotation;
            
            if (m_DebugMode)
                Debug.Log($"[NetworkedCamera] Applied sync: worldPos={transform.position}, worldRot={transform.rotation.eulerAngles}");
        }
    }
}
