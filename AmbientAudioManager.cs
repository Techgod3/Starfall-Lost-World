using UnityEngine;

[CreateAssetMenu(fileName = "New Loot Table", menuName = "STRANDED/Loot Table")]
public class LootTable : ScriptableObject
{
    [System.Serializable]
    public class LootEntry
    {
        public ItemData item;
        [Range(0f, 1f)] public float dropChance = 0.5f;
        public int minQuantity = 1;
        public int maxQuantity = 3;
    }

    public LootEntry[] entries;

    public void SpawnLoot(Vector3 position)
    {
        foreach (var entry in entries)
        {
            if (Random.value <= entry.dropChance)
            {
                int qty = Random.Range(entry.minQuantity, entry.maxQuantity + 1);
                for (int i = 0; i < qty; i++)
                {
                    if (entry.item.worldPrefab != null)
                    {
                        Vector3 offset = Random.insideUnitSphere * 1.5f;
                        offset.y = 0.5f;
                        Instantiate(entry.item.worldPrefab, position + offset, Random.rotation);
                    }
                }
            }
        }
    }
}
