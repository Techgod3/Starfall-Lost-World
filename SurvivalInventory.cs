using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Starfall.Items
{
    public class SurvivalInventory : NetworkBehaviour
    {
        [Header("Settings")]
        public int slotCount = 24;
        public float maxCarryWeight = 50f;

        // Serialized slot list (synced manually via RPCs)
        private ItemInstance[] _slots;

        public System.Action OnInventoryChanged;

        // Hotbar
        public int hotbarSize = 6;
        private int _selectedHotbarSlot = 0;
        public ItemInstance SelectedItem => GetSlot(_selectedHotbarSlot);

        void Awake()
        {
            _slots = new ItemInstance[slotCount];
        }

        void Update()
        {
            if (!IsOwner) return;
            HandleHotbarInput();
        }

        void HandleHotbarInput()
        {
            for (int i = 0; i < hotbarSize; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    _selectedHotbarSlot = i;
            }

            if (Input.GetKeyDown(KeyCode.F) && SelectedItem != null)
                UseSelectedItemServerRpc();

            if (Input.GetKeyDown(KeyCode.G))
                DropSelectedItemServerRpc();
        }

        // ─── Slot Access ──────────────────────────────────────────
        public ItemInstance GetSlot(int idx)
        {
            if (idx < 0 || idx >= slotCount) return null;
            return _slots[idx];
        }

        public float GetCurrentWeight()
        {
            float w = 0f;
            foreach (var slot in _slots)
                if (slot != null && !slot.IsEmpty)
                    w += slot.data.weight * slot.quantity;
            return w;
        }

        // ─── Add Item ─────────────────────────────────────────────
        [ServerRpc]
        public void AddItemServerRpc(string itemId, int quantity)
        {
            var db = ItemDatabase.Instance;
            if (db == null) return;
            var data = db.GetItem(itemId);
            if (data == null) return;

            // Try stacking
            if (data.isStackable)
            {
                for (int i = 0; i < slotCount; i++)
                {
                    if (_slots[i] != null && _slots[i].data.itemId == itemId)
                    {
                        int space = data.maxStackSize - _slots[i].quantity;
                        int add = Mathf.Min(space, quantity);
                        _slots[i].quantity += add;
                        quantity -= add;
                        if (quantity <= 0) { NotifyChangedClientRpc(); return; }
                    }
                }
            }

            // New slot
            for (int i = 0; i < slotCount; i++)
            {
                if (_slots[i] == null || _slots[i].IsEmpty)
                {
                    _slots[i] = new ItemInstance(data, Mathf.Min(quantity, data.maxStackSize));
                    quantity -= _slots[i].quantity;
                    if (quantity <= 0) { NotifyChangedClientRpc(); return; }
                }
            }

            NotifyChangedClientRpc();
        }

        // ─── Remove Item ──────────────────────────────────────────
        [ServerRpc]
        public void RemoveItemServerRpc(string itemId, int quantity)
        {
            for (int i = 0; i < slotCount && quantity > 0; i++)
            {
                if (_slots[i] != null && _slots[i].data?.itemId == itemId)
                {
                    int remove = Mathf.Min(_slots[i].quantity, quantity);
                    _slots[i].quantity -= remove;
                    quantity -= remove;
                    if (_slots[i].quantity <= 0) _slots[i] = null;
                }
            }
            NotifyChangedClientRpc();
        }

        // ─── Use ──────────────────────────────────────────────────
        [ServerRpc]
        void UseSelectedItemServerRpc()
        {
            var slot = _slots[_selectedHotbarSlot];
            if (slot == null || slot.IsEmpty) return;

            var pc = GetComponent<Player.PlayerController>();
            if (pc != null) slot.data.UseOn(pc);

            slot.quantity--;
            if (slot.quantity <= 0) _slots[_selectedHotbarSlot] = null;
            NotifyChangedClientRpc();
        }

        // ─── Drop ─────────────────────────────────────────────────
        [ServerRpc]
        void DropSelectedItemServerRpc()
        {
            var slot = _slots[_selectedHotbarSlot];
            if (slot == null || slot.IsEmpty) return;

            if (slot.data.worldPrefab != null)
            {
                var drop = Instantiate(slot.data.worldPrefab,
                    transform.position + transform.forward * 1.5f,
                    Quaternion.identity);
                drop.GetComponent<NetworkObject>()?.Spawn();
            }

            _slots[_selectedHotbarSlot] = null;
            NotifyChangedClientRpc();
        }

        // ─── Has Item ─────────────────────────────────────────────
        public bool HasItem(string itemId, int quantity = 1)
        {
            int total = 0;
            foreach (var slot in _slots)
                if (slot != null && slot.data?.itemId == itemId)
                    total += slot.quantity;
            return total >= quantity;
        }

        public int CountItem(string itemId)
        {
            int total = 0;
            foreach (var slot in _slots)
                if (slot != null && slot.data?.itemId == itemId)
                    total += slot.quantity;
            return total;
        }

        [ClientRpc]
        void NotifyChangedClientRpc() => OnInventoryChanged?.Invoke();
    }

    // ─── Item Database singleton ──────────────────────────────────
    public class ItemDatabase : MonoBehaviour
    {
        public static ItemDatabase Instance { get; private set; }
        public ItemData[] allItems;

        private Dictionary<string, ItemData> _lookup;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _lookup = new Dictionary<string, ItemData>();
            foreach (var item in allItems)
                if (item != null) _lookup[item.itemId] = item;
        }

        public ItemData GetItem(string id) =>
            _lookup.TryGetValue(id, out var item) ? item : null;
    }
}
