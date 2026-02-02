using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using FishNet.Object;
using FishNet.Connection;
using GameCreator.Runtime.Inventory;
using GameCreator.Runtime.Common;

namespace GameCreator.Runtime.FishNet
{
    [AddComponentMenu("Game Creator/Network/Networked Bag")]
    [RequireComponent(typeof(Bag))]
    public class NetworkedBag : MonoBehaviour
    {
        // SERIALIZED FIELDS: ---------------------------------------------------------------------
        
        [Header("Network")]
        [SerializeField] private NetworkObject _networkObject;
        
        [Header("Settings")]
        [SerializeField] private bool _autoSync = true;
        [SerializeField] private bool _syncWealth = true;
        [SerializeField] private bool _syncEquipment = true;
        [SerializeField] private bool _debugMode = false;
        
        // PRIVATE FIELDS: ------------------------------------------------------------------------
        
        private Bag _bag;
        private NetworkedBagHelper _helper;
        private bool _isApplying;
        
        // STATIC: --------------------------------------------------------------------------------
        
        /// <summary>
        /// True when any NetworkedBag is applying sync data. 
        /// Check this in triggers to avoid running logic on synced events.
        /// </summary>
        public static bool IsSyncing { get; private set; }
        
        // PROPERTIES: ----------------------------------------------------------------------------
        
        public Bag Bag => _bag;
        public bool AutoSync => _autoSync;
        
        // EDITOR: --------------------------------------------------------------------------------
        
        #if UNITY_EDITOR
        private void OnValidate()
        {
            if (_networkObject == null)
                _networkObject = GetComponentInParent<NetworkObject>();
            
            if (_networkObject != null)
            {
                if (_networkObject.GetComponent<NetworkedBagHelper>() == null)
                {
                    UnityEditor.Undo.AddComponent<NetworkedBagHelper>(_networkObject.gameObject);
                    Debug.Log($"[NetworkedBag] Added NetworkedBagHelper to {_networkObject.name}");
                }
            }
        }
        #endif
        
        // INITIALIZATION: ------------------------------------------------------------------------
        
        private void Awake()
        {
            _bag = GetComponent<Bag>();
            
            if (_networkObject == null)
            {
                Debug.LogError($"[NetworkedBag] No NetworkObject assigned on {gameObject.name}");
                return;
            }
            
            _helper = _networkObject.GetComponent<NetworkedBagHelper>();
            if (_helper == null)
            {
                Debug.LogError($"[NetworkedBag] No NetworkedBagHelper on '{_networkObject.name}'!");
                return;
            }
        }
        
        private void Start()
        {
            if (_autoSync && _bag != null)
            {
                _bag.Content.EventChange += OnBagChanged;
                
                if (_syncWealth)
                    _bag.Wealth.EventChange += OnWealthChanged;
                
                if (_syncEquipment)
                    _bag.Equipment.EventChange += OnEquipmentChanged;
            }
        }
        
        private void OnDestroy()
        {
            if (_autoSync && _bag != null)
            {
                _bag.Content.EventChange -= OnBagChanged;
                
                if (_syncWealth)
                    _bag.Wealth.EventChange -= OnWealthChanged;
                
                if (_syncEquipment)
                    _bag.Equipment.EventChange -= OnEquipmentChanged;
            }
        }
        
        private void OnBagChanged()
        {
            if (_isApplying) return;
            if (_helper == null || !_helper.CanSync) return;
            
            if (_debugMode) Debug.Log($"[NetworkedBag] Bag changed, syncing...");
            SyncBag();
        }
        
        private void OnWealthChanged(IdString currencyId, int prev, int next)
        {
            if (_isApplying) return;
            if (_helper == null || !_helper.CanSync) return;
            
            if (_debugMode) Debug.Log($"[NetworkedBag] Wealth changed: {currencyId.String} {prev} -> {next}");
            SyncBag();
        }
        
        private void OnEquipmentChanged(RuntimeItem runtimeItem, int slotIndex)
        {
            if (_isApplying) return;
            if (_helper == null || !_helper.CanSync) return;
            
            if (_debugMode) Debug.Log($"[NetworkedBag] Equipment changed: slot {slotIndex}");
            SyncBag();
        }
        
        // PUBLIC API: ----------------------------------------------------------------------------
        
        /// <summary>
        /// Manually sync the entire bag to all clients
        /// </summary>
        public void SyncBag()
        {
            if (_helper == null || !_helper.CanSync)
            {
                if (_debugMode) Debug.Log($"[NetworkedBag] Cannot sync (not owner/server)");
                return;
            }
            
            string data = SerializeBag();
            if (_debugMode) Debug.Log($"[NetworkedBag] Sending: {data}");
            _helper.SendBagData(data);
        }
        
        /// <summary>
        /// Request bag sync from server (for late joiners)
        /// </summary>
        public void RequestSync()
        {
            if (_helper != null)
                _helper.RequestBagData();
        }
        
        // SERIALIZATION: -------------------------------------------------------------------------
        
        internal string SerializeBag()
        {
            if (_bag == null) return "";
            
            StringBuilder sb = new StringBuilder();
            
            // Serialize items: ITEMS~itemId;count;x;y|itemId;count;x;y
            sb.Append("ITEMS~");
            List<Cell> cells = _bag.Content.CellList;
            bool firstItem = true;
            
            foreach (Cell cell in cells)
            {
                if (cell == null || cell.Available) continue;
                
                Item item = cell.Item;
                if (item == null) continue;
                
                string itemId = item.ID.String;
                int count = cell.Count;
                Vector2Int pos = _bag.Content.FindPosition(cell.RootRuntimeItemID);
                
                if (!firstItem) sb.Append('|');
                sb.Append($"{itemId};{count};{pos.x};{pos.y}");
                firstItem = false;
            }
            
            // Serialize wealth: #WEALTH~currencyId;amount|currencyId;amount
            if (_syncWealth)
            {
                sb.Append("#WEALTH~");
                bool firstWealth = true;
                
                foreach (IdString currencyId in _bag.Wealth.List)
                {
                    int amount = _bag.Wealth.Get(currencyId);
                    if (amount > 0)
                    {
                        if (!firstWealth) sb.Append('|');
                        sb.Append($"{currencyId.String};{amount}");
                        firstWealth = false;
                    }
                }
            }
            
            // Serialize equipment: #EQUIP~slotIndex;itemId|slotIndex;itemId
            if (_syncEquipment)
            {
                sb.Append("#EQUIP~");
                bool firstEquip = true;
                
                for (int i = 0; i < _bag.Equipment.Count; i++)
                {
                    IdString runtimeItemId = _bag.Equipment.GetSlotRootRuntimeItemID(i);
                    if (string.IsNullOrEmpty(runtimeItemId.String)) continue;
                    
                    RuntimeItem runtimeItem = _bag.Content.GetRuntimeItem(runtimeItemId);
                    if (runtimeItem == null) continue;
                    
                    string itemId = runtimeItem.Item.ID.String;
                    
                    if (!firstEquip) sb.Append('|');
                    sb.Append($"{i};{itemId}");
                    firstEquip = false;
                }
            }
            
            return sb.ToString();
        }
        
        internal void ApplyBagData(string data)
        {
            if (_bag == null) return;
            
            _isApplying = true;
            IsSyncing = true;
            
            try
            {
                if (string.IsNullOrEmpty(data))
                {
                    ClearBag();
                    if (_debugMode) Debug.Log($"[NetworkedBag] Applied empty bag");
                    return;
                }
                
                // Parse sections
                string itemsData = "";
                string wealthData = "";
                string equipData = "";
                
                // Find section markers
                int wealthIndex = data.IndexOf("#WEALTH~");
                int equipIndex = data.IndexOf("#EQUIP~");
                
                // Extract items section
                int itemsEnd = wealthIndex >= 0 ? wealthIndex : (equipIndex >= 0 ? equipIndex : data.Length);
                itemsData = data.Substring(0, itemsEnd);
                if (itemsData.StartsWith("ITEMS~"))
                    itemsData = itemsData.Substring(6);
                
                // Extract wealth section
                if (wealthIndex >= 0)
                {
                    int wealthEnd = equipIndex >= 0 ? equipIndex : data.Length;
                    wealthData = data.Substring(wealthIndex + 8, wealthEnd - wealthIndex - 8);
                }
                
                // Extract equipment section
                if (equipIndex >= 0)
                {
                    equipData = data.Substring(equipIndex + 7);
                }
                
                // Apply in order: items first, then wealth, then equipment
                ApplyItemsData(itemsData);
                
                if (_syncWealth && !string.IsNullOrEmpty(wealthData))
                    ApplyWealthData(wealthData);
                
                if (_syncEquipment && !string.IsNullOrEmpty(equipData))
                    ApplyEquipmentData(equipData);
            }
            finally
            {
                _isApplying = false;
                IsSyncing = false;
            }
        }
        
        private void ApplyItemsData(string data)
        {
            ClearBag();
            
            if (string.IsNullOrEmpty(data)) return;
            
            string[] entries = data.Split('|');
            foreach (string entry in entries)
            {
                if (string.IsNullOrEmpty(entry)) continue;
                
                string[] parts = entry.Split(';');
                if (parts.Length < 4) continue;
                
                string itemId = parts[0];
                int.TryParse(parts[1], out int count);
                int.TryParse(parts[2], out int posX);
                int.TryParse(parts[3], out int posY);
                
                Item item = FindItemById(itemId);
                if (item == null)
                {
                    if (_debugMode) Debug.LogWarning($"[NetworkedBag] Item not found: {itemId}");
                    continue;
                }
                
                Vector2Int position = new Vector2Int(posX, posY);
                for (int i = 0; i < count; i++)
                {
                    _bag.Content.AddType(item, position, i > 0);
                }
                
                if (_debugMode) Debug.Log($"[NetworkedBag] Added {count}x {item.name} at {position}");
            }
        }
        
        private void ApplyWealthData(string data)
        {
            if (string.IsNullOrEmpty(data)) return;
            
            // Clear existing wealth
            foreach (IdString currencyId in new List<IdString>(_bag.Wealth.List))
            {
                _bag.Wealth.Set(currencyId, 0);
            }
            
            // Apply new wealth
            string[] entries = data.Split('|');
            foreach (string entry in entries)
            {
                if (string.IsNullOrEmpty(entry)) continue;
                
                string[] parts = entry.Split(';');
                if (parts.Length < 2) continue;
                
                string currencyIdStr = parts[0];
                int.TryParse(parts[1], out int amount);
                
                IdString currencyId = new IdString(currencyIdStr);
                _bag.Wealth.Set(currencyId, amount);
                
                if (_debugMode) Debug.Log($"[NetworkedBag] Set currency {currencyIdStr} = {amount}");
            }
        }
        
        private void ApplyEquipmentData(string data)
        {
            if (string.IsNullOrEmpty(data)) return;
            
            // Unequip all first
            for (int i = 0; i < _bag.Equipment.Count; i++)
            {
                _ = _bag.Equipment.UnequipFromIndex(i);
            }
            
            // Apply equipment
            string[] entries = data.Split('|');
            foreach (string entry in entries)
            {
                if (string.IsNullOrEmpty(entry)) continue;
                
                string[] parts = entry.Split(';');
                if (parts.Length < 2) continue;
                
                int.TryParse(parts[0], out int slotIndex);
                string itemId = parts[1];
                
                // Find a RuntimeItem of this type in the bag
                Item item = FindItemById(itemId);
                if (item == null)
                {
                    if (_debugMode) Debug.LogWarning($"[NetworkedBag] Equipment item not found: {itemId}");
                    continue;
                }
                
                RuntimeItem runtimeItem = _bag.Content.FindRuntimeItem(item);
                if (runtimeItem == null)
                {
                    if (_debugMode) Debug.LogWarning($"[NetworkedBag] No RuntimeItem in bag for: {itemId}");
                    continue;
                }
                
                // Equip to the slot
                _ = _bag.Equipment.EquipToIndex(runtimeItem, slotIndex);
                
                if (_debugMode) Debug.Log($"[NetworkedBag] Equipped {item.name} to slot {slotIndex}");
            }
        }
        
        private void ClearBag()
        {
            // Unequip all first
            for (int i = 0; i < _bag.Equipment.Count; i++)
            {
                _ = _bag.Equipment.UnequipFromIndex(i);
            }
            
            // Then clear items
            List<Cell> cells = new List<Cell>(_bag.Content.CellList);
            foreach (Cell cell in cells)
            {
                if (cell == null || cell.Available) continue;
                
                while (cell.Count > 0)
                {
                    RuntimeItem item = cell.Peek();
                    if (item != null)
                        _bag.Content.Remove(item);
                    else
                        break;
                }
            }
        }
        
        private Item FindItemById(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            
            foreach (Item item in InventoryRepository.Get.Items.List)
            {
                if (item.ID.String == itemId)
                    return item;
            }
            
            return null;
        }
    }
}
