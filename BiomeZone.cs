using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ARIA — Ship AI companion. Assists solo players with advice,
/// and temporarily takes over disconnected multiplayer characters.
/// </summary>
public class ARIACompanion : MonoBehaviour
{
    public static ARIACompanion Instance { get; private set; }

    [Header("Voice / Dialogue")]
    public AudioSource voiceSource;
    public AudioClip[] hintClips;
    public float hintInterval = 90f; // seconds between unprompted hints

    [Header("AI Takeover")]
    public GameObject aiPlayerPrefab; // simple NavMesh follower for disconnected slots

    Dictionary<ulong, GameObject> _aiProxies = new();
    float _hintTimer;
    int _crewSize = 1;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        _hintTimer += Time.deltaTime;
        if (_hintTimer >= hintInterval)
        {
            _hintTimer = 0f;
            GiveContextualHint();
        }
    }

    // ── Hints ──────────────────────────────────────────────────────────────
    void GiveContextualHint()
    {
        int stage = ShipManager.Instance != null ? ShipManager.Instance.CurrentStage.Value : 0;
        string hint = stage switch
        {
            0 => "ARIA: Scan the debris field — your power core component may have survived the crash.",
            1 => "ARIA: I'm detecting crystal formations to the north. Those alloys could patch the hull.",
            2 => "ARIA: The Vael ruins have navigation data I need. Approach them without weapons.",
            3 => "ARIA: Fuel synthesis requires Abyssal core material. I'm... detecting something large down there.",
            4 => "ARIA: Pre-launch checks are nominal. Make your choice — and make it count.",
            _ => "ARIA: All systems ready. Whenever you are."
        };

        UIManager.Instance?.ShowARIAMessage(hint);
        if (voiceSource && hintClips.Length > 0)
            voiceSource.PlayOneShot(hintClips[Random.Range(0, hintClips.Length)]);
    }

    public void Speak(string message)
    {
        UIManager.Instance?.ShowARIAMessage(message);
    }

    // ── Crew size tracking ─────────────────────────────────────────────────
    public void OnCrewSizeChanged(int newSize)
    {
        _crewSize = newSize;
        if (newSize == 1)
            Speak("ARIA: I'll monitor your vitals closely. You're flying solo.");
        else
            Speak($"ARIA: Crew count: {newSize}. Welcome aboard.");
    }

    // ── Disconnected player AI takeover ───────────────────────────────────
    public void TakeControlOf(ulong clientId)
    {
        // Find the player's last known position and spawn a simple AI follower
        Speak($"ARIA: Crew member offline. I'll maintain their post.");

        // In a full implementation, track player transform before disconnect
        // and spawn aiPlayerPrefab at that position
        StartCoroutine(SpawnAIProxy(clientId, Vector3.zero));
    }

    IEnumerator SpawnAIProxy(ulong clientId, Vector3 position)
    {
        yield return new WaitForSeconds(1f);
        if (aiPlayerPrefab != null)
        {
            var proxy = Instantiate(aiPlayerPrefab, position, Quaternion.identity);
            _aiProxies[clientId] = proxy;
        }
    }

    public void RemoveAIProxy(ulong clientId)
    {
        if (_aiProxies.TryGetValue(clientId, out var proxy))
        {
            Destroy(proxy);
            _aiProxies.Remove(clientId);
        }
    }
}
