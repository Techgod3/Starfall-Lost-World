using UnityEngine;
using UnityEngine.Events;
using Unity.Netcode;

namespace Starfall.Story
{
    public class ShipManager : NetworkBehaviour
    {
        [Header("Rebuild Stages (assign 5 child GameObjects)")]
        public GameObject[] stageVisuals;  // 0=Wreck, 1=Hull, 2=Power, 3=Systems, 4=Launchpad

        [Header("Required Items Per Stage")]
        public string[][] stageRequirements = new string[][]
        {
            // Stage 0→1: Basic hull repairs
            new[] { "scrap_metal:10", "repair_kit:3" },
            // Stage 1→2: Power core
            new[] { "reactor_core:1", "alien_crystal:5", "wiring:8" },
            // Stage 2→3: Navigation systems
            new[] { "navigation_chip:1", "quantum_fuel:3", "alien_alloy:4" },
            // Stage 3→4: Final launch prep
            new[] { "quantum_fuel:10", "alien_energy_crystal:5", "navigation_systems:1" },
        };

        [Header("Story Events")]
        public StoryEventManager storyEvents;

        public NetworkVariable<int> CurrentStage = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> RepairProgress = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        void Start() => RefreshVisuals();

        public override void OnNetworkSpawn()
        {
            CurrentStage.OnValueChanged += (_, newVal) =>
            {
                RefreshVisualsClientRpc(newVal);
                if (IsServer) storyEvents?.TriggerEvent($"ship_stage_{newVal}");
            };
        }

        // ─── Repair ───────────────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void ContributeRepairServerRpc(float amount, ServerRpcParams rpc = default)
        {
            if (CurrentStage.Value >= 4) return;

            // Apply engineer bonus
            var sender = NetworkManager.Singleton.ConnectedClients[rpc.Receive.SenderClientId];
            var cls = sender?.PlayerObject?.GetComponent<Player.ClassSelector>()?.SelectedClass;
            if (cls != null) amount *= cls.craftingSpeedBonus;

            RepairProgress.Value += amount;

            if (RepairProgress.Value >= 100f)
            {
                RepairProgress.Value = 0f;
                CurrentStage.Value++;
                RepairCompleteClientRpc(CurrentStage.Value);
            }
        }

        [ClientRpc]
        void RefreshVisualsClientRpc(int stage) => RefreshVisuals(stage);

        void RefreshVisuals(int stage = -1)
        {
            if (stage < 0) stage = CurrentStage.Value;
            for (int i = 0; i < stageVisuals.Length; i++)
                if (stageVisuals[i] != null)
                    stageVisuals[i].SetActive(i == stage);
        }

        [ClientRpc]
        void RepairCompleteClientRpc(int newStage)
        {
            string msg = newStage switch
            {
                1 => "Hull repaired. The ship is structurally sound.",
                2 => "Power core online. Systems initializing...",
                3 => "Navigation restored. Launch window calculated.",
                4 => "Ship is ready for launch. Make your final choice.",
                _ => "Repair stage complete."
            };
            UI.UIManager.Instance?.ShowARIAMessage(msg);
        }

        // ─── Launch / Ending ──────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void InitiateLaunchVoteServerRpc(int endingChoice)
        {
            // 0=Escape, 1=Colonize, 2=Ally with aliens
            if (CurrentStage.Value < 4) return;
            storyEvents?.TriggerEvent($"ending_{endingChoice}");
        }

        public bool IsReadyToLaunch => CurrentStage.Value >= 4;
        public float GetProgressPercent() => RepairProgress.Value / 100f;
    }
}
