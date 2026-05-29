using System.Collections;
using UnityEngine;

namespace Starfall.World
{
    public class AmbientAudioManager : MonoBehaviour
    {
        public static AmbientAudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        public AudioSource musicSource;
        public AudioSource ambienceSource;

        [Header("Settings")]
        public float crossfadeDuration = 3f;

        private BiomeZone _currentBiome;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void CrossfadeToBiome(BiomeZone zone)
        {
            if (_currentBiome == zone) return;
            _currentBiome = zone;

            if (zone.biomeMusic != null)
                StartCoroutine(CrossfadeMusic(zone.biomeMusic));

            if (zone.biomeAmbience != null)
                StartCoroutine(CrossfadeAmbience(zone.biomeAmbience));
        }

        IEnumerator CrossfadeMusic(AudioClip newClip)
        {
            float startVol = musicSource.volume;

            // Fade out
            float t = 0f;
            while (t < crossfadeDuration * 0.5f)
            {
                musicSource.volume = Mathf.Lerp(startVol, 0f, t / (crossfadeDuration * 0.5f));
                t += Time.deltaTime;
                yield return null;
            }

            musicSource.clip = newClip;
            musicSource.Play();

            // Fade in
            t = 0f;
            while (t < crossfadeDuration * 0.5f)
            {
                musicSource.volume = Mathf.Lerp(0f, startVol, t / (crossfadeDuration * 0.5f));
                t += Time.deltaTime;
                yield return null;
            }

            musicSource.volume = startVol;
        }

        IEnumerator CrossfadeAmbience(AudioClip newClip)
        {
            float startVol = ambienceSource.volume;

            float t = 0f;
            while (t < crossfadeDuration)
            {
                ambienceSource.volume = Mathf.Lerp(startVol, 0f, t / crossfadeDuration);
                t += Time.deltaTime;
                yield return null;
            }

            ambienceSource.clip = newClip;
            ambienceSource.Play();

            t = 0f;
            while (t < crossfadeDuration)
            {
                ambienceSource.volume = Mathf.Lerp(0f, startVol, t / crossfadeDuration);
                t += Time.deltaTime;
                yield return null;
            }

            ambienceSource.volume = startVol;
        }
    }
}
