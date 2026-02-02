using UnityEngine;

namespace GameCreator.Runtime.Characters.Network
{
    /// <summary>
    /// Stores the current trigger context ObjectId.
    /// Set before executing a trigger from network so property getters know who triggered it.
    /// </summary>
    public static class NetworkPlayerRegistry
    {
        private static int s_CurrentTriggerOwnerId = -1;
        
        public static void SetTriggerContext(int ownerObjectId)
        {
            s_CurrentTriggerOwnerId = ownerObjectId;
        }
        
        public static void ClearTriggerContext()
        {
            s_CurrentTriggerOwnerId = -1;
        }
        
        public static int CurrentTriggerOwnerId => s_CurrentTriggerOwnerId;
    }
}
