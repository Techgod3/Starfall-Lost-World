using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class StoryEventManager : MonoBehaviour
{
    public static StoryEventManager Instance { get; private set; }

    [System.Serializable]
    public class StoryEvent
    {
        public string eventId;
        public string displayName;
        [TextArea] public string narrativeText; // shown on screen
        public UnityEvent onTrigger;
        public bool hasTriggered;
    }

    [Header("All Story Events")]
    public List<StoryEvent> events;

    // Track current Act
    public enum Act { Act1_Crash, Act2_Planet, Act3_Apex, Act4_Escape }
    public Act CurrentAct { get; private set; } = Act.Act1_Crash;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void TriggerEvent(string id)
    {
        var ev = events.Find(e => e.eventId == id);
        if (ev == null || ev.hasTriggered) return;

        ev.hasTriggered = true;
        ev.onTrigger?.Invoke();

        if (!string.IsNullOrEmpty(ev.narrativeText))
            UIManager.Instance?.ShowNarrativeText(ev.narrativeText);

        // Act transitions
        switch (id)
        {
            case "base_secured":          CurrentAct = Act.Act2_Planet; break;
            case "vael_first_contact":    break;
            case "apex_awakened":         CurrentAct = Act.Act3_Apex; break;
            case "ship_stage_4_complete": CurrentAct = Act.Act4_Escape; break;
            case "ship_launched":         OnGameComplete(); break;
        }

        Debug.Log($"[STRANDED] Story event triggered: {id} | Current Act: {CurrentAct}");
    }

    public bool HasEventTriggered(string id)
    {
        var ev = events.Find(e => e.eventId == id);
        return ev != null && ev.hasTriggered;
    }

    void OnGameComplete()
    {
        UIManager.Instance?.ShowEndingScreen(DetermineEnding());
    }

    string DetermineEnding()
    {
        bool vaelAllied    = HasEventTriggered("vael_alliance");
        bool crewSacrifice = HasEventTriggered("crew_sacrifice");

        if (crewSacrifice) return "sacrifice";
        if (vaelAllied)    return "first_contact";
        return "escape";
    }
}
