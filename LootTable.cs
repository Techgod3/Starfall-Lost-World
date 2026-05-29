using UnityEngine;
using Unity.Netcode;

namespace Starfall.AI
{
    // ─── Loot Table ───────────────────────────────────────────────
    [System.Serializable]
    public class LootEntry
    {
        public string itemId;
        [Range(0f, 1f)] public float dropChance;
        public int minQuantity = 1;
        public int maxQuantity = 3;
    }

    [CreateAssetMenu(fileName = "NewLootTable", menuName = "Starfall/Loot Table")]
    public class LootTable : ScriptableObject
    {
        public LootEntry[] entries;
        public GameObject lootPickupPrefab;

        public void SpawnLoot(Vector3 position)
        {
            foreach (var entry in entries)
            {
                if (Random.value <= entry.dropChance)
                {
                    int qty = Random.Range(entry.minQuantity, entry.maxQuantity + 1);
                    if (lootPickupPrefab != null)
                    {
                        Vector3 scatter = position + Random.insideUnitSphere * 1.5f;
                        scatter.y = position.y + 0.5f;
                        var go = Object.Instantiate(lootPickupPrefab, scatter, Quaternion.identity);
                        var pickup = go.GetComponent<LootPickup>();
                        if (pickup != null)
                        {
                            pickup.itemId = entry.itemId;
                            pickup.quantity = qty;
                        }
                        go.GetComponent<NetworkObject>()?.Spawn();
                    }
                }
            }
        }
    }

    // ─── Loot Pickup ──────────────────────────────────────────────
    public class LootPickup : NetworkBehaviour
    {
        public string itemId;
        public int quantity = 1;

        void OnTriggerEnter(Collider other)
        {
            if (!IsServer) return;
            if (!other.CompareTag("Player")) return;

            var inv = other.GetComponent<Items.SurvivalInventory>();
            if (inv == null) return;

            inv.AddItemServerRpc(itemId, quantity);
            GetComponent<NetworkObject>().Despawn();
        }
    }

    // ─── Companion Ability ────────────────────────────────────────
    public enum AbilityType
    {
        GliderFin,        // Can glide (reduces fall damage for rider)
        ResourceHighlight,// Skitterling: highlights nearby resource nodes
        AcidSpit,         // Combat: ranged acid projectile
        Shield,           // Generates a brief damage shield around owner
        Heal,             // Heals owner periodically
        Scout             // Marks enemies on minimap
    }

    [CreateAssetMenu(fileName = "NewCompanionAbility", menuName = "Starfall/Companion Ability")]
    public class CompanionAbility : ScriptableObject
    {
        public string abilityName;
        [TextArea] public string abilityDescription;
        public AbilityType abilityType;
        public float cooldown = 30f;
        public float duration = 5f;
        public float effectValue = 0f;
        public GameObject effectPrefab;

        public void Activate(GameObject owner, GameObject companion)
        {
            switch (abilityType)
            {
                case AbilityType.ResourceHighlight:
                    ResourceHighlight.HighlightNearby(companion.transform.position, 25f);
                    break;
                case AbilityType.GliderFin:
                    var pc = owner.GetComponent<Player.PlayerController>();
                    if (pc != null) pc.hasJetpack = true;  // temp glide
                    break;
                case AbilityType.Heal:
                    var healPc = owner.GetComponent<Player.PlayerController>();
                    healPc?.Heal(effectValue);
                    break;
            }

            if (effectPrefab != null)
                Object.Instantiate(effectPrefab, companion.transform.position, Quaternion.identity);
        }
    }

    // ─── Resource Highlight ───────────────────────────────────────
    public class ResourceHighlight : MonoBehaviour
    {
        public static void HighlightNearby(Vector3 origin, float radius)
        {
            var cols = Physics.OverlapSphere(origin, radius, LayerMask.GetMask("Resource"));
            foreach (var col in cols)
            {
                var renderer = col.GetComponent<Renderer>();
                if (renderer != null)
                    renderer.material.EnableKeyword("_EMISSION");

                // Auto-disable highlight after 10 seconds
                var rh = col.gameObject.GetComponent<ResourceHighlight>();
                if (rh == null) rh = col.gameObject.AddComponent<ResourceHighlight>();
                rh.StartCoroutine(rh.DisableAfter(renderer, 10f));
            }
        }

        System.Collections.IEnumerator DisableAfter(Renderer r, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (r != null) r.material.DisableKeyword("_EMISSION");
        }
    }
}
