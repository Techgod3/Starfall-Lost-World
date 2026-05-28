using System.Collections;
using UnityEngine;

public class AmbientAudioManager : MonoBehaviour
{
    public static AmbientAudioManager Instance { get; private set; }

    [SerializeField] AudioSource _sourceA;
    [SerializeField] AudioSource _sourceB;
    [SerializeField] float crossfadeDuration = 2f;

    bool _usingA = true;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void CrossfadeTo(AudioClip clip)
    {
        AudioSource fadeIn  = _usingA ? _sourceB : _sourceA;
        AudioSource fadeOut = _usingA ? _sourceA : _sourceB;

        fadeIn.clip = clip;
        fadeIn.Play();
        _usingA = !_usingA;

        StartCoroutine(Crossfade(fadeOut, fadeIn));
    }

    IEnumerator Crossfade(AudioSource fadeOut, AudioSource fadeIn)
    {
        float t = 0f;
        float startVol = fadeOut.volume;

        while (t < crossfadeDuration)
        {
            t += Time.deltaTime;
            float pct = t / crossfadeDuration;
            fadeOut.volume = Mathf.Lerp(startVol, 0f, pct);
            fadeIn.volume  = Mathf.Lerp(0f, 1f, pct);
            yield return null;
        }

        fadeOut.Stop();
    }
}
