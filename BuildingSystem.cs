using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Starfall.Building
{
    public enum BuildingTier { Scrap, AlienCrystal, ReinforcedAlloy }

    [System.Serializable]
    public class BuildingPiece
    {
        public string pieceId;
        public string pieceName;
        public GameObject previewPrefab;
        public GameObject builtPrefab;
        public Items.CraftingIngredient[] cost;
        public BuildingTier minTier;
    }

    public class BuildingSystem : NetworkBehaviour
    {
        [Header("Building Pieces")]
        public BuildingPiece[] pieces;

        [Header("Settings")]
        public float placementRange = 6f;
        public LayerMask placementMask;
        public Material validPreviewMat;
        public Material invalidPreviewMat;

        private BuildingPiece _selectedPiece;
        private GameObject _previewObject;
        private bool _isBuildMode = false;
        private Items.SurvivalInventory _inventory;

        void Awake() => _inventory = GetComponent<Items.SurvivalInventory>();

        void Update()
        {
            if (!IsOwner) return;

            if (Input.GetKeyDown(KeyCode.B)) ToggleBuildMode();

            if (!_isBuildMode) return;

            UpdatePreview();

            if (Input.GetMouseButtonDown(0))  PlaceStructure();
            if (Input.GetMouseButtonDown(1))  CancelBuildMode();
            if (Input.GetKeyDown(KeyCode.R))  RotatePreview();
        }

        // ─── Mode Toggle ──────────────────────────────────────────
        void ToggleBuildMode()
        {
            _isBuildMode = !_isBuildMode;
            if (!_isBuildMode) ClearPreview();
            UI.UIManager.Instance?.ShowNotification(_isBuildMode ? "Build Mode ON" : "Build Mode OFF");
        }

        public void SelectPiece(int index)
        {
            if (index < 0 || index >= pieces.Length) return;
            _selectedPiece = pieces[index];
            ClearPreview();
            _previewObject = Instantiate(_selectedPiece.previewPrefab);
        }

        // ─── Preview ──────────────────────────────────────────────
        void UpdatePreview()
        {
            if (_previewObject == null || _selectedPiece == null) return;

            Ray ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2));
            if (Physics.Raycast(ray, out var hit, placementRange, placementMask))
            {
                _previewObject.transform.position = SnapToGrid(hit.point);
                _previewObject.transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
                bool canPlace = CanAfford(_selectedPiece);
                SetPreviewMaterial(canPlace ? validPreviewMat : invalidPreviewMat);
            }
        }

        void SetPreviewMaterial(Material mat)
        {
            foreach (var r in _previewObject.GetComponentsInChildren<Renderer>())
                r.material = mat;
        }

        Vector3 SnapToGrid(Vector3 pos)
        {
            float grid = 1f;
            return new Vector3(
                Mathf.Round(pos.x / grid) * grid,
                Mathf.Round(pos.y / grid) * grid,
                Mathf.Round(pos.z / grid) * grid);
        }

        void RotatePreview()
        {
            if (_previewObject) _previewObject.transform.Rotate(0f, 45f, 0f);
        }

        // ─── Place ────────────────────────────────────────────────
        void PlaceStructure()
        {
            if (_previewObject == null || _selectedPiece == null) return;
            if (!CanAfford(_selectedPiece)) { UI.UIManager.Instance?.ShowNotification("Not enough materials."); return; }

            PlaceStructureServerRpc(_selectedPiece.pieceId, _previewObject.transform.position, _previewObject.transform.rotation);
        }

        [ServerRpc]
        void PlaceStructureServerRpc(string pieceId, Vector3 pos, Quaternion rot)
        {
            var piece = System.Array.Find(pieces, p => p.pieceId == pieceId);
            if (piece == null) return;

            // Consume materials
            foreach (var cost in piece.cost)
                _inventory.RemoveItemServerRpc(cost.itemId, cost.quantity);

            var go = Instantiate(piece.builtPrefab, pos, rot);
            go.GetComponent<NetworkObject>()?.Spawn();
        }

        // ─── Afford Check ─────────────────────────────────────────
        bool CanAfford(BuildingPiece piece)
        {
            if (_inventory == null) return false;
            foreach (var cost in piece.cost)
                if (!_inventory.HasItem(cost.itemId, cost.quantity)) return false;
            return true;
        }

        // ─── Cancel ───────────────────────────────────────────────
        void CancelBuildMode()
        {
            _isBuildMode = false;
            ClearPreview();
        }

        void ClearPreview()
        {
            if (_previewObject) Destroy(_previewObject);
            _previewObject = null;
        }
    }

    // ─── Placed Structure (health, upgrades, repairs) ─────────────
    public class PlacedStructure : NetworkBehaviour
    {
        [Header("Structure")]
        public string structureId;
        public string structureName;
        public BuildingTier currentTier;
        public BuildingTier maxTier;

        public NetworkVariable<float> Health = new(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public float maxHealth = 100f;

        [Header("Upgrade Costs")]
        public Items.CraftingIngredient[] upgradeCost;
        public GameObject[] tierVisuals;  // swap mesh per tier

        public void TakeDamage(float amount)
        {
            if (!IsServer) return;
            Health.Value = Mathf.Max(0f, Health.Value - amount);
            if (Health.Value <= 0f) Destroy();
        }

        public void Repair(float amount)
        {
            if (!IsServer) return;
            Health.Value = Mathf.Min(maxHealth, Health.Value + amount);
        }

        void Destroy()
        {
            GetComponent<NetworkObject>().Despawn();
        }

        [ServerRpc(RequireOwnership = false)]
        public void UpgradeServerRpc()
        {
            if (currentTier >= maxTier) return;
            currentTier++;
            RefreshVisuals();
        }

        void RefreshVisuals()
        {
            for (int i = 0; i < tierVisuals.Length; i++)
                if (tierVisuals[i]) tierVisuals[i].SetActive(i == (int)currentTier);
        }
    }
}
