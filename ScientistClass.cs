using UnityEngine;

namespace Starfall.Player
{
    public enum ClassType { Pilot, Biologist, Engineer, Combat }

    [CreateAssetMenu(fileName = "NewScientistClass", menuName = "Starfall/Scientist Class")]
    public class ScientistClass : ScriptableObject
    {
        [Header("Identity")]
        public ClassType classType;
        public string className;
        [TextArea] public string classDescription;
        public Sprite classIcon;

        [Header("Stat Modifiers (multipliers)")]
        [Tooltip("Multiplies walk and sprint speed")]
        public float moveSpeedBonus = 1f;
        [Tooltip("Multiplies all damage dealt")]
        public float combatDamageBonus = 1f;
        [Tooltip("Multiplies crafting speed")]
        public float craftingSpeedBonus = 1f;
        [Tooltip("Multiplies research speed")]
        public float researchSpeedBonus = 1f;
        [Tooltip("Multiplies creature taming trust gain")]
        public float tamingTrustBonus = 1f;
        [Tooltip("Multiplies resource gather yield")]
        public float resourceYieldBonus = 1f;
        [Tooltip("Reduces oxygen drain rate")]
        public float oxygenEfficiency = 1f;
        [Tooltip("Multiplies vehicle speed")]
        public float vehicleSpeedBonus = 1f;

        [Header("Starting Equipment")]
        public string[] startingItemIds;

        [Header("Passive Abilities")]
        [TextArea] public string passiveAbilityDescription;

        /// <summary>Apply this class's bonuses to a PlayerController instance.</summary>
        public void Apply(PlayerController pc)
        {
            pc.walkSpeed *= moveSpeedBonus;
            pc.sprintSpeed *= moveSpeedBonus;
            pc.oxygenDrainRate /= oxygenEfficiency;
        }

        // ─── Static factory helpers ───────────────────────────────
        public static ScientistClass CreatePilot()
        {
            var c = CreateInstance<ScientistClass>();
            c.classType = ClassType.Pilot;
            c.className = "Pilot";
            c.classDescription = "Expert navigator. Flies vehicles faster and handles zero-g environments with ease.";
            c.moveSpeedBonus = 1.15f;
            c.vehicleSpeedBonus = 1.3f;
            c.oxygenEfficiency = 1.2f;
            c.startingItemIds = new[] { "jetpack_basic", "scanner_drone" };
            c.passiveAbilityDescription = "Emergency Boost: double jetpack fuel for 5 seconds (60s cooldown).";
            return c;
        }

        public static ScientistClass CreateBiologist()
        {
            var c = CreateInstance<ScientistClass>();
            c.classType = ClassType.Biologist;
            c.className = "Biologist";
            c.classDescription = "Expert in alien life. Tames creatures faster and can harvest bio-materials efficiently.";
            c.tamingTrustBonus = 2f;
            c.resourceYieldBonus = 1.25f;
            c.startingItemIds = new[] { "food_ration", "medkit_basic", "taming_feed" };
            c.passiveAbilityDescription = "Nature's Bond: nearby friendly creatures receive a 15% buff.";
            return c;
        }

        public static ScientistClass CreateEngineer()
        {
            var c = CreateInstance<ScientistClass>();
            c.classType = ClassType.Engineer;
            c.className = "Engineer";
            c.classDescription = "Master builder and crafter. Constructs faster and uses fewer materials.";
            c.craftingSpeedBonus = 1.5f;
            c.researchSpeedBonus = 1.3f;
            c.startingItemIds = new[] { "mining_drill", "portable_fabricator", "repair_kit" };
            c.passiveAbilityDescription = "Salvage Expert: 20% chance to recover materials when destroying structures.";
            return c;
        }

        public static ScientistClass CreateCombat()
        {
            var c = CreateInstance<ScientistClass>();
            c.classType = ClassType.Combat;
            c.className = "Combat Specialist";
            c.classDescription = "Trained fighter. Deals more damage and survives hostile encounters.";
            c.combatDamageBonus = 1.4f;
            c.moveSpeedBonus = 1.05f;
            c.startingItemIds = new[] { "pulse_rifle", "shock_grenade", "armor_vest" };
            c.passiveAbilityDescription = "Last Stand: below 20% HP, deal 50% bonus damage.";
            return c;
        }
    }
}
