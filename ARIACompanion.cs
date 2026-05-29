using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Starfall.AI
{
    public class ARIACompanion : NetworkBehaviour
    {
        public static ARIACompanion Instance { get; private set; }

        [Header("ARIA Settings")]
        public float hintCooldown = 60f;
        public AudioSource voiceSource;
        public AudioClip[] hintClips;

        // Context keys ARIA tracks
        private Dictionary<string, float> _contextTimers = new();

        // Track which disconnected players ARIA is proxying
        private HashSet<ulong> _proxiedPlayers = new();

        float _lastHintTime = -999f;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─── Contextual Hints (called from game systems) ──────────
        public void Hint_LowOxygen(ulong playerId)         => SendHint(playerId, "WARNING: Oxygen levels critical. Find an oxygen generator or return to the ship.");
        public void Hint_FirstNight()                       => BroadcastHint("Night cycle detected. Temperature is dropping. Creatures become more aggressive in darkness.");
        public void Hint_NearbyRuins(ulong playerId)       => SendHint(playerId, "Anomalous structure detected 40 meters ahead. Ancient architecture — predates all known records.");
        public void Hint_HostileApproaching(ulong playerId)=> SendHint(playerId, "Motion detected behind you. Recommend immediate evasive action.");
        public void Hint_ShipStageComplete(int stage)      => BroadcastHint($"Ship repair milestone {stage}/4 achieved. Excellent work, crew.");
        public void Hint_LowHealth(ulong playerId)         => SendHint(playerId, "Critical hull breach — I mean, your body. You need medical attention now.");
        public void Hint_CreatureTameable(ulong playerId)  => SendHint(playerId, "This creature displays sub-aggressive behaviour. It may be receptive to trust-building.");

        void SendHint(ulong playerId, string message)
        {
            if (!IsServer) return;
            SendHintClientRpc(message, new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { playerId }
                }
            });
        }

        void BroadcastHint(string message)
        {
            if (!IsServer) return;
            BroadcastHintClientRpc(message);
        }

        [ClientRpc]
        void SendHintClientRpc(string message, ClientRpcParams rpcParams = default)
        {
            if (Time.time - _lastHintTime < hintCooldown) return;
            _lastHintTime = Time.time;
            UI.UIManager.Instance?.ShowARIAMessage($"ARIA: {message}");
            PlayVoice();
        }

        [ClientRpc]
        void BroadcastHintClientRpc(string message)
        {
            UI.UIManager.Instance?.ShowARIAMessage($"ARIA: {message}");
            PlayVoice();
        }

        void PlayVoice()
        {
            if (voiceSource == null || hintClips == null || hintClips.Length == 0) return;
            voiceSource.clip = hintClips[Random.Range(0, hintClips.Length)];
            voiceSource.Play();
        }

        // ─── Disconnected Player Proxy ────────────────────────────
        // When a player disconnects, ARIA "becomes" them in the story.
        public void AnnounceDisconnection(ulong clientId)
        {
            if (!IsServer) return;
            _proxiedPlayers.Add(clientId);
            BroadcastHint($"Crew member signal lost. I will attempt to maintain their life support until reconnection.");
        }

        // ─── Story-aware responses ────────────────────────────────
        public void ReactToStoryEvent(string eventId)
        {
            string msg = eventId switch
            {
                "act1_crash"        => "Systems rebooting. I have sustained significant damage. I will do what I can.",
                "act2_ruins"        => "These ruins do not match any known alien civilisation. This is unprecedented.",
                "act3_hack_revealed"=> "The navigation override... was deliberate. Someone did not want us to reach our destination.",
                "act3_signal"       => "The signal is originating from the planet core. It has been broadcasting for 40,000 years.",
                "act4_boss"         => "Massive organism detected at the core. My sensors cannot fully process its scale.",
                _                   => null
            };

            if (msg != null) BroadcastHint(msg);
        }
    }
}
