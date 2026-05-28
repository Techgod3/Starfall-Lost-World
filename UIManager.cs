using System.Collections.Generic;
using UnityEngine;

public class CreatureCompanionManager : MonoBehaviour
{
    public static CreatureCompanionManager Instance { get; private set; }

    public List<CreatureAI> activeCompanions = new();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void RegisterCompanion(CreatureAI creature)
    {
        if (!activeCompanions.Contains(creature))
        {
            activeCompanions.Add(creature);
            Debug.Log($"[STRANDED] {creature.creatureName} joined the crew as a companion!");
        }
    }

    public void ReleaseCompanion(CreatureAI creature)
    {
        activeCompanions.Remove(creature);
        creature.creatureType = CreatureAI.CreatureType.Neutral;
    }

    public void CommandAll(string command)
    {
        foreach (var c in activeCompanions)
        {
            if (command == "follow")
            {
                var owner = FindObjectOfType<PlayerController>(); // nearest player
                if (owner) c.transform.SetParent(null);
            }
            else if (command == "stay")
            {
                c.GetComponent<UnityEngine.AI.NavMeshAgent>().isStopped = true;
            }
        }
    }
}
