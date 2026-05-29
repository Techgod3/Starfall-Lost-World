using UnityEngine;

namespace Starfall.Items
{
    public enum ItemCategory
    {
        Resource,   // Debris, ore, alien crystal, quantum fuel
        Food,       // Rations, alien fruit, water
        Tool,       // Laser cutter, mining drill, plasma axe
        Weapon,     // Pulse rifle, energy spear, shock grenade
        Utility,    // Jetpack, scanner drone, portable fabricator
        Armor,      // Armor vest, radiation suit
        Medicine,   // Medkit, antidote, oxygen canister
        BuildingMaterial,
        QuestItem
    }

    public enum ItemEffect
    {
        None,
        RestoreHealth,
        RestoreHunger,
        RestoreThirst,
        RestoreOxygen,
        GrantJetpack,
        CureRadiation,
        CureAcid,
        GrantNightVision,
        RepairShip
    }

    [CreateAssetMenu(fileName = "NewItem", menuName = "Starfall/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Identity")]
        public string itemId;
        public string itemName;
        [TextArea] public string itemDescription;
        public Sprite icon;
        public GameObject worldPrefab;

        [Header("Category")]
        public ItemCategory category;
        public bool isStackable = true;
        public int maxStackSize = 99;
        public float weight = 0.5f;

        [Header("Value")]
        public int craftValue = 10;

        [Header("On-Use Effect")]
        public ItemEffect useEffect = ItemEffect.None;
        public float effectAmount = 0f;
        public float effectDuration = 0f;  // 0 = instant

        [Header("Weapon Stats")]
        public float damage = 0f;
        public float attackRange = 2f;
        public float fireRate = 1f;
        public float energyCost = 0f;
        public GameObject projectilePrefab;

        [Header("Tool Stats")]
        public float gatherSpeed = 1f;
        public float gatherYield = 1f;
        public string[] gatherableTags;  // e.g. "OreNode", "Tree", "Crystal"

        // ─── Apply effect to player ───────────────────────────────
        public void UseOn(Player.PlayerController pc)
        {
            switch (useEffect)
            {
                case ItemEffect.RestoreHealth:  pc.Heal(effectAmount); break;
                case ItemEffect.RestoreHunger:  pc.ConsumeFood(effectAmount, 0f); break;
                case ItemEffect.RestoreThirst:  pc.ConsumeFood(0f, effectAmount); break;
                case ItemEffect.RestoreOxygen:  pc.RestoreOxygen(effectAmount); break;
                case ItemEffect.GrantJetpack:
                    pc.hasJetpack = true;
                    break;
                case ItemEffect.CureRadiation:
                case ItemEffect.CureAcid:
                    pc.Heal(effectAmount);
                    break;
            }
        }

        // ─── Preset factory methods ───────────────────────────────
        public static ItemData[] GetAllStarterItems()
        {
            // In production, load from Resources or Addressables.
            // This is a descriptor list for reference.
            return new ItemData[0];
        }
    }

    // ─── Item Instance (runtime) ──────────────────────────────────
    [System.Serializable]
    public class ItemInstance
    {
        public ItemData data;
        public int quantity;
        public float durability = 100f;

        public ItemInstance(ItemData data, int qty = 1)
        {
            this.data = data;
            this.quantity = qty;
        }

        public bool IsEmpty => data == null || quantity <= 0;
    }
}
