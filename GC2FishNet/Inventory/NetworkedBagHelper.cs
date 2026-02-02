using UnityEngine;
using FishNet.Object;
using FishNet.Connection;

namespace GameCreator.Runtime.FishNet
{
    [AddComponentMenu("Game Creator/Network/Networked Bag Helper")]
    public class NetworkedBagHelper : NetworkBehaviour
    {
        [SerializeField] private bool _debugMode = false;
        
        public bool CanSync
        {
            get
            {
                if (NetworkObject == null) return false;
                if (!IsSpawned) return false;
                // Only the owner should auto-sync. Server just relays.
                return IsOwner;
            }
        }
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            
            // Late joiner requests sync
            if (!IsServerInitialized && !IsOwner)
                StartCoroutine(DelayedRequest());
        }
        
        private System.Collections.IEnumerator DelayedRequest()
        {
            yield return null;
            yield return null; // Extra frame for bag initialization
            
            var bag = GetNetworkedBag();
            if (bag != null) bag.RequestSync();
        }
        
        private NetworkedBag GetNetworkedBag()
        {
            var b = GetComponent<NetworkedBag>();
            if (b == null) b = GetComponentInChildren<NetworkedBag>();
            return b;
        }
        
        // SEND: ==================================================================================
        
        public void SendBagData(string data)
        {
            if (_debugMode) Debug.Log($"[BagHelper] SendBagData: {data.Length} chars");

            // Only owner can send bag data to avoid sync loops
            if (!IsOwner && !IsServerInitialized)
            {
                if (_debugMode) Debug.LogWarning($"[BagHelper] Cannot send bag data - not owner or server");
                return;
            }

            if (IsServerInitialized)
                RpcClientBagData(data);
            else
                RpcServerBagData(data);
        }
        
        public void RequestBagData()
        {
            if (_debugMode) Debug.Log($"[BagHelper] RequestBagData");
            RpcServerRequestBagData();
        }
        
        // SERVER RPCs: ===========================================================================
        
        [ServerRpc]
        private void RpcServerBagData(string data)
        {
            if (_debugMode) Debug.Log($"[BagHelper] Server received bag data");
            
            // Apply on server
            GetNetworkedBag()?.ApplyBagData(data);
            
            // Broadcast to clients
            RpcClientBagData(data);
        }
        
        [ServerRpc(RequireOwnership = false)]
        private void RpcServerRequestBagData(NetworkConnection conn = null)
        {
            if (_debugMode) Debug.Log($"[BagHelper] Server received request for bag data");
            
            var bag = GetNetworkedBag();
            if (bag != null)
            {
                string data = bag.SerializeBag();
                RpcTargetBagData(conn, data);
            }
        }
        
        // CLIENT RPCs: ===========================================================================
        
        [ObserversRpc(ExcludeOwner = true)]
        private void RpcClientBagData(string data)
        {
            if (_debugMode) Debug.Log($"[BagHelper] Client received bag data: {data.Length} chars");
            GetNetworkedBag()?.ApplyBagData(data);
        }
        
        [TargetRpc]
        private void RpcTargetBagData(NetworkConnection conn, string data)
        {
            if (_debugMode) Debug.Log($"[BagHelper] Target received bag data: {data.Length} chars");
            GetNetworkedBag()?.ApplyBagData(data);
        }
    }
}
