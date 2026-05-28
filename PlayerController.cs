using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class NetworkGameManager : NetworkBehaviour
{
    public static NetworkGameManager Instance { get; private set; }

    [Header("Player Setup")]
    public GameObject playerPrefab;
    public Transform[] spawnPoints;

    [Header("Session")]
    public int maxPlayers = 4;

    // Network-synced player count
    public NetworkVariable<int> ConnectedPlayers = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // Track which class each player chose
    Dictionary<ulong, ScientistClass.ClassType> _playerClasses = new();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Host ───────────────────────────────────────────────────────────────
    public void StartHost()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        NetworkManager.Singleton.StartHost();
    }

    public void StartClient(string joinCode)
    {
        // Unity Relay join code would be set here
        NetworkManager.Singleton.StartClient();
    }

    public void StartSinglePlayer()
    {
        NetworkManager.Singleton.StartHost(); // host = single player
        SpawnPlayer(NetworkManager.Singleton.LocalClientId);
    }

    // ── Connection events ──────────────────────────────────────────────────
    void OnClientConnected(ulong clientId)
    {
        if (!IsServer) return;
        ConnectedPlayers.Value++;
        SpawnPlayer(clientId);

        // Notify ARIA AI of player count change
        ARIACompanion.Instance?.OnCrewSizeChanged(ConnectedPlayers.Value);

        Debug.Log($"[STRANDED] Player {clientId} connected. Crew: {ConnectedPlayers.Value}/{maxPlayers}");
    }

    void OnClientDisconnected(ulong clientId)
    {
        if (!IsServer) return;
        ConnectedPlayers.Value--;

        // Hand control to ARIA AI temporarily
        ARIACompanion.Instance?.TakeControlOf(clientId);
        _playerClasses.Remove(clientId);

        Debug.Log($"[STRANDED] Player {clientId} disconnected. ARIA taking control.");
    }

    void SpawnPlayer(ulong clientId)
    {
        int spawnIdx = (int)(clientId % (ulong)spawnPoints.Length);
        Transform sp = spawnPoints[spawnIdx];

        var playerObj = Instantiate(playerPrefab, sp.position, sp.rotation);
        var netObj = playerObj.GetComponent<NetworkObject>();
        netObj.SpawnAsPlayerObject(clientId);
    }

    // ── Class selection ────────────────────────────────────────────────────
    [ServerRpc(RequireOwnership = false)]
    public void SetPlayerClassServerRpc(ScientistClass.ClassType classType, ServerRpcParams rpcParams = default)
    {
        ulong senderId = rpcParams.Receive.SenderClientId;
        _playerClasses[senderId] = classType;
        Debug.Log($"[STRANDED] Player {senderId} chose class: {classType}");
    }

    public bool IsClassTaken(ScientistClass.ClassType classType)
    {
        foreach (var kvp in _playerClasses)
            if (kvp.Value == classType) return true;
        return false;
    }

    // ── Vote system (story endings) ────────────────────────────────────────
    Dictionary<ulong, string> _endingVotes = new();

    [ServerRpc(RequireOwnership = false)]
    public void VoteEndingServerRpc(string endingId, ServerRpcParams rpcParams = default)
    {
        _endingVotes[rpcParams.Receive.SenderClientId] = endingId;
        CheckVoteResult();
    }

    void CheckVoteResult()
    {
        if (_endingVotes.Count < ConnectedPlayers.Value) return; // not all voted yet

        Dictionary<string, int> tally = new();
        foreach (var v in _endingVotes.Values)
        {
            tally.TryGetValue(v, out int c);
            tally[v] = c + 1;
        }

        string winner = "";
        int max = 0;
        foreach (var kv in tally)
            if (kv.Value > max) { max = kv.Value; winner = kv.Key; }

        StoryEventManager.Instance?.TriggerEvent($"ending_chosen_{winner}");
        AnnounceVoteResultClientRpc(winner);
    }

    [ClientRpc]
    void AnnounceVoteResultClientRpc(string endingId)
        => UIManager.Instance?.ShowVoteResult(endingId);

    // ── Scene load ─────────────────────────────────────────────────────────
    public void LoadGameScene()
    {
        if (!IsServer) return;
        NetworkManager.Singleton.SceneManager.LoadScene("Biome_Plains", LoadSceneMode.Single);
    }
}
