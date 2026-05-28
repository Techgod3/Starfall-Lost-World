using UnityEngine;

/// <summary>
/// Thin singleton wrapper so CreatureAI can reach taming UI
/// without a direct UIManager dependency.
/// </summary>
public class TamingUI : MonoBehaviour
{
    public static TamingUI Instance { get; private set; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void UpdateProgress(float trust, float required, string creatureName)
        => UIManager.Instance?.UpdateProgress(trust, required, creatureName);

    public void ShowTamedMessage(string creatureName)
        => UIManager.Instance?.ShowTamedMessage(creatureName);
}
