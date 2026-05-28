using UnityEngine;

[CreateAssetMenu(fileName = "New Companion Ability", menuName = "STRANDED/Companion Ability")]
public class CompanionAbility : ScriptableObject
{
    public enum AbilityType { DetectResources, AerialScout, BaseDefense, Stealth, Attack }

    public string abilityName;
    [TextArea] public string description;
    public AbilityType abilityType;
    public float cooldown = 30f;
    public float radius = 20f; // for detection/scout abilities

    public void Activate(CreatureAI creature, PlayerController owner)
    {
        Debug.Log($"[STRANDED] {creature.creatureName} uses {abilityName}!");
        switch (abilityType)
        {
            case AbilityType.DetectResources:
                HighlightNearbyResources(creature.transform.position);
                break;
            case AbilityType.BaseDefense:
                // Creature patrols base perimeter
                break;
        }
    }

    void HighlightNearbyResources(Vector3 center)
    {
        Collider[] hits = Physics.OverlapSphere(center, radius, LayerMask.GetMask("Resource"));
        foreach (var col in hits)
        {
            var highlight = col.GetComponent<ResourceHighlight>();
            highlight?.Activate(5f);
        }
    }
}
