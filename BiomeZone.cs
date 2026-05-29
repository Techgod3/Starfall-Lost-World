using UnityEngine;
using UnityEngine.Events;

namespace Starfall.World
{
    public enum BiomeType
    {
        GlowJungle,
        CrystalDesert,
        FrozenMoonlands,
        AcidSwamps,
        TheCore,
        Safe
    }

    public class BiomeZone : MonoBehaviour
    {
        [Header("Biome Identity")]
        public BiomeType biomeType;
        public string biomeName;

        [Header("Hazards")]
        public bool drainsOxygen = false;
        public float oxygenDrainRate = 5f;

        public bool appliesRadiation = false;
        public float radiationDamagePerSecond = 2f;

        public bool applyAcidDamage = false;
        public float acidDamagePerSecond = 3f;

        public bool applyFrostDamage = false;
        public float frostDamagePerSecond = 1.5f;

        [Header("Ambient Audio")]
        public AudioClip biomeMusic;
        public AudioClip biomeAmbience;

        [Header("Visual Effects")]
        public ParticleSystem enterParticles;
        public ParticleSystem ambientParticles;
        public Color fogColor = Color.cyan;
        public float fogDensity = 0.02f;

        [Header("Events")]
        public UnityEvent<BiomeType> OnPlayerEnter;
        public UnityEvent<BiomeType> OnPlayerExit;

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            var pc = other.GetComponent<Player.PlayerController>();
            if (pc == null) return;

            OnPlayerEnter?.Invoke(biomeType);
            enterParticles?.Play();

            // Notify audio manager
            AmbientAudioManager.Instance?.CrossfadeToBiome(this);

            // Apply fog
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fog = true;

            // Notify UI
            UI.UIManager.Instance?.ShowBiomeName(biomeName);
        }

        void OnTriggerStay(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var pc = other.GetComponent<Player.PlayerController>();
            if (pc == null || !pc.IsServer) return;

            if (drainsOxygen) pc.DrainOxygen(oxygenDrainRate);
            if (appliesRadiation) pc.TakeDamage(radiationDamagePerSecond * Time.deltaTime);
            if (applyAcidDamage) pc.TakeDamage(acidDamagePerSecond * Time.deltaTime);
            if (applyFrostDamage) pc.TakeDamage(frostDamagePerSecond * Time.deltaTime);
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            OnPlayerExit?.Invoke(biomeType);
        }

        // ─── Static descriptions ──────────────────────────────────
        public string GetHazardDescription()
        {
            return biomeType switch
            {
                BiomeType.GlowJungle      => "Dangerous spores. Flying predators. Neon visibility.",
                BiomeType.CrystalDesert   => "Sand worms. Extreme heat. Hidden ruins below.",
                BiomeType.FrozenMoonlands => "Blizzards. Frost damage. Rare crystalline materials.",
                BiomeType.AcidSwamps      => "Toxic water. Mutated creatures. Corrosive atmosphere.",
                BiomeType.TheCore         => "Alien hive. Radiation. Final boss territory.",
                BiomeType.Safe            => "Crash site. Relatively safe.",
                _                         => "Unknown biome."
            };
        }
    }
}
