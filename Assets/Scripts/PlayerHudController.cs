using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class PlayerHudController : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.035f, 0.055f, 0.09f, 0.9f);
    private static readonly Color[] SkillColors =
    {
        new Color(0.17f, 0.72f, 0.95f),
        new Color(0.69f, 0.39f, 0.98f),
        new Color(0.98f, 0.57f, 0.2f)
    };

    private PlayerVitals vitals;
    private PlayerSkillController skills;
    private GameObject canvasObject;
    private Sprite whiteSprite;
    private Sprite potionSprite;
    private Font uiFont;

    private Image healthFill;
    private Text healthLabel;
    private Text potionCountLabel;
    private Text inventoryDetails;
    private GameObject inventoryPanel;
    private Text skillActivationToast;
    private float toastRemaining;

    private Image[] cooldownMasks;
    private Text[] cooldownLabels;
    private Text[] skillNameLabels;
    private Text[] skillKeyLabels;
    private int[] lastDisplayedCooldown;
    private int lastHealth = -1;
    private int lastPotionCount = -1;
    private bool inventoryOpen;

    private void Awake()
    {
        cooldownMasks = new Image[3];
        cooldownLabels = new Text[3];
        skillNameLabels = new Text[3];
        skillKeyLabels = new Text[3];
        lastDisplayedCooldown = new[] { -1, -1, -1 };

        vitals = GetComponent<PlayerVitals>();
        skills = GetComponent<PlayerSkillController>();
        CreateHud();
        RefreshStaticLabels();
    }

    private void OnEnable()
    {
        if (skills != null)
        {
            skills.SkillActivated += OnSkillActivated;
        }
    }

    private void OnDisable()
    {
        if (skills != null)
        {
            skills.SkillActivated -= OnSkillActivated;
        }
    }

    private void OnDestroy()
    {
        if (canvasObject != null)
        {
            Destroy(canvasObject);
        }

        if (potionSprite != null)
        {
            Destroy(potionSprite.texture);
            Destroy(potionSprite);
        }

        if (whiteSprite != null)
        {
            Destroy(whiteSprite.texture);
            Destroy(whiteSprite);
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            inventoryOpen = !inventoryOpen;
            inventoryPanel.SetActive(inventoryOpen);
        }

        UpdateHealthAndPotion();
        UpdateSkillCooldowns();
        UpdateInventoryDetails();

        if (toastRemaining > 0f)
        {
            toastRemaining -= Time.deltaTime;
            if (toastRemaining <= 0f)
            {
                skillActivationToast.gameObject.SetActive(false);
            }
        }
    }

    private void CreateHud()
    {
        whiteSprite = CreateWhiteSprite();
        potionSprite = CreatePotionSprite();

        canvasObject = new GameObject("PlayerHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CreateHealthAndPotionHud(canvas.transform);
        CreateSkillHud(canvas.transform);
        CreateInventoryPanel(canvas.transform);
        CreateToast(canvas.transform);
    }

    private void CreateHealthAndPotionHud(Transform parent)
    {
        RectTransform panel = CreateRect("HealthAndPotionPanel", parent, new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(520f, 92f));
        AddImage(panel.gameObject, PanelColor);

        CreateText("HealthTitle", panel, new Vector2(-68f, 68f), new Vector2(330f, 20f),
            "체력", 16, Color.white, TextAnchor.MiddleLeft);

        RectTransform barBackground = CreateRect("HealthBarBackground", panel, Vector2.zero, Vector2.zero,
            new Vector2(0.5f, 0.5f), new Vector2(-70f, 36f), new Vector2(330f, 24f));
        AddImage(barBackground.gameObject, new Color(0.13f, 0.16f, 0.21f, 1f));

        RectTransform fillRect = CreateRect("HealthBarFill", barBackground, Vector2.zero, Vector2.one,
            new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        healthFill = AddImage(fillRect.gameObject, new Color(0.2f, 0.86f, 0.48f, 1f));
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        healthFill.fillAmount = 1f;

        healthLabel = CreateText("HealthValue", barBackground, Vector2.zero, new Vector2(330f, 24f),
            "100 / 100", 15, Color.white, TextAnchor.MiddleCenter);

        RectTransform potionPanel = CreateRect("PotionPanel", panel, Vector2.zero, Vector2.zero,
            new Vector2(0.5f, 0.5f), new Vector2(182f, 46f), new Vector2(112f, 68f));
        AddImage(potionPanel.gameObject, new Color(0.09f, 0.12f, 0.17f, 1f));

        Image potionIcon = AddImage(CreateRect("PotionIcon", potionPanel, Vector2.zero, Vector2.zero,
            new Vector2(0.5f, 0.5f), new Vector2(-24f, 3f), new Vector2(42f, 48f)).gameObject, Color.white);
        potionIcon.sprite = potionSprite;
        potionIcon.preserveAspect = true;

        potionCountLabel = CreateText("PotionCount", potionPanel, new Vector2(20f, 9f), new Vector2(52f, 28f),
            "x3", 20, Color.white, TextAnchor.MiddleCenter);
        CreateText("PotionKey", potionPanel, new Vector2(20f, -17f), new Vector2(52f, 22f),
            "T", 14, new Color(0.72f, 0.79f, 0.88f), TextAnchor.MiddleCenter);
    }

    private void CreateSkillHud(Transform parent)
    {
        RectTransform panel = CreateRect("SkillPanel", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(286f, 108f));
        AddImage(panel.gameObject, PanelColor);
        CreateText("SkillPanelTitle", panel, new Vector2(-143f, 95f), new Vector2(260f, 22f),
            "장착 스킬", 15, Color.white, TextAnchor.MiddleCenter);

        for (int i = 0; i < cooldownMasks.Length; i++)
        {
            RectTransform slot = CreateRect($"SkillSlot{i + 1}", panel, Vector2.zero, Vector2.zero,
                new Vector2(0.5f, 0.5f), new Vector2(-238f + i * 88f, 48f), new Vector2(76f, 76f));
            AddImage(slot.gameObject, new Color(0.08f, 0.1f, 0.15f, 1f));

            RectTransform iconRect = CreateRect("SkillIcon", slot, Vector2.zero, Vector2.zero,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(50f, 50f));
            AddImage(iconRect.gameObject, SkillColors[i]);

            string numeral = i == 0 ? "I" : i == 1 ? "II" : "III";
            CreateText("SkillIconLabel", iconRect, Vector2.zero, new Vector2(50f, 50f),
                numeral, 22, Color.white, TextAnchor.MiddleCenter);

            RectTransform maskRect = CreateRect("CooldownMask", iconRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            cooldownMasks[i] = AddImage(maskRect.gameObject, new Color(0f, 0f, 0f, 0.72f));
            cooldownMasks[i].type = Image.Type.Filled;
            cooldownMasks[i].fillMethod = Image.FillMethod.Vertical;
            cooldownMasks[i].fillOrigin = (int)Image.OriginVertical.Bottom;
            cooldownMasks[i].fillAmount = 0f;
            cooldownMasks[i].enabled = false;

            cooldownLabels[i] = CreateText("Cooldown", iconRect, Vector2.zero, new Vector2(50f, 50f),
                string.Empty, 17, Color.white, TextAnchor.MiddleCenter);
            cooldownLabels[i].gameObject.SetActive(false);

            skillNameLabels[i] = CreateText("SkillName", slot, new Vector2(0f, -25f), new Vector2(48f, 18f),
                $"스킬 {i + 1}", 11, Color.white, TextAnchor.MiddleCenter);
            skillKeyLabels[i] = CreateText("SkillKey", slot, new Vector2(28f, -25f), new Vector2(22f, 20f),
                "Z", 12, new Color(1f, 0.85f, 0.44f), TextAnchor.MiddleCenter);
        }
    }

    private void CreateInventoryPanel(Transform parent)
    {
        RectTransform panel = CreateRect("InventoryPanel", parent, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 340f));
        AddImage(panel.gameObject, new Color(0.025f, 0.035f, 0.06f, 0.97f));
        CreateText("InventoryTitle", panel, new Vector2(0f, 132f), new Vector2(420f, 42f),
            "보관함", 28, Color.white, TextAnchor.MiddleCenter);
        CreateText("InventoryHint", panel, new Vector2(0f, 96f), new Vector2(420f, 24f),
            "E 키로 닫기", 15, new Color(0.66f, 0.74f, 0.84f), TextAnchor.MiddleCenter);
        CreateText("InventoryDetails", panel, new Vector2(0f, -5f), new Vector2(420f, 150f),
            string.Empty, 19, Color.white, TextAnchor.MiddleCenter).alignment = TextAnchor.MiddleLeft;

        inventoryDetails = panel.Find("InventoryDetails").GetComponent<Text>();
        inventoryPanel = panel.gameObject;
        inventoryPanel.SetActive(false);
    }

    private void CreateToast(Transform parent)
    {
        skillActivationToast = CreateText("SkillActivationToast", parent,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 140f), new Vector2(520f, 36f), string.Empty, 22,
            new Color(1f, 0.88f, 0.48f), TextAnchor.MiddleCenter);
        skillActivationToast.gameObject.SetActive(false);
    }

    private void UpdateHealthAndPotion()
    {
        if (vitals == null)
        {
            return;
        }

        healthFill.fillAmount = vitals.MaxHealth > 0 ? (float)vitals.CurrentHealth / vitals.MaxHealth : 0f;
        healthFill.color = healthFill.fillAmount <= 0.25f
            ? new Color(0.95f, 0.24f, 0.24f)
            : new Color(0.2f, 0.86f, 0.48f);

        if (lastHealth != vitals.CurrentHealth)
        {
            healthLabel.text = $"{vitals.CurrentHealth} / {vitals.MaxHealth}";
            lastHealth = vitals.CurrentHealth;
        }

        if (lastPotionCount != vitals.PotionCount)
        {
            potionCountLabel.text = $"x{vitals.PotionCount}";
            lastPotionCount = vitals.PotionCount;
        }
    }

    private void UpdateSkillCooldowns()
    {
        if (skills == null)
        {
            return;
        }

        for (int i = 0; i < cooldownMasks.Length; i++)
        {
            float duration = skills.GetCooldownDuration(i);
            float remaining = skills.GetCooldownRemaining(i);
            bool coolingDown = remaining > 0f;
            cooldownMasks[i].enabled = coolingDown;
            cooldownMasks[i].fillAmount = duration > 0f ? remaining / duration : 0f;
            skillNameLabels[i].text = skills.GetSkillName(i);
            skillKeyLabels[i].text = skills.GetKeyName(i);

            int displayedSeconds = coolingDown ? Mathf.CeilToInt(remaining) : 0;
            if (lastDisplayedCooldown[i] != displayedSeconds)
            {
                cooldownLabels[i].text = coolingDown ? displayedSeconds.ToString() : string.Empty;
                cooldownLabels[i].gameObject.SetActive(coolingDown);
                lastDisplayedCooldown[i] = displayedSeconds;
            }
        }
    }

    private void UpdateInventoryDetails()
    {
        if (!inventoryOpen || vitals == null || skills == null)
        {
            return;
        }

        inventoryDetails.text =
            $"장착 스킬 (최대 3개)\n" +
            $"Z  {skills.GetSkillName(0)}    쿨타임 {skills.GetCooldownDuration(0):0}초\n" +
            $"X  {skills.GetSkillName(1)}    쿨타임 {skills.GetCooldownDuration(1):0}초\n" +
            $"C  {skills.GetSkillName(2)}    쿨타임 {skills.GetCooldownDuration(2):0}초\n\n" +
            $"회복 포션  x{vitals.PotionCount}\n" +
            $"T 키 사용 · 체력 {vitals.PotionHealAmount} 회복";
    }

    private void RefreshStaticLabels()
    {
        UpdateHealthAndPotion();
        UpdateSkillCooldowns();
    }

    private void OnSkillActivated(int slot)
    {
        if (slot < 0 || slot >= 3)
        {
            return;
        }

        skillActivationToast.text = $"{skills.GetSkillName(slot)} 발동";
        skillActivationToast.gameObject.SetActive(true);
        toastRemaining = 0.9f;
    }

    private RectTransform CreateRect(string objectName, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        return rect;
    }

    private Image AddImage(GameObject target, Color color)
    {
        Image image = target.AddComponent<Image>();
        image.sprite = whiteSprite;
        image.color = color;
        return image;
    }

    private Text CreateText(string objectName, Transform parent, Vector2 anchoredPosition,
        Vector2 size, string value, int fontSize, Color color, TextAnchor alignment)
    {
        return CreateText(objectName, parent, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
            anchoredPosition, size, value, fontSize, color, alignment);
    }

    private Text CreateText(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPosition, Vector2 size, string value, int fontSize,
        Color color, TextAnchor alignment)
    {
        RectTransform rect = CreateRect(objectName, parent, anchorMin, anchorMax, pivot, anchoredPosition, size);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = GetUiFont();
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private Sprite CreateWhiteSprite()
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.name = "HUD White Pixel";
        texture.filterMode = FilterMode.Point;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
    }

    private Font GetUiFont()
    {
        if (uiFont == null)
        {
            uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 18);
            if (uiFont == null)
            {
                uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        return uiFont;
    }

    private Sprite CreatePotionSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "HUD Potion Icon";
        texture.filterMode = FilterMode.Point;
        texture.SetPixels(new Color[size * size]);

        Color outline = new Color(0.15f, 0.12f, 0.23f, 1f);
        Color bottle = new Color(0.85f, 0.15f, 0.35f, 1f);
        Color shine = new Color(1f, 0.68f, 0.77f, 1f);
        Color cork = new Color(0.98f, 0.72f, 0.28f, 1f);

        FillPixelRect(texture, 11, 28, 20, 31, outline);
        FillPixelRect(texture, 13, 29, 18, 30, cork);
        FillPixelRect(texture, 12, 21, 19, 28, outline);
        FillPixelRect(texture, 14, 22, 17, 27, bottle);

        int[] leftEdges = { 12, 10, 8, 7, 6, 6, 7, 8, 10, 12, 13, 13 };
        int[] rightEdges = { 19, 21, 23, 24, 25, 25, 24, 23, 21, 19, 18, 18 };
        for (int row = 0; row < leftEdges.Length; row++)
        {
            int y = 5 + row;
            FillPixelRect(texture, leftEdges[row], y, rightEdges[row], y, outline);
            FillPixelRect(texture, leftEdges[row] + 2, y, rightEdges[row] - 2, y, bottle);
        }

        FillPixelRect(texture, 10, 14, 12, 19, shine);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static void FillPixelRect(Texture2D texture, int xMin, int yMin, int xMax, int yMax, Color color)
    {
        for (int y = yMin; y <= yMax; y++)
        {
            for (int x = xMin; x <= xMax; x++)
            {
                texture.SetPixel(x, y, color);
            }
        }
    }
}
