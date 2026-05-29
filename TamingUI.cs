using UnityEngine;

namespace Starfall.UI
{
    public class TamingUI : MonoBehaviour
    {
        public static TamingUI Instance { get; private set; }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void UpdateTrustBar(float percent)
        {
            UIManager.Instance?.UpdateTrustBar(percent);
        }

        public void ShowCreatureName(string name)
        {
            UIManager.Instance?.ShowNotification($"Feeding: {name}");
        }

        public void HideTamingUI()
        {
            // UIManager handles visibility via UpdateTrustBar >= 1
        }
    }
}
