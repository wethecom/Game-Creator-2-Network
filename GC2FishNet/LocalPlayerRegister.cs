using UnityEngine;
using FishNet.Object;
using GameCreator.Runtime.Characters;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.Characters.Network
{
    /// <summary>
    /// Registers the local player with GC2's ShortcutPlayer system.
    /// This ensures GetGameObjectPlayer and "Player" references work correctly in multiplayer.
    /// 
    /// Automatically attached behavior - add to your player prefab alongside NetworkedGC2Character.
    /// </summary>
    [AddComponentMenu("Game Creator/Network/Local Player Register")]
    [RequireComponent(typeof(Character))]
    public class LocalPlayerRegister : NetworkBehaviour
    {
        [Header("Settings")]
        [SerializeField, Tooltip("Automatically register as player when owner")]
        private bool _autoRegister = true;
        
        [SerializeField, Tooltip("Mark Character.IsPlayer = true for owner")]
        private bool _setIsPlayer = true;
        
        [Header("Debug")]
        [SerializeField] private bool _debugMode = false;
        
        private Character _character;
        
        private void Awake()
        {
            _character = GetComponent<Character>();
        }
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            
            if (IsOwner && _autoRegister)
            {
                RegisterAsLocalPlayer();
            }
        }
        
        public override void OnStopClient()
        {
            base.OnStopClient();
            
            if (IsOwner)
            {
                UnregisterAsLocalPlayer();
            }
        }
        
        /// <summary>
        /// Register this character as the local player for GC2
        /// </summary>
        public void RegisterAsLocalPlayer()
        {
            // Set GC2's ShortcutPlayer
            ShortcutPlayer.Change(gameObject);
            
            // Mark as player character
            if (_setIsPlayer && _character != null)
            {
                _character.IsPlayer = true;
            }
            
            if (_debugMode)
                Debug.Log($"[LocalPlayerRegister] Registered {gameObject.name} as local player");
        }
        
        /// <summary>
        /// Unregister this character as the local player
        /// </summary>
        public void UnregisterAsLocalPlayer()
        {
            // Only clear if we're currently the player
            if (ShortcutPlayer.Instance == gameObject)
            {
                ShortcutPlayer.Change(null);
            }
            
            if (_setIsPlayer && _character != null)
            {
                _character.IsPlayer = false;
            }
            
            if (_debugMode)
                Debug.Log($"[LocalPlayerRegister] Unregistered {gameObject.name} as local player");
        }
        
        /// <summary>
        /// Check if this is the local player
        /// </summary>
        public bool IsLocalPlayer => IsOwner && ShortcutPlayer.Instance == gameObject;
    }
}
