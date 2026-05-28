using System.Collections;
using UnityEngine;

/// <summary>
/// Attach to resource node GameObjects. The Skitterling companion
/// calls Activate() to highlight them for the player.
/// </summary>
public class ResourceHighlight : MonoBehaviour
{
    [SerializeField] Renderer _renderer;
    [SerializeField] Color highlightColor = new Color(0.36f, 0.78f, 0.46f, 1f); // alien green
    [SerializeField] float pulseSpeed = 2f;

    MaterialPropertyBlock _mpb;
    Color _originalColor;
    bool _active;
    float _timer;

    void Awake()
    {
        _mpb = new MaterialPropertyBlock();
        _renderer ??= GetComponentInChildren<Renderer>();
        if (_renderer != null)
        {
            _renderer.GetPropertyBlock(_mpb);
            _originalColor = _mpb.GetColor("_BaseColor");
        }
    }

    public void Activate(float duration)
    {
        StopAllCoroutines();
        StartCoroutine(HighlightRoutine(duration));
    }

    IEnumerator HighlightRoutine(float duration)
    {
        _active = true;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float ping = Mathf.Abs(Mathf.Sin(elapsed * pulseSpeed));
            Color c = Color.Lerp(_originalColor, highlightColor, ping);

            _mpb.SetColor("_BaseColor", c);
            _renderer?.SetPropertyBlock(_mpb);

            yield return null;
        }

        // Restore original color
        _mpb.SetColor("_BaseColor", _originalColor);
        _renderer?.SetPropertyBlock(_mpb);
        _active = false;
    }
}
