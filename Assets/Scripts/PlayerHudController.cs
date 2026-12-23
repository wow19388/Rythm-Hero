using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class PlayerHudController : MonoBehaviour
{
    [Header("Scene Canvas")]
    [SerializeField] private Canvas hudCanvas;
    [SerializeField] private Image healthFill;
    [SerializeField] private Text healthLabel;
    [SerializeField] private Text potionCountLabel;
    [SerializeField] private Text inventoryPotionCountLabel;
    [SerializeField] private Text inventoryPageTitle;
    [SerializeField] private GameObject inventoryOverlay;
    [SerializeField] private RectTransform inventoryCloseRect;
    [SerializeField] private GameObject[] inventoryPages = new GameObject[4];
    [SerializeField] private RectTransform[] inventoryTabRects = new RectTransform[4];
    [SerializeField] private Image[] inventoryTabImages = new Image[4];
    [SerializeField] private Text[] inventoryTabLabels = new Text[4];
    [SerializeField] private Image[] cooldownMasks = new Image[3];
    [SerializeField] private Text[] cooldownLabels = new Text[3];
    [SerializeField] private Text[] skillNameLabels = new Text[3];
    [SerializeField] private Text[] skillKeyLabels = new Text[3];
    [SerializeField] private Text[] inventorySkillNameLabels = new Text[3];
    [SerializeField] private Text skillActivationToast;
    [SerializeField] private RectTransform rhythmTrack;
    [SerializeField] private RectTransform rhythmCursor;
    [SerializeField] private Text[] rhythmBeatLabels;

    private PlayerVitals vitals;
    private PlayerSkillController skills;
    private Font koreanFont;
    private int[] lastDisplayedCooldown = { -1, -1, -1 };
    private int lastHealth = -1;
    private int lastPotionCount = -1;
    private float toastRemaining;
    private bool inventoryOpen;

    public bool BlocksGameplayInput { get; private set; }

    private void Start()
    {
        vitals = GetComponent<PlayerVitals>();
        skills = GetComponent<PlayerSkillController>();

        if (hudCanvas == null)
        {
            Debug.LogError("PlayerHudController needs the PlayerHUD Canvas from the scene.", this);
            enabled = false;
            return;
        }

        ApplyKoreanFont();
        if (inventoryPages.Length > 0)
        {
            SetInventoryTab(0);
        }
        SetInventoryOpen(false);
        RefreshHud();

        if (skills != null)
        {
            skills.SkillActivated += OnSkillActivated;
            skills.RhythmFailed += ShowSkillMessage;
        }
    }

    private void OnEnable()
    {
        if (skills != null)
        {
            skills.SkillActivated += OnSkillActivated;
            skills.RhythmFailed += ShowSkillMessage;
        }
    }

    private void OnDisable()
    {
        if (skills != null)
        {
            skills.SkillActivated -= OnSkillActivated;
            skills.RhythmFailed -= ShowSkillMessage;
        }
    }

    private void Update()
    {
        bool inventoryWasOpen = inventoryOpen;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            SetInventoryOpen(!inventoryOpen);
        }

        Mouse mouse = Mouse.current;
        if (inventoryOpen && mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            HandleInventoryClick(mouse.position.ReadValue());
        }

        BlocksGameplayInput = inventoryWasOpen || inventoryOpen;
        RefreshHud();

        if (toastRemaining > 0f)
        {
            toastRemaining -= Time.deltaTime;
            if (toastRemaining <= 0f && skillActivationToast != null)
            {
                skillActivationToast.gameObject.SetActive(false);
            }
        }
    }

    private void RefreshHud()
    {
        UpdateHealthAndPotion();
        UpdateSkillCooldowns();
    }

    private void LateUpdate()
    {
        if (rhythmTrack == null || skills == null)
        {
            return;
        }

        bool active = skills.IsRhythmActive && !inventoryOpen;
        if (rhythmTrack.gameObject.activeSelf != active)
        {
            rhythmTrack.gameObject.SetActive(active);
            if (!active && toastRemaining <= 0f)
            {
                skillActivationToast.gameObject.SetActive(false);
            }
        }
        if (!active)
        {
            return;
        }

        float elapsed = skills.RhythmElapsed;
        PlaceOnRhythmTrack(rhythmCursor, elapsed);
        for (int i = 0; i < rhythmBeatLabels.Length; i++)
        {
            Text label = rhythmBeatLabels[i];
            bool visible = i < skills.RhythmBeatCount;
            label.gameObject.SetActive(visible);
            if (!visible)
            {
                continue;
            }

            float beatTime = skills.GetBeatTime(i);
            bool canHit = i == skills.NextRhythmBeat &&
                          Mathf.Abs(beatTime - elapsed) <= skills.RhythmHitWindow;
            PlaceOnRhythmTrack(label.rectTransform, beatTime);
            label.color = i < skills.NextRhythmBeat ? new Color(0.52f, 0.63f, 0.68f)
                : canHit ? new Color(0.35f, 1f, 0.70f) : Color.white;
            label.text = canHit ? $"[{skills.GetBeatKey(i)}]" : skills.GetBeatKey(i).ToString();
        }

        skillActivationToast.text = $"{skills.RhythmSkillName} · {skills.RhythmRarityName}   |   커서가 키에 닿을 때 입력";
        skillActivationToast.gameObject.SetActive(true);
        toastRemaining = 0f;
    }

    private static void PlaceOnRhythmTrack(RectTransform marker, float seconds)
    {
        float progress = Mathf.Clamp01(seconds / PlayerSkillController.RhythmDuration);
        float x = Mathf.Lerp(0.03f, 0.97f, progress);
        marker.anchorMin = new Vector2(x, marker.anchorMin.y);
        marker.anchorMax = new Vector2(x, marker.anchorMax.y);
    }

    private void UpdateHealthAndPotion()
    {
        if (vitals == null)
        {
            return;
        }

        if (healthFill != null)
        {
            healthFill.fillAmount = vitals.MaxHealth > 0
                ? (float)vitals.CurrentHealth / vitals.MaxHealth
                : 0f;
            healthFill.color = healthFill.fillAmount <= 0.25f
                ? new Color(0.95f, 0.24f, 0.24f)
                : new Color(0.2f, 0.86f, 0.48f);
        }

        if (healthLabel != null && lastHealth != vitals.CurrentHealth)
        {
            healthLabel.text = $"{vitals.CurrentHealth} / {vitals.MaxHealth}";
            lastHealth = vitals.CurrentHealth;
        }

        if (lastPotionCount != vitals.PotionCount)
        {
            if (potionCountLabel != null)
            {
                potionCountLabel.text = $"x{vitals.PotionCount}";
            }
            if (inventoryPotionCountLabel != null)
            {
                inventoryPotionCountLabel.text = $"x{vitals.PotionCount}";
            }
            lastPotionCount = vitals.PotionCount;
        }
    }

    private void UpdateSkillCooldowns()
    {
        if (skills == null)
        {
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            bool equipped = skills.HasEquippedSkill(i);
            float duration = skills.GetCooldownDuration(i);
            float remaining = skills.GetCooldownRemaining(i);
            bool coolingDown = equipped && remaining > 0f;

            if (cooldownMasks[i] != null)
            {
                cooldownMasks[i].fillAmount = duration > 0f ? remaining / duration : 0f;
                cooldownMasks[i].enabled = coolingDown;
            }

            string skillName = skills.GetSkillName(i);
            if (skillNameLabels[i] != null)
            {
                skillNameLabels[i].text = skillName;
                skillNameLabels[i].gameObject.SetActive(equipped && !coolingDown);
            }
            if (skillKeyLabels[i] != null)
            {
                skillKeyLabels[i].text = skills.GetKeyName(i);
            }
            if (inventorySkillNameLabels[i] != null)
            {
                inventorySkillNameLabels[i].text = skillName;
                inventorySkillNameLabels[i].gameObject.SetActive(equipped);
            }

            int displayedSeconds = coolingDown ? Mathf.CeilToInt(remaining) : 0;
            if (cooldownLabels[i] != null && lastDisplayedCooldown[i] != displayedSeconds)
            {
                cooldownLabels[i].text = coolingDown ? displayedSeconds.ToString() : string.Empty;
                cooldownLabels[i].gameObject.SetActive(coolingDown);
                lastDisplayedCooldown[i] = displayedSeconds;
            }
        }
    }

    private void SetInventoryOpen(bool open)
    {
        inventoryOpen = open;
        if (inventoryOverlay != null)
        {
            inventoryOverlay.SetActive(open);
        }
    }

    private void HandleInventoryClick(Vector2 screenPosition)
    {
        if (inventoryCloseRect != null && RectTransformUtility.RectangleContainsScreenPoint(
                inventoryCloseRect, screenPosition, null))
        {
            SetInventoryOpen(false);
            return;
        }

        for (int i = 0; i < inventoryTabRects.Length; i++)
        {
            if (inventoryTabRects[i] != null && RectTransformUtility.RectangleContainsScreenPoint(
                    inventoryTabRects[i], screenPosition, null))
            {
                SetInventoryTab(i);
                return;
            }
        }
    }

    private void SetInventoryTab(int tabIndex)
    {
        if (tabIndex < 0 || tabIndex >= inventoryPages.Length)
        {
            return;
        }

        for (int i = 0; i < inventoryPages.Length; i++)
        {
            if (inventoryPages[i] != null)
            {
                inventoryPages[i].SetActive(i == tabIndex);
            }

            bool isSelected = i == tabIndex;
            if (inventoryTabImages[i] != null)
            {
                inventoryTabImages[i].color = isSelected
                    ? new Color(0.08f, 0.48f, 0.62f, 0.98f)
                    : new Color(0.08f, 0.11f, 0.16f, 0.96f);
            }
            if (inventoryTabLabels[i] != null)
            {
                inventoryTabLabels[i].color = isSelected
                    ? Color.white
                    : new Color(0.67f, 0.74f, 0.83f, 1f);
            }
        }

        if (inventoryPageTitle != null)
        {
            inventoryPageTitle.text = tabIndex switch
            {
                1 => "스킬",
                2 => "장비",
                3 => "설정",
                _ => "보관함"
            };
        }
    }

    private void OnSkillActivated(int slot)
    {
        if (slot < 0 || slot >= 3 || skillActivationToast == null || skills == null)
        {
            return;
        }

        ShowSkillMessage($"{skills.GetSkillName(slot)} 발동");
    }

    private void ShowSkillMessage(string message)
    {
        if (skillActivationToast == null)
        {
            return;
        }

        skillActivationToast.text = message;
        skillActivationToast.gameObject.SetActive(true);
        toastRemaining = 0.9f;
    }

    private void ApplyKoreanFont()
    {
        koreanFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 18);
        if (koreanFont == null)
        {
            koreanFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        if (koreanFont == null)
        {
            return;
        }

        foreach (Text label in hudCanvas.GetComponentsInChildren<Text>(true))
        {
            label.font = koreanFont;
        }
    }
}
