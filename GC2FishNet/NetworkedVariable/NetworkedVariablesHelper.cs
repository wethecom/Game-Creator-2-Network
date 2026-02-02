using System.Collections.Generic;
using UnityEngine;
using FishNet.Object;
using FishNet.Connection;

namespace GameCreator.Runtime.FishNet
{
    [AddComponentMenu("Game Creator/Network/Networked Variables Helper")]
    public class NetworkedVariablesHelper : NetworkBehaviour
    {
        [SerializeField] private bool _debugMode = false;
        
        public bool CanSync
        {
            get
            {
                if (NetworkObject == null) return false;
                if (!IsSpawned) return false;
                return IsOwner || IsServerInitialized;
            }
        }
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsServerInitialized && !IsOwner)
                StartCoroutine(DelayedRequest());
        }
        
        private System.Collections.IEnumerator DelayedRequest()
        {
            yield return null;
            var vars = GetVars();
            if (vars != null) vars.RequestSync();
        }
        
        private NetworkedVariables GetVars()
        {
            // NetworkedVariables might be on this object or a child
            var v = GetComponent<NetworkedVariables>();
            if (v == null) v = GetComponentInChildren<NetworkedVariables>();
            return v;
        }
        
        // NAME VARIABLES ========================================================================
        
        public void SendNameVariables(Dictionary<string, string> data)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] SendNameVariables: {data.Count} items");
            if (IsServerInitialized)
                RpcClientNameVars(data);
            else
                RpcServerNameVars(data);
        }
        
        public void SendNameVariable(string name, string val)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] SendNameVariable: {name}");
            if (IsServerInitialized)
                RpcClientNameVar(name, val);
            else
                RpcServerNameVar(name, val);
        }
        
        public void RequestNameVariables() => RpcServerRequestNameVars();
        
        [ServerRpc]
        private void RpcServerNameVars(Dictionary<string, string> data)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Server received {data.Count} name vars");
            GetVars()?.ApplyNameVariables(data);
            RpcClientNameVars(data);
        }
        
        [ServerRpc]
        private void RpcServerNameVar(string name, string val)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Server received {name}");
            GetVars()?.ApplyNameVariable(name, val);
            RpcClientNameVar(name, val);
        }
        
        [ServerRpc(RequireOwnership = false)]
        private void RpcServerRequestNameVars(NetworkConnection conn = null)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Server received request for name vars");
            var vars = GetVars();
            if (vars != null)
                RpcTargetNameVars(conn, vars.GetNameData());
        }
        
        [ObserversRpc(ExcludeOwner = true)]
        private void RpcClientNameVars(Dictionary<string, string> data)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Client received {data.Count} name vars");
            GetVars()?.ApplyNameVariables(data);
        }
        
        [ObserversRpc(ExcludeOwner = true)]
        private void RpcClientNameVar(string name, string val)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Client received {name}");
            GetVars()?.ApplyNameVariable(name, val);
        }
        
        [TargetRpc]
        private void RpcTargetNameVars(NetworkConnection conn, Dictionary<string, string> data)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Target received {data.Count} name vars");
            GetVars()?.ApplyNameVariables(data);
        }
        
        // LIST VARIABLES ========================================================================
        
        public void SendList(List<string> data)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] SendList: {data.Count} items");
            if (IsServerInitialized)
                RpcClientList(data);
            else
                RpcServerList(data);
        }
        
        public void SendListIndex(int index, string val)
        {
            if (IsServerInitialized)
                RpcClientListIndex(index, val);
            else
                RpcServerListIndex(index, val);
        }
        
        public void RequestList() => RpcServerRequestList();
        
        [ServerRpc]
        private void RpcServerList(List<string> data)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Server received {data.Count} list items");
            GetVars()?.ApplyList(data);
            RpcClientList(data);
        }
        
        [ServerRpc]
        private void RpcServerListIndex(int index, string val)
        {
            GetVars()?.ApplyListIndex(index, val);
            RpcClientListIndex(index, val);
        }
        
        [ServerRpc(RequireOwnership = false)]
        private void RpcServerRequestList(NetworkConnection conn = null)
        {
            var vars = GetVars();
            if (vars != null)
                RpcTargetList(conn, vars.GetListData());
        }
        
        [ObserversRpc(ExcludeOwner = true)]
        private void RpcClientList(List<string> data)
        {
            if (_debugMode) Debug.Log($"[VariablesHelper] Client received {data.Count} list items");
            GetVars()?.ApplyList(data);
        }
        
        [ObserversRpc(ExcludeOwner = true)]
        private void RpcClientListIndex(int index, string val)
        {
            GetVars()?.ApplyListIndex(index, val);
        }
        
        [TargetRpc]
        private void RpcTargetList(NetworkConnection conn, List<string> data)
        {
            GetVars()?.ApplyList(data);
        }
    }
}
