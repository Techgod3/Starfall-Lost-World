using System.Collections;
using UnityEngine;
using Unity.Netcode;

namespace Starfall.World
{
    public enum WeatherType { Clear, ToxicStorm, Blizzard, AcidRain, SandStorm, CorePulse }

    public class WeatherSystem : NetworkBehaviour
    {
        public static WeatherSystem Instance { get; private set; }

        [Header("Weather Configs")]
        public ParticleSystem rainParticles;
        public ParticleSystem stormParticles;
        public ParticleSystem snowParticles;
        public ParticleSystem acidParticles;
        public ParticleSystem sandParticles;

        [Header("Audio")]
        public AudioSource weatherAudioSource;
        public AudioClip stormSound;
        public AudioClip blizzardSound;
        public AudioClip acidRainSound;

        [Header("Timing")]
        public float minWeatherDuration = 60f;
        public float maxWeatherDuration = 300f;
        public float minClearDuration = 90f;
        public float maxClearDuration = 240f;

        public NetworkVariable<int> CurrentWeather = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public override void OnNetworkSpawn()
        {
            CurrentWeather.OnValueChanged += (_, val) => ApplyWeatherClientRpc((WeatherType)val);
            if (IsServer) StartCoroutine(WeatherCycle());
        }

        IEnumerator WeatherCycle()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(minClearDuration, maxClearDuration));

                WeatherType next = PickRandomStorm();
                CurrentWeather.Value = (int)next;

                yield return new WaitForSeconds(Random.Range(minWeatherDuration, maxWeatherDuration));

                CurrentWeather.Value = (int)WeatherType.Clear;
            }
        }

        WeatherType PickRandomStorm()
        {
            float r = Random.value;
            if (r < 0.3f) return WeatherType.ToxicStorm;
            if (r < 0.5f) return WeatherType.Blizzard;
            if (r < 0.65f) return WeatherType.AcidRain;
            if (r < 0.8f) return WeatherType.SandStorm;
            return WeatherType.ToxicStorm;
        }

        [ClientRpc]
        void ApplyWeatherClientRpc(WeatherType weather)
        {
            StopAllParticles();
            StopAudio();

            switch (weather)
            {
                case WeatherType.ToxicStorm:
                    stormParticles?.Play();
                    PlayAudio(stormSound);
                    RenderSettings.fogColor = new Color(0.3f, 0.5f, 0.1f);
                    RenderSettings.fogDensity = 0.06f;
                    RenderSettings.fog = true;
                    break;

                case WeatherType.Blizzard:
                    snowParticles?.Play();
                    PlayAudio(blizzardSound);
                    RenderSettings.fogColor = Color.white;
                    RenderSettings.fogDensity = 0.08f;
                    RenderSettings.fog = true;
                    break;

                case WeatherType.AcidRain:
                    acidParticles?.Play();
                    rainParticles?.Play();
                    PlayAudio(acidRainSound);
                    RenderSettings.fogColor = new Color(0.4f, 0.7f, 0.1f);
                    RenderSettings.fog = true;
                    break;

                case WeatherType.SandStorm:
                    sandParticles?.Play();
                    RenderSettings.fogColor = new Color(0.8f, 0.6f, 0.2f);
                    RenderSettings.fogDensity = 0.1f;
                    RenderSettings.fog = true;
                    break;

                case WeatherType.Clear:
                    RenderSettings.fog = false;
                    break;
            }

            UI.UIManager.Instance?.ShowNotification(weather == WeatherType.Clear
                ? "Weather cleared."
                : $"WARNING: {weather} incoming!");
        }

        void StopAllParticles()
        {
            rainParticles?.Stop();
            stormParticles?.Stop();
            snowParticles?.Stop();
            acidParticles?.Stop();
            sandParticles?.Stop();
        }

        void PlayAudio(AudioClip clip)
        {
            if (weatherAudioSource == null || clip == null) return;
            weatherAudioSource.clip = clip;
            weatherAudioSource.loop = true;
            weatherAudioSource.Play();
        }

        void StopAudio()
        {
            weatherAudioSource?.Stop();
        }

        // ─── Damage Players in Storm ──────────────────────────────
        void Update()
        {
            if (!IsServer) return;
            if (CurrentWeather.Value == (int)WeatherType.Clear) return;

            foreach (var client in NetworkManager.Singleton.ConnectedClients)
            {
                var pc = client.Value.PlayerObject?.GetComponent<Player.PlayerController>();
                if (pc == null) continue;

                // Only damage if outdoors (not in shelter)
                // In production: check if player is inside a building collider
                switch ((WeatherType)CurrentWeather.Value)
                {
                    case WeatherType.ToxicStorm:
                        pc.DrainOxygen(8f);
                        pc.TakeDamage(1f * Time.deltaTime);
                        break;
                    case WeatherType.AcidRain:
                        pc.TakeDamage(2f * Time.deltaTime);
                        break;
                    case WeatherType.Blizzard:
                        pc.TakeDamage(0.5f * Time.deltaTime);
                        break;
                }
            }
        }
    }
}
