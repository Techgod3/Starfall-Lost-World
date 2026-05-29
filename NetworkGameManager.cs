using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace Starfall.Multiplayer
{
    public class NetworkGameManager : NetworkBehaviour
    {
        public static NetworkGameManager Instance { get; private set; }

        [Header("Player Setup")]
        public GameObject playerPrefab;
        public Transform[] spawnPoints;

        [Header("Game State")]
        public NetworkVariable<int> ConnectedPlayerCount = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> GameStarted = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Class selections per client
        private Dictionary<ulong, Player.ClassType> _classSelections = new();

        // Ending vote
        private Dictionary<ulong, int> _endingVotes = new();

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─── Connection ───────────────────────────────────────────
        public void StartHost()
        {
            NetworkManager.Singleton.OnClientConnectedCallback   += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback  += OnClientDisconnected;
            NetworkManager.Singleton.StartHost();
        }

        public void StartClient(string relayJoinCode = "")
        {
            // If using Unity Relay, configure transport before calling StartClient
            NetworkManager.Singleton.StartClient();
        }

        public void StartSinglePlayer()
        {
            NetworkManager.Singleton.StartHost();
            // Immediately start game with 1 player
            StartGame();
        }

        void OnClientConnected(ulong clientId)
        {
            ConnectedPlayerCount.Value++;
            Debug.Log($"[NetGameManager] Player {clientId} connected. Total: {ConnectedPlayerCount.Value}");
        }

        void OnClientDisconnected(ulong clientId)
        {
            ConnectedPlayerCount.Value--;
            _classSelections.Remove(clientId);

            // ARIA proxy: announce disconnection
            AI.ARIACompanion.Instance?.AnnounceDisconnection(clientId);
        }

        // ─── Class Selection ──────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void SelectClassServerRpc(int classType, ServerRpcParams rpc = default)
        {
            _classSelections[rpc.Receive.SenderClientId] = (Player.ClassType)classType;
            Debug.Log($"[NetGameManager] Client {rpc.Receive.SenderClientId} chose {(Player.ClassType)classType}");
        }

        // ─── Game Start / Spawn ───────────────────────────────────
        public void StartGame()
        {
            if (!IsServer) return;
            GameStarted.Value = true;
            SpawnAllPlayers();
            GameStartedClientRpc();
        }

        void SpawnAllPlayers()
        {
            int i = 0;
            foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                Vector3 pos = spawnPoints != null && i < spawnPoints.Length
                    ? spawnPoints[i].position
                    : new Vector3(i * 2f, 0f, 0f);

                var go = Instantiate(playerPrefab, pos, Quaternion.identity);
                var no = go.GetComponent<NetworkObject>();
                no.SpawnAsPlayerObject(clientId);

                // Apply chosen class
                if (_classSelections.TryGetValue(clientId, out var classType))
                {
                    var selector = go.GetComponent<Player.ClassSelector>();
                    selector?.ApplyClassServerRpc((int)classType);
                }

                i++;
            }
        }

        [ClientRpc]
        void GameStartedClientRpc()
        {
            UI.UIManager.Instance?.ShowNarrativeText("Your eyes open. Smoke fills the cabin. The ship is down.");
        }

        // ─── Revive Teammate ──────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void RevivePlayerServerRpc(ulong targetClientId, ServerRpcParams rpc = default)
        {
            var target = NetworkManager.Singleton.ConnectedClients[targetClientId]?.PlayerObject;
            var reviver = NetworkManager.Singleton.ConnectedClients[rpc.Receive.SenderClientId]?.PlayerObject;

            if (target == null || reviver == null) return;

            float dist = Vector3.Distance(target.transform.position, reviver.transform.position);
            if (dist > 3f) return;  // must be close

            var pc = target.GetComponent<Player.PlayerController>();
            if (pc != null && pc.IsDead.Value)
                pc.RequestRespawnServerRpc();
        }

        // ─── Ending Vote ──────────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void CastEndingVoteServerRpc(int choice, ServerRpcParams rpc = default)
        {
            // 0=Escape, 1=Colonize, 2=Ally
            _endingVotes[rpc.Receive.SenderClientId] = choice;

            if (_endingVotes.Count >= ConnectedPlayerCount.Value)
                TallyEndingVote();
        }

        void TallyEndingVote()
        {
            var tally = new Dictionary<int, int>();
            foreach (var v in _endingVotes.Values)
            {
                tally.TryGetValue(v, out int count);
                tally[v] = count + 1;
            }

            int winner = 0;
            int max = 0;
            foreach (var kv in tally)
                if (kv.Value > max) { max = kv.Value; winner = kv.Key; }

            EndGameClientRpc(winner);
        }

        [ClientRpc]
        void EndGameClientRpc(int ending)
        {
            string msg = ending switch
            {
                0 => "ENDING: Escape — You fled the planet. Its secrets remain buried in the dark.",
                1 => "ENDING: Colonize — You claimed this world. Humanity's reach grows ever further.",
                2 => "ENDING: Ally — You forged peace with the alien civilization. A new era begins.",
                _ => "ENDING: Unknown."
            };
            UI.UIManager.Instance?.ShowEndingScreen(msg);
        }
    }
}
