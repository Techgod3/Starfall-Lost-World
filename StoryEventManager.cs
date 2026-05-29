using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Starfall.Story
{
    [System.Serializable]
    public class StoryEvent
    {
        public string eventId;
        [TextArea] public string narrativeText;
        public string ariaDialogue;
        public AudioClip stingSound;
        public UnityEvent onTrigger;
        [HideInInspector] public bool hasTriggered = false;
    }

    public class StoryEventManager : MonoBehaviour
    {
        [Header("Act 1 — Wake Up")]
        public StoryEvent[] act1Events;

        [Header("Act 2 — Exploration")]
        public StoryEvent[] act2Events;

        [Header("Act 3 — Discovery")]
        public StoryEvent[] act3Events;

        [Header("Act 4 — Endgame")]
        public StoryEvent[] act4Events;

        private Dictionary<string, StoryEvent> _allEvents = new();

        void Awake()
        {
            RegisterEvents(act1Events);
            RegisterEvents(act2Events);
            RegisterEvents(act3Events);
            RegisterEvents(act4Events);
        }

        void RegisterEvents(StoryEvent[] events)
        {
            if (events == null) return;
            foreach (var e in events)
                if (!string.IsNullOrEmpty(e.eventId))
                    _allEvents[e.eventId] = e;
        }

        public void TriggerEvent(string eventId)
        {
            if (!_allEvents.TryGetValue(eventId, out var e)) return;
            if (e.hasTriggered) return;

            e.hasTriggered = true;
            e.onTrigger?.Invoke();

            if (!string.IsNullOrEmpty(e.narrativeText))
                UI.UIManager.Instance?.ShowNarrativeText(e.narrativeText);

            if (!string.IsNullOrEmpty(e.ariaDialogue))
                UI.UIManager.Instance?.ShowARIAMessage(e.ariaDialogue);

            if (e.stingSound != null)
                AudioSource.PlayClipAtPoint(e.stingSound, Camera.main.transform.position);

            Debug.Log($"[Story] Event triggered: {eventId}");
        }

        public bool HasTriggered(string eventId) =>
            _allEvents.TryGetValue(eventId, out var e) && e.hasTriggered;

        // ─── Preset story beats ───────────────────────────────────
        // Call these from other systems as the game progresses.

        public void TriggerCrashLanding()      => TriggerEvent("act1_crash");
        public void TriggerFirstNight()         => TriggerEvent("act1_first_night");
        public void TriggerRuinsDiscovered()    => TriggerEvent("act2_ruins");
        public void TriggerAIHackRevealed()     => TriggerEvent("act3_hack_revealed");
        public void TriggerHiddenSignalFound()  => TriggerEvent("act3_signal");
        public void TriggerFinalBossEncounter() => TriggerEvent("act4_boss");
    }
}
