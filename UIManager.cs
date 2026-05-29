using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Starfall.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("HUD")]
        public Slider healthBar;
        public Slider oxygenBar;
        public Slider hungerBar;
        public Slider thirstBar;
        public Slider staminaBar;
        public Slider jetpackFuelBar;
        public Slider shipRepairBar;
        public TextMeshProUGUI biomeNameText;
        public TextMeshProUGUI coordinateText;

        [Header("ARIA Messages")]
        public GameObject ariaPanel;
        public TextMeshProUGUI ariaText;
        public float ariaDisplayDuration = 6f;

        [Header("Narrative")]
        public GameObject narrativePanel;
        public TextMeshProUGUI narrativeText;
        public float narrativeDisplayDuration = 5f;

        [Header("Notification Toast")]
        public GameObject notificationPanel;
        public TextMeshProUGUI notificationText;

        [Header("Death Screen")]
        public GameObject deathScreen;
        public Button respawnButton;

        [Header("Ending Screen")]
        public GameObject endingScreen;
        public TextMeshProUGUI endingText;

        [Header("Inventory UI")]
        public GameObject inventoryPanel;
        public GameObject craftingPanel;

        [Header("Hotbar")]
        public Image[] hotbarSlotIcons;
        public Image[] hotbarSlotHighlights;
        public TextMeshProUGUI[] hotbarQuantityTexts;

        [Header("Crafting Progress")]
        public GameObject craftingProgressPanel;
        public Slider craftingProgressBar;
        public TextMeshProUGUI craftingItemText;

        [Header("Taming")]
        public GameObject tamingPanel;
        public Slider tamingTrustBar;
        public TextMeshProUGUI tamingCreatureNameText;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            HideAll();
            if (respawnButton) respawnButton.onClick.AddListener(OnRespawnPressed);
        }

        void HideAll()
        {
            SetActive(deathScreen, false);
            SetActive(endingScreen, false);
            SetActive(ariaPanel, false);
            SetActive(narrativePanel, false);
            SetActive(notificationPanel, false);
            SetActive(craftingProgressPanel, false);
            SetActive(tamingPanel, false);
            SetActive(inventoryPanel, false);
            SetActive(craftingPanel, false);
        }

        // ─── HUD Update (called from PlayerController) ────────────
        public void UpdateHUD(Player.PlayerController pc)
        {
            SetSlider(healthBar,  pc.Health.Value,  pc.maxHealth);
            SetSlider(oxygenBar,  pc.Oxygen.Value,  pc.maxOxygen);
            SetSlider(hungerBar,  pc.Hunger.Value,  pc.maxHunger);
            SetSlider(thirstBar,  pc.Thirst.Value,  pc.maxThirst);
            SetSlider(staminaBar, pc.GetStamina(),  pc.maxStamina);

            if (jetpackFuelBar)
            {
                jetpackFuelBar.gameObject.SetActive(pc.hasJetpack);
                SetSlider(jetpackFuelBar, pc.GetJetpackFuel(), pc.jetpackFuel);
            }

            if (coordinateText)
                coordinateText.text = $"{pc.transform.position.x:F0}, {pc.transform.position.z:F0}";
        }

        public void UpdateShipRepair(float percent) => SetSlider(shipRepairBar, percent, 1f);

        // ─── ARIA ─────────────────────────────────────────────────
        public void ShowARIAMessage(string msg)
        {
            StopAllCoroutines();
            if (ariaText) ariaText.text = msg;
            SetActive(ariaPanel, true);
            StartCoroutine(HideAfter(ariaPanel, ariaDisplayDuration));
        }

        // ─── Narrative ────────────────────────────────────────────
        public void ShowNarrativeText(string msg)
        {
            if (narrativeText) narrativeText.text = msg;
            SetActive(narrativePanel, true);
            StartCoroutine(HideAfter(narrativePanel, narrativeDisplayDuration));
        }

        // ─── Toast ────────────────────────────────────────────────
        public void ShowNotification(string msg)
        {
            if (notificationText) notificationText.text = msg;
            SetActive(notificationPanel, true);
            StartCoroutine(HideAfter(notificationPanel, 3f));
        }

        // ─── Biome ────────────────────────────────────────────────
        public void ShowBiomeName(string name)
        {
            if (biomeNameText) biomeNameText.text = name;
            StartCoroutine(HideTextAfter(biomeNameText, 3f));
        }

        // ─── Crafting Progress ────────────────────────────────────
        public void ShowCraftingProgress(string recipeId, float duration)
        {
            SetActive(craftingProgressPanel, true);
            if (craftingItemText) craftingItemText.text = $"Crafting: {recipeId}";
            StartCoroutine(CraftingProgressRoutine(duration));
        }

        IEnumerator CraftingProgressRoutine(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                SetSlider(craftingProgressBar, elapsed, duration);
                yield return null;
            }
            SetActive(craftingProgressPanel, false);
        }

        // ─── Taming ───────────────────────────────────────────────
        public void UpdateTrustBar(float percent)
        {
            SetActive(tamingPanel, true);
            SetSlider(tamingTrustBar, percent, 1f);
            if (percent >= 1f) StartCoroutine(HideAfter(tamingPanel, 2f));
        }

        // ─── Death ────────────────────────────────────────────────
        public void ShowDeathScreen()
        {
            SetActive(deathScreen, true);
            Cursor.lockState = CursorLockMode.None;
        }

        void OnRespawnPressed()
        {
            SetActive(deathScreen, false);
            Cursor.lockState = CursorLockMode.Locked;
            // PlayerController.RequestRespawnServerRpc() should be called by the button
        }

        // ─── Ending ───────────────────────────────────────────────
        public void ShowEndingScreen(string msg)
        {
            if (endingText) endingText.text = msg;
            SetActive(endingScreen, true);
            Cursor.lockState = CursorLockMode.None;
        }

        // ─── Toggle Panels (input) ────────────────────────────────
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
                inventoryPanel?.SetActive(!inventoryPanel.activeSelf);

            if (Input.GetKeyDown(KeyCode.C))
                craftingPanel?.SetActive(!craftingPanel.activeSelf);
        }

        // ─── Helpers ──────────────────────────────────────────────
        void SetSlider(Slider s, float val, float max)
        {
            if (s == null) return;
            s.maxValue = max;
            s.value = val;
        }

        void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }

        IEnumerator HideAfter(GameObject go, float delay)
        {
            yield return new WaitForSeconds(delay);
            SetActive(go, false);
        }

        IEnumerator HideTextAfter(TextMeshProUGUI t, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (t) t.text = "";
        }
    }
}
