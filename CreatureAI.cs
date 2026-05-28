using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class ShipManager : NetworkBehaviour
{
    public static ShipManager Instance { get; private set; }

    // ── Stage definitions ──────────────────────────────────────────────────
    [System.Serializable]
    public class ShipStage
    {
        public string stageName;
        [TextArea] public string description;
        public List<CraftingRequirement> requirements;
        public GameObject stageVisualPrefab; // ship model that swaps in
        public string storyEventId;          // triggers narrative event on complete
    }

    [System.Serializable]
    public class CraftingRequirement
    {
        public ItemData item;
        public int quantity;
    }

    // ── Inspector ──────────────────────────────────────────────────────────
    [Header("Stages")]
    public List<ShipStage> stages; // Set up 5 stages in Inspector

    [Header("Scene References")]
    public Transform respawnPoint;
    public Transform shipRoot;
    public ParticleSystem launchVFX;
    public AudioSource shipAudio;
    public AudioClip launchClip;

    // ── Network state ──────────────────────────────────────────────────────
    // Current stage index (0 = crashed, 5 = launch-ready)
    public NetworkVariable<int> CurrentStage = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // Per-stage repair progress 0–100
    public NetworkVariable<float> RepairProgress = new(0f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // ── Runtime ────────────────────────────────────────────────────────────
    bool _isRepairing;
    PlayerController _repairingPlayer;
    float _repairRate = 5f; // base % per second

    public Transform RespawnPoint => respawnPoint;

    // ── Init ───────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        CurrentStage.OnValueChanged += OnStageChanged;
        UpdateShipVisual(CurrentStage.Value);
    }

    // ── Repair Interaction ─────────────────────────────────────────────────
    // Called when a player interacts with the ship
    [ServerRpc(RequireOwnership = false)]
    public void StartRepairServerRpc(ulong playerId)
    {
        if (CurrentStage.Value >= stages.Count) return; // already done

        var player = GetPlayerById(playerId);
        if (player == null) return;

        // Check ingredients
        var stage = stages[CurrentStage.Value];
        var inv = player.GetComponent<SurvivalInventory>();
        if (inv == null) return;

        foreach (var req in stage.requirements)
        {
            if (!inv.HasItem(req.item.itemId, req.quantity))
            {
                NotifyMissingMaterialsClientRpc(playerId);
                return;
            }
        }

        // Consume materials
        foreach (var req in stage.requirements)
            inv.RemoveItemServerRpc(req.item.itemId, req.quantity);

        _repairingPlayer = player;
        _isRepairing = true;

        // Pilot class repairs faster
        _repairRate = 5f;
        if (player.scientistClass != null &&
            player.scientistClass.classType == ScientistClass.ClassType.Pilot)
            _repairRate *= player.scientistClass.GetRepairBonus();

        StartRepairClientRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    public void StopRepairServerRpc()
    {
        _isRepairing = false;
        _repairingPlayer = null;
        StopRepairClientRpc();
    }

    void Update()
    {
        if (!IsServer || !_isRepairing) return;

        RepairProgress.Value = Mathf.Min(100f, RepairProgress.Value + _repairRate * Time.deltaTime);

        if (RepairProgress.Value >= 100f)
        {
            RepairProgress.Value = 0f;
            AdvanceStage();
        }
    }

    // ── Stage Progression ──────────────────────────────────────────────────
    void AdvanceStage()
    {
        if (!IsServer) return;

        int next = CurrentStage.Value + 1;
        CurrentStage.Value = next;

        string eventId = stages[CurrentStage.Value - 1].storyEventId;
        if (!string.IsNullOrEmpty(eventId))
            StoryEventManager.Instance?.TriggerEvent(eventId);

        _isRepairing = false;

        if (next >= stages.Count)
            InitiateLaunchSequence();

        StageCompleteClientRpc(next);
    }

    void OnStageChanged(int prev, int next)
    {
        UpdateShipVisual(next);
        UIManager.Instance?.UpdateShipProgress(next, stages.Count);
    }

    void UpdateShipVisual(int stageIndex)
    {
        if (shipRoot == null) return;
        // Swap child models to reflect repair state
        for (int i = 0; i < shipRoot.childCount; i++)
            shipRoot.GetChild(i).gameObject.SetActive(i == stageIndex);
    }

    // ── Launch ─────────────────────────────────────────────────────────────
    void InitiateLaunchSequence()
    {
        LaunchSequenceClientRpc();
        Invoke(nameof(PerformLaunch), 8f);
    }

    void PerformLaunch()
    {
        launchVFX?.Play();
        if (shipAudio && launchClip) shipAudio.PlayOneShot(launchClip);
        StoryEventManager.Instance?.TriggerEvent("ship_launched");
    }

    // ── Client RPCs ────────────────────────────────────────────────────────
    [ClientRpc]
    void StartRepairClientRpc()
        => UIManager.Instance?.ShowRepairProgress(true);

    [ClientRpc]
    void StopRepairClientRpc()
        => UIManager.Instance?.ShowRepairProgress(false);

    [ClientRpc]
    void StageCompleteClientRpc(int stage)
    {
        UIManager.Instance?.ShowStageCompleteNotification(stage, stages.Count);
        Debug.Log($"[STRANDED] Ship stage {stage}/{stages.Count} complete!");
    }

    [ClientRpc]
    void NotifyMissingMaterialsClientRpc(ulong playerId)
    {
        if (NetworkManager.Singleton.LocalClientId == playerId)
            UIManager.Instance?.ShowMissingMaterialsPrompt();
    }

    [ClientRpc]
    void LaunchSequenceClientRpc()
        => UIManager.Instance?.PlayLaunchCinematic();

    // ── Helper ─────────────────────────────────────────────────────────────
    PlayerController GetPlayerById(ulong id)
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.ClientId == id)
                return client.PlayerObject?.GetComponent<PlayerController>();
        }
        return null;
    }

    public float GetOverallProgress()
    {
        if (stages.Count == 0) return 0f;
        return (CurrentStage.Value + RepairProgress.Value / 100f) / stages.Count;
    }
}
