using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class PlayerHudController : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.035f, 0.055f, 0.09f, 0.9f);
    private PlayerVitals vitals;
    private PlayerSkillController skills;
    private GameObject canvasObject;
    private Sprite whiteSprite;
    private Sprite potionSprite;
    private Font uiFont;

    private Image healthFill;
    private Text healthLabel;
    private Text potionCountLabel;
    private Text inventoryPageTitle;
    private Text inventoryPotionCountLabel;
    private GameObject inventoryPanel;
    private RectTransform inventoryCloseRect;
    private GameObject[] inventoryPages;
    private RectTransform[] inventoryTabRects;
    private Image[] inventoryTabImages;
    private Text[] inventoryTabLabels;
    private Text skillActivationToast;
    private float toastRemaining;

    private Image[] cooldownMasks;
    private Text[] cooldownLabels;
    private Text[] skillNameLabels;
    private Text[] skillKeyLabels;
    private Text[] inventorySkillNameLabels;
    private int[] lastDisplayedCooldown;
    private int lastHealth = -1;
    private int lastPotionCount = -1;
    private bool inventoryOpen;

    public bool BlocksGameplayInput { get; private set; }

    private void Awake()
    {
        cooldownMasks = new Image[3];
        cooldownLabels = new Text[3];
        skillNameLabels = new Text[3];
        skillKeyLabels = new Text[3];
        inventorySkillNameLabels = new Text[3];
        lastDisplayedCooldown = new[] { -1, -1, -1 };
        inventoryPages = new GameObject[4];
        inventoryTabRects = new RectTransform[4];
        inventoryTabImages = new Image[4];
        inventoryTabLabels = new Text[4];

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

        UpdateHealthAndPotion();
        UpdateSkillCooldowns();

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
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(620f, 108f));
        AddImage(panel.gameObject, PanelColor);

        CreateText("HealthTitle", panel, new Vector2(-48f, 34f), new Vector2(420f, 24f),
            "체력", 16, Color.white, TextAnchor.MiddleLeft);

        RectTransform barBackground = CreateRect("HealthBarBackground", panel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(-48f, -8f), new Vector2(420f, 28f));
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

        healthLabel = CreateText("HealthValue", barBackground, Vector2.zero, new Vector2(420f, 28f),
            "100 / 100", 15, Color.white, TextAnchor.MiddleCenter);

        RectTransform potionPanel = CreateRect("PotionPanel", panel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(238f, -8f), new Vector2(92f, 88f));
        AddImage(potionPanel.gameObject, new Color(0.09f, 0.12f, 0.17f, 1f));

        Image potionIcon = AddImage(CreateRect("PotionIcon", potionPanel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, 17f), new Vector2(34f, 40f)).gameObject, Color.white);
        potionIcon.sprite = potionSprite;
        potionIcon.preserveAspect = true;

        potionCountLabel = CreateText("PotionCount", potionPanel, new Vector2(0f, -22f), new Vector2(76f, 24f),
            "x3", 18, Color.white, TextAnchor.MiddleCenter);
        CreateText("PotionKey", potionPanel, new Vector2(0f, -39f), new Vector2(76f, 18f),
            "T", 12, new Color(0.72f, 0.79f, 0.88f), TextAnchor.MiddleCenter);
    }

    private void CreateSkillHud(Transform parent)
    {
        RectTransform panel = CreateRect("SkillPanel", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(1f, 0f), new Vector2(-28f, 34f), new Vector2(360f, 136f));
        AddImage(panel.gameObject, PanelColor);
        CreateText("SkillPanelTitle", panel, new Vector2(0f, 48f), new Vector2(300f, 24f),
            "장착 스킬", 15, Color.white, TextAnchor.MiddleCenter);

        for (int i = 0; i < cooldownMasks.Length; i++)
        {
            float x = -112f + i * 112f;
            RectTransform slot = CreateRect($"SkillSlot{i + 1}", panel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(x, 2f), new Vector2(78f, 78f));
            AddImage(slot.gameObject, new Color(0.25f, 0.34f, 0.44f, 1f));

            RectTransform iconRect = CreateRect("SkillIcon", slot, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));
            AddImage(iconRect.gameObject, new Color(0.035f, 0.055f, 0.09f, 1f));

            RectTransform maskRect = CreateRect("CooldownMask", iconRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            cooldownMasks[i] = AddImage(maskRect.gameObject, new Color(0f, 0f, 0f, 0.72f));
            cooldownMasks[i].type = Image.Type.Filled;
            cooldownMasks[i].fillMethod = Image.FillMethod.Vertical;
            cooldownMasks[i].fillOrigin = (int)Image.OriginVertical.Bottom;
            cooldownMasks[i].fillAmount = 0f;
            cooldownMasks[i].enabled = false;

            cooldownLabels[i] = CreateText("Cooldown", iconRect, Vector2.zero, new Vector2(66f, 66f),
                string.Empty, 17, Color.white, TextAnchor.MiddleCenter);
            cooldownLabels[i].gameObject.SetActive(false);

            skillNameLabels[i] = CreateText("SkillName", iconRect, Vector2.zero, new Vector2(62f, 62f),
                string.Empty, 13, Color.white, TextAnchor.MiddleCenter);
            skillNameLabels[i].gameObject.SetActive(false);
            skillKeyLabels[i] = CreateText("SkillKey", panel, new Vector2(x, -48f), new Vector2(78f, 18f),
                skills != null ? skills.GetKeyName(i) : string.Empty, 12,
                new Color(0.72f, 0.79f, 0.88f), TextAnchor.MiddleCenter);
        }
    }

    private void CreateInventoryPanel(Transform parent)
    {
        RectTransform overlay = CreateRect("InventoryOverlay", parent, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        AddImage(overlay.gameObject, new Color(0.008f, 0.016f, 0.028f, 0.78f));

        RectTransform panel = CreateRect("InventoryWindow", overlay, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 560f));
        AddImage(panel.gameObject, new Color(0.035f, 0.055f, 0.082f, 0.98f));

        RectTransform topAccent = CreateRect("TopAccent", panel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, 278f), new Vector2(960f, 4f));
        AddImage(topAccent.gameObject, new Color(0.16f, 0.78f, 0.9f, 1f));

        CreateText("InventoryEyebrow", panel, new Vector2(-400f, 250f), new Vector2(150f, 20f),
            "PLAYER MENU", 12, new Color(0.43f, 0.75f, 0.83f), TextAnchor.MiddleLeft);
        inventoryPageTitle = CreateText("InventoryTitle", panel, new Vector2(0f, 245f),
            new Vector2(420f, 42f), "보관함", 26, Color.white, TextAnchor.MiddleCenter);

        RectTransform closeButton = CreateRect("InventoryClose", panel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(438f, 245f), new Vector2(38f, 38f));
        AddImage(closeButton.gameObject, new Color(0.1f, 0.14f, 0.19f, 1f));
        CreateText("CloseGlyph", closeButton, Vector2.zero, new Vector2(38f, 38f),
            "×", 24, Color.white, TextAnchor.MiddleCenter);
        inventoryCloseRect = closeButton;

        inventoryPages[0] = CreateRect("InventoryPage", panel, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
        CreateInventoryContent(inventoryPages[0].transform);

        string[] emptyTabNames = { "스킬", "장비", "설정" };
        for (int i = 1; i < inventoryPages.Length; i++)
        {
            inventoryPages[i] = CreateRect($"EmptyPage{i}", panel, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            inventoryPages[i].SetActive(false);
        }

        CreateInventoryTabs(panel, emptyTabNames);
        inventoryPanel = overlay.gameObject;
        SetInventoryTab(0);
        inventoryPanel.SetActive(false);
    }

    private void CreateInventoryContent(Transform page)
    {
        RectTransform equipmentPanel = CreateRect("EquipmentPanel", page,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(-282f, -5f), new Vector2(360f, 400f));
        AddImage(equipmentPanel.gameObject, new Color(0.065f, 0.09f, 0.125f, 1f));
        CreateText("EquipmentHeading", equipmentPanel, new Vector2(0f, 168f), new Vector2(320f, 30f),
            "장착", 20, Color.white, TextAnchor.MiddleCenter);
        CreateText("EquippedSkillsHeading", equipmentPanel, new Vector2(0f, 130f), new Vector2(320f, 24f),
            "스킬 슬롯", 15, new Color(0.66f, 0.77f, 0.86f), TextAnchor.MiddleCenter);

        for (int i = 0; i < 3; i++)
        {
            RectTransform slot = CreateRect($"EquippedSkill{i + 1}", equipmentPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-106f + i * 106f, 65f), new Vector2(86f, 92f));
            AddImage(slot.gameObject, new Color(0.25f, 0.34f, 0.44f, 1f));

            RectTransform cell = CreateRect("SkillCell", slot, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 9f), new Vector2(-8f, -22f));
            AddImage(cell.gameObject, new Color(0.035f, 0.055f, 0.09f, 1f));
            inventorySkillNameLabels[i] = CreateText("SkillName", cell, Vector2.zero, new Vector2(66f, 62f),
                skills != null ? skills.GetSkillName(i) : string.Empty, 12,
                new Color(0.88f, 0.92f, 0.96f), TextAnchor.MiddleCenter);
            inventorySkillNameLabels[i].gameObject.SetActive(!string.IsNullOrEmpty(inventorySkillNameLabels[i].text));
            CreateText("SkillKey", slot, new Vector2(0f, -38f), new Vector2(82f, 16f),
                skills != null ? skills.GetKeyName(i) : string.Empty, 11,
                new Color(0.43f, 0.75f, 0.83f), TextAnchor.MiddleCenter);
        }

        CreateText("EquippedPotionHeading", equipmentPanel, new Vector2(0f, -28f), new Vector2(320f, 24f),
            "포션 슬롯", 15, new Color(0.66f, 0.77f, 0.86f), TextAnchor.MiddleCenter);
        RectTransform potionSlot = CreateRect("EquippedPotion", equipmentPanel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(-42f, -112f), new Vector2(76f, 76f));
        AddImage(potionSlot.gameObject, new Color(0.085f, 0.115f, 0.155f, 1f));
        Image potionIcon = AddImage(CreateRect("PotionIcon", potionSlot,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 46f)).gameObject, Color.white);
        potionIcon.sprite = potionSprite;
        potionIcon.preserveAspect = true;
        inventoryPotionCountLabel = CreateText("PotionCount", equipmentPanel, new Vector2(55f, -112f),
            new Vector2(100f, 28f), $"x{vitals.PotionCount}", 18, Color.white, TextAnchor.MiddleLeft);
        CreateText("PotionDescription", equipmentPanel, new Vector2(55f, -140f), new Vector2(120f, 24f),
            "회복 포션 · T", 12, new Color(0.66f, 0.77f, 0.86f), TextAnchor.MiddleLeft);

        RectTransform storagePanel = CreateRect("StoragePanel", page,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(218f, -5f), new Vector2(540f, 400f));
        AddImage(storagePanel.gameObject, new Color(0.065f, 0.09f, 0.125f, 1f));
        CreateText("StorageHeading", storagePanel, new Vector2(-140f, 168f), new Vector2(240f, 30f),
            "보관함", 20, Color.white, TextAnchor.MiddleLeft);
        CreateText("StorageCapacity", storagePanel, new Vector2(205f, 168f), new Vector2(100f, 24f),
            "24 슬롯", 12, new Color(0.56f, 0.66f, 0.76f), TextAnchor.MiddleRight);

        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 6; column++)
            {
                float x = -182.5f + column * 73f;
                float y = 116f - row * 77f;
                RectTransform cell = CreateRect($"EmptyStorageSlot_{row}_{column}", storagePanel,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(x, y),
                    new Vector2(66f, 66f));
                AddImage(cell.gameObject, new Color(0.2f, 0.27f, 0.34f, 1f));
                RectTransform inset = CreateRect("SlotInset", cell, Vector2.zero, Vector2.one,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f));
                AddImage(inset.gameObject, new Color(0.035f, 0.052f, 0.073f, 1f));
            }
        }
    }

    private void CreateInventoryTabs(Transform parent, string[] otherTabNames)
    {
        string[] names = { "보관함", otherTabNames[0], otherTabNames[1], otherTabNames[2] };
        for (int i = 0; i < inventoryTabRects.Length; i++)
        {
            RectTransform tab = CreateRect($"InventoryTab{i}", parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-240f + i * 160f, -246f), new Vector2(144f, 42f));
            inventoryTabImages[i] = AddImage(tab.gameObject, new Color(0.08f, 0.11f, 0.16f, 0.96f));
            inventoryTabRects[i] = tab;
            inventoryTabLabels[i] = CreateText("TabLabel", tab, Vector2.zero, new Vector2(144f, 42f),
                names[i], 15, new Color(0.67f, 0.74f, 0.83f), TextAnchor.MiddleCenter);
        }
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

        for (int i = 0; i < cooldownMasks.Length; i++)
        {
            float duration = skills.GetCooldownDuration(i);
            float remaining = skills.GetCooldownRemaining(i);
            bool coolingDown = remaining > 0f;
            cooldownMasks[i].fillAmount = duration > 0f ? remaining / duration : 0f;
            string skillName = skills.GetSkillName(i);
            skillNameLabels[i].text = skillName;
            skillNameLabels[i].gameObject.SetActive(!string.IsNullOrEmpty(skillName) && !coolingDown);
            inventorySkillNameLabels[i].text = skillName;
            inventorySkillNameLabels[i].gameObject.SetActive(!string.IsNullOrEmpty(skillName));
            skillKeyLabels[i].text = skills.GetKeyName(i);
            cooldownMasks[i].enabled = coolingDown && skills.HasEquippedSkill(i);

            int displayedSeconds = coolingDown ? Mathf.CeilToInt(remaining) : 0;
            if (lastDisplayedCooldown[i] != displayedSeconds)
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
        inventoryPanel.SetActive(open);
    }

    private void HandleInventoryClick(Vector2 screenPosition)
    {
        if (RectTransformUtility.RectangleContainsScreenPoint(inventoryCloseRect, screenPosition, null))
        {
            SetInventoryOpen(false);
            return;
        }

        for (int i = 0; i < inventoryTabRects.Length; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(inventoryTabRects[i], screenPosition, null))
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
            inventoryPages[i].SetActive(i == tabIndex);
            bool isSelected = i == tabIndex;
            inventoryTabImages[i].color = isSelected
                ? new Color(0.08f, 0.48f, 0.62f, 0.98f)
                : new Color(0.08f, 0.11f, 0.16f, 0.96f);
            inventoryTabLabels[i].color = isSelected
                ? Color.white
                : new Color(0.67f, 0.74f, 0.83f, 1f);
        }

        inventoryPageTitle.text = tabIndex switch
        {
            1 => "스킬",
            2 => "장비",
            3 => "설정",
            _ => "보관함"
        };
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
        return CreateText(objectName, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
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
