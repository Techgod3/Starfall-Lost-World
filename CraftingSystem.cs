using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Starfall.Crafting
{
    [System.Serializable]
    public class CraftingIngredient
    {
        public string itemId;
        public int quantity;
    }

    [CreateAssetMenu(fileName = "NewRecipe", menuName = "Starfall/Crafting Recipe")]
    public class CraftingRecipe : ScriptableObject
    {
        public string recipeId;
        public string recipeName;
        [TextArea] public string description;
        public Sprite icon;

        [Header("Output")]
        public string outputItemId;
        public int outputQuantity = 1;

        [Header("Inputs")]
        public CraftingIngredient[] ingredients;

        [Header("Requirements")]
        public float craftTimeSeconds = 3f;
        public bool requiresFabricator = false;
        public bool requiresResearchLab = false;
        public Player.ClassType[] allowedClasses;  // empty = all classes

        [Header("Unlock")]
        public bool unlockedByDefault = true;
        public string unlockResearchId;
    }

    public class CraftingSystem : NetworkBehaviour
    {
        [Header("Recipes")]
        public CraftingRecipe[] availableRecipes;

        private HashSet<string> _unlockedRecipes = new();
        private bool _isCrafting = false;
        private Coroutine _craftCoroutine;

        Items.SurvivalInventory _inventory;
        Player.ScientistClass _class;

        void Awake()
        {
            _inventory = GetComponent<Items.SurvivalInventory>();
            _class = GetComponent<Player.ClassSelector>()?.SelectedClass;

            foreach (var r in availableRecipes)
                if (r.unlockedByDefault) _unlockedRecipes.Add(r.recipeId);
        }

        // ─── Unlock ───────────────────────────────────────────────
        public void UnlockRecipe(string recipeId) => _unlockedRecipes.Add(recipeId);

        // ─── Validate ─────────────────────────────────────────────
        public bool CanCraft(CraftingRecipe recipe)
        {
            if (!_unlockedRecipes.Contains(recipe.recipeId)) return false;
            if (_inventory == null) return false;

            foreach (var ing in recipe.ingredients)
                if (!_inventory.HasItem(ing.itemId, ing.quantity)) return false;

            return true;
        }

        public List<CraftingRecipe> GetAvailableRecipes()
        {
            var result = new List<CraftingRecipe>();
            foreach (var r in availableRecipes)
                if (_unlockedRecipes.Contains(r.recipeId)) result.Add(r);
            return result;
        }

        // ─── Craft ────────────────────────────────────────────────
        [ServerRpc]
        public void CraftItemServerRpc(string recipeId)
        {
            if (_isCrafting) return;
            var recipe = System.Array.Find(availableRecipes, r => r.recipeId == recipeId);
            if (recipe == null || !CanCraft(recipe)) return;

            // Consume ingredients immediately
            foreach (var ing in recipe.ingredients)
                _inventory.RemoveItemServerRpc(ing.itemId, ing.quantity);

            float craftTime = recipe.craftTimeSeconds;
            if (_class != null) craftTime /= _class.craftingSpeedBonus;

            _craftCoroutine = StartCoroutine(CraftRoutine(recipe, craftTime));
        }

        IEnumerator CraftRoutine(CraftingRecipe recipe, float duration)
        {
            _isCrafting = true;
            NotifyCraftStartClientRpc(recipe.recipeId, duration);

            yield return new WaitForSeconds(duration);

            _inventory.AddItemServerRpc(recipe.outputItemId, recipe.outputQuantity);
            _isCrafting = false;
            NotifyCraftCompleteClientRpc(recipe.recipeId);
        }

        public void CancelCraft()
        {
            if (_craftCoroutine != null)
            {
                StopCoroutine(_craftCoroutine);
                _isCrafting = false;
            }
        }

        [ClientRpc]
        void NotifyCraftStartClientRpc(string recipeId, float duration)
        {
            if (IsOwner)
                UI.UIManager.Instance?.ShowCraftingProgress(recipeId, duration);
        }

        [ClientRpc]
        void NotifyCraftCompleteClientRpc(string recipeId)
        {
            if (IsOwner)
                UI.UIManager.Instance?.ShowNotification($"Crafted: {recipeId}");
        }

        public bool IsCrafting => _isCrafting;
    }
}
