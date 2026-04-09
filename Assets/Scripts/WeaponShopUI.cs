using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Vampire;

public class WeaponShopUI : MonoBehaviour
{
    public static WeaponShopUI Instance { get; private set; }

    [SerializeField] private KeyCode toggleKey = KeyCode.G;

    private readonly struct WeaponOffer
    {
        public readonly PlayerAttack.WeaponTestMode mode;
        public readonly string title;
        public readonly string spriteName;
        public readonly KeyCode keyCode;
        public readonly int price;

        public WeaponOffer(PlayerAttack.WeaponTestMode mode, string title, string spriteName, KeyCode keyCode, int price)
        {
            this.mode = mode;
            this.title = title;
            this.spriteName = spriteName;
            this.keyCode = keyCode;
            this.price = price;
        }
    }

    private static readonly WeaponOffer[] weaponOffers =
    {
        new WeaponOffer(PlayerAttack.WeaponTestMode.Saber, "Saber", "Lightsaber", KeyCode.Alpha1, 10),
        new WeaponOffer(PlayerAttack.WeaponTestMode.Rifle, "Rifle", "MachineGun", KeyCode.Alpha2, 18),
        new WeaponOffer(PlayerAttack.WeaponTestMode.Gatling, "Gatling", "GatlingGun_Clear", KeyCode.Alpha3, 28),
        new WeaponOffer(PlayerAttack.WeaponTestMode.Knockback, "Knockback", "VS_ShurikenAlt", KeyCode.Alpha4, 20),
        new WeaponOffer(PlayerAttack.WeaponTestMode.Cannon, "Cannon", "Bazooka", KeyCode.Alpha5, 32),
        new WeaponOffer(PlayerAttack.WeaponTestMode.Shotgun, "Shotgun", "penzi", KeyCode.Alpha6, 24),
    };

    private readonly struct BuffPackOffer
    {
        public readonly string title;
        public readonly string description;
        public readonly int price;
        public readonly float damageMultiplier;
        public readonly float attackSpeedMultiplier;
        public readonly float projectileSpeedMultiplier;
        public readonly float rangeMultiplier;
        public readonly float cooldownMultiplier;

        public BuffPackOffer(string title, string description, int price, float damageMultiplier, float attackSpeedMultiplier, float projectileSpeedMultiplier, float rangeMultiplier, float cooldownMultiplier)
        {
            this.title = title;
            this.description = description;
            this.price = price;
            this.damageMultiplier = damageMultiplier;
            this.attackSpeedMultiplier = attackSpeedMultiplier;
            this.projectileSpeedMultiplier = projectileSpeedMultiplier;
            this.rangeMultiplier = rangeMultiplier;
            this.cooldownMultiplier = cooldownMultiplier;
        }
    }

    private readonly struct BuffPackTemplate
    {
        public readonly string title;
        public readonly int basePrice;
        public readonly float damageMultiplier;
        public readonly float attackSpeedMultiplier;
        public readonly float projectileSpeedMultiplier;
        public readonly float rangeMultiplier;
        public readonly float cooldownMultiplier;

        public BuffPackTemplate(string title, int basePrice, float damageMultiplier, float attackSpeedMultiplier, float projectileSpeedMultiplier, float rangeMultiplier, float cooldownMultiplier)
        {
            this.title = title;
            this.basePrice = basePrice;
            this.damageMultiplier = damageMultiplier;
            this.attackSpeedMultiplier = attackSpeedMultiplier;
            this.projectileSpeedMultiplier = projectileSpeedMultiplier;
            this.rangeMultiplier = rangeMultiplier;
            this.cooldownMultiplier = cooldownMultiplier;
        }
    }

    private enum BuffStat
    {
        Damage,
        AttackSpeed,
        ProjectileSpeed,
        Range,
        Cooldown,
    }

    private static readonly BuffPackTemplate[] buffPackTemplates =
    {
        new BuffPackTemplate("Overclock", 14, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Heavy Impact", 16, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Long Reach", 13, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Burst Tempo", 15, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Focused Fire", 17, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Reckless Power", 12, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Slow Fuse", 11, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Clean Sweep", 18, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Nimble Hands", 14, 1f, 1f, 1f, 1f, 1f),
        new BuffPackTemplate("Risky Load", 10, 1f, 1f, 1f, 1f, 1f),
    };

    private Canvas rootCanvas;
    private GameObject panel;
    private ScrollRect shopScrollRect;
    private RectTransform shopScrollContent;
    private bool isOpen;
    private readonly GameObject[] weaponCardObjects = new GameObject[weaponOffers.Length];
    private readonly Image[] weaponIcons = new Image[weaponOffers.Length];
    private readonly Text[] weaponTitles = new Text[weaponOffers.Length];
    private readonly Text[] weaponStates = new Text[weaponOffers.Length];
    private readonly Button[] weaponButtons = new Button[weaponOffers.Length];
    private readonly GameObject[] buffPackCardObjects = new GameObject[3];
    private readonly Text[] buffPackTitles = new Text[3];
    private readonly Text[] buffPackDescriptions = new Text[3];
    private readonly Text[] buffPackStates = new Text[3];
    private readonly Button[] buffPackButtons = new Button[3];
    private readonly bool[] buffPackPurchased = new bool[3];
    private BuffPackOffer[] currentBuffPacks = new BuffPackOffer[3];
    private const int buffPackRefreshCost = 12;
    private const int skillCooldownPackPrice = 8;
    private const int allWeaponsSkillPackPrice = 8;
    private const float allWeaponsSkillDurationSeconds = 10f;
    private const int expRequirementPackPrice = 18;
    private const int staminaRecoveryPackPrice = 8;
    private const float staminaRecoveryBoostMultiplier = 1.3f;
    private const int quickHealPrice = 2;
    private const int quickHealHealAmount = 50;
    private Button refreshBuffButton;
    private Text refreshBuffLabel;
    private Text buffSectionTitle;
    private GameObject healthPotionCardObject;
    private Text healthPotionTitle;
    private Text healthPotionDescription;
    private Text healthPotionState;
    private Button healthPotionButton;
    private GameObject quickHealCardObject;
    private Text quickHealTitle;
    private Text quickHealDescription;
    private Text quickHealState;
    private Button quickHealButton;
    private GameObject allWeaponsSkillCardObject;
    private Text allWeaponsSkillTitle;
    private Text allWeaponsSkillDescription;
    private Text allWeaponsSkillState;
    private Button allWeaponsSkillButton;
    private GameObject expRequirementSkillCardObject;
    private Text expRequirementSkillTitle;
    private Text expRequirementSkillDescription;
    private Text expRequirementSkillState;
    private Button expRequirementSkillButton;
    private GameObject staminaRecoverySkillCardObject;
    private Text staminaRecoverySkillTitle;
    private Text staminaRecoverySkillDescription;
    private Text staminaRecoverySkillState;
    private Button staminaRecoverySkillButton;
    private GameObject statsSummaryCardObject;
    private Text statsSummaryTitle;
    private Text statsSummaryBody;
    private GameObject healthPotionSectionRoot;
    private PlayerAttack playerAttack;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        GameObject canvasGo = GameObject.Find("WeaponShopCanvas");
        if (canvasGo != null)
        {
            Transform shopPanel = canvasGo.transform.Find("WeaponShopPanel");
            if (shopPanel != null)
                shopPanel.gameObject.SetActive(false);
            Transform strayGo = canvasGo.transform.Find("GameOverBackdrop");
            if (strayGo != null)
                Destroy(strayGo.gameObject);
        }

        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        EnsureUi();
        SetOpen(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            ToggleShop();

        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
            SetOpen(false);

        if (isOpen)
        {
            RefreshWeaponCards();
            RefreshBuffPackCards();
            RefreshHealthPotionCard();
            RefreshStatsSummary();
        }
    }

    public void EnsureUi()
    {
        if (rootCanvas == null)
        {
            GameObject canvasGo = GameObject.Find("WeaponShopCanvas");
            if (canvasGo == null)
            {
                canvasGo = new GameObject("WeaponShopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                DontDestroyOnLoad(canvasGo);
            }

            rootCanvas = canvasGo.GetComponent<Canvas>();
            if (rootCanvas == null)
                rootCanvas = canvasGo.AddComponent<Canvas>();

            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 6000;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GraphicRaycaster raycaster = canvasGo.GetComponent<GraphicRaycaster>();
            if (raycaster == null)
                canvasGo.AddComponent<GraphicRaycaster>();
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (panel != null)
        {
            if (shopScrollContent != null && shopScrollContent.Find("BuffPackSection") == null)
                BuildBuffPackSection(shopScrollContent != null ? shopScrollContent : panel.transform, font);
            if (shopScrollContent != null && shopScrollContent.Find("SkillPackSection") == null)
                BuildHealthPotionSection(shopScrollContent != null ? shopScrollContent : panel.transform, font);
            return;
        }

        panel = new GameObject("WeaponShopPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(rootCanvas.transform, false);

        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;

        Image dim = panel.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.78f);
        dim.raycastTarget = true;

        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        titleGo.transform.SetParent(panel.transform, false);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -28f);
        titleRt.sizeDelta = new Vector2(900f, 60f);

        Text title = titleGo.GetComponent<Text>();
        title.font = font;
        title.fontSize = 34;
        title.alignment = TextAnchor.MiddleCenter;
        title.color = Color.white;
        title.text = "Weapon Shop";

        GameObject hintGo = new GameObject("Hint", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        hintGo.transform.SetParent(panel.transform, false);
        RectTransform hintRt = hintGo.GetComponent<RectTransform>();
        hintRt.anchorMin = new Vector2(0.5f, 0f);
        hintRt.anchorMax = new Vector2(0.5f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.anchoredPosition = new Vector2(0f, 24f);
        hintRt.sizeDelta = new Vector2(900f, 42f);

        Text hint = hintGo.GetComponent<Text>();
        hint.font = font;
        hint.fontSize = 22;
        hint.alignment = TextAnchor.MiddleCenter;
        hint.color = new Color(1f, 0.92f, 0.78f, 1f);
        hint.text = "Press G or ESC to close the shop";

        BuildShopScrollContainer(panel.transform);

        Transform contentParent = shopScrollContent != null ? shopScrollContent : panel.transform;
        BuildWeaponGrid(contentParent, font);
        BuildBuffPackSection(contentParent, font);
        BuildHealthPotionSection(contentParent, font);
        BuildStatsSummarySection(contentParent, font);

        panel.SetActive(false);
        if (healthPotionSectionRoot != null)
            healthPotionSectionRoot.SetActive(false);
        panel.transform.SetAsLastSibling();
    }

    private void BuildStatsSummarySection(Transform parent, Font font)
    {
        if (statsSummaryCardObject != null)
            return;

        GameObject sectionGo = new GameObject("StatsSummarySection", typeof(RectTransform));
        sectionGo.transform.SetParent(parent, false);

        RectTransform sectionRt = sectionGo.GetComponent<RectTransform>();
        sectionRt.anchorMin = new Vector2(0.5f, 1f);
        sectionRt.anchorMax = new Vector2(0.5f, 1f);
        sectionRt.pivot = new Vector2(0.5f, 1f);
        sectionRt.anchoredPosition = new Vector2(0f, -1420f);
        sectionRt.sizeDelta = new Vector2(1120f, 180f);

        GameObject cardGo = new GameObject("StatsSummaryCard", typeof(RectTransform), typeof(Image));
        cardGo.transform.SetParent(sectionGo.transform, false);
        statsSummaryCardObject = cardGo;

        RectTransform cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = Vector2.zero;
        cardRt.anchorMax = Vector2.one;
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;

        Image cardBg = cardGo.GetComponent<Image>();
        cardBg.color = new Color(0.10f, 0.12f, 0.15f, 0.96f);

        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        titleGo.transform.SetParent(cardGo.transform, false);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -8f);
        titleRt.sizeDelta = new Vector2(-20f, 30f);

        statsSummaryTitle = titleGo.GetComponent<Text>();
        statsSummaryTitle.font = font;
        statsSummaryTitle.fontSize = 22;
        statsSummaryTitle.alignment = TextAnchor.MiddleLeft;
        statsSummaryTitle.color = new Color(0.95f, 0.92f, 0.70f, 1f);
        statsSummaryTitle.text = "Current Character Stats";

        GameObject bodyGo = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        bodyGo.transform.SetParent(cardGo.transform, false);
        RectTransform bodyRt = bodyGo.GetComponent<RectTransform>();
        bodyRt.anchorMin = new Vector2(0f, 0f);
        bodyRt.anchorMax = new Vector2(1f, 1f);
        bodyRt.offsetMin = new Vector2(10f, 8f);
        bodyRt.offsetMax = new Vector2(-10f, -42f);

        statsSummaryBody = bodyGo.GetComponent<Text>();
        statsSummaryBody.font = font;
        statsSummaryBody.fontSize = 17;
        statsSummaryBody.alignment = TextAnchor.UpperLeft;
        statsSummaryBody.color = new Color(0.94f, 0.97f, 1f, 1f);
        statsSummaryBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        statsSummaryBody.verticalOverflow = VerticalWrapMode.Overflow;
        statsSummaryBody.text = "Waiting for player...";

        RectTransform contentRt = parent as RectTransform;
        if (contentRt != null)
        {
            contentRt.sizeDelta = new Vector2(contentRt.sizeDelta.x, Mathf.Max(contentRt.sizeDelta.y, 1900f));
        }
    }

    private void RefreshStatsSummary()
    {
        if (statsSummaryBody == null)
            return;

        PlayerAttack attack = GetPlayerAttack();
        if (attack == null)
        {
            statsSummaryBody.text = "Waiting for player...";
            return;
        }

        float damage = attack.GetDamageMultiplierValue();
        float attackSpeed = attack.GetAttackSpeedMultiplierValue();
        float projectileSpeed = attack.GetProjectileSpeedMultiplierValue();
        float range = attack.GetRangeMultiplierValue();
        float cooldown = attack.GetCooldownMultiplierValue();

        string damageLabel = FormatMultiplierPercent(damage);
        string attackSpeedLabel = FormatMultiplierPercent(attackSpeed);
        string projectileSpeedLabel = FormatMultiplierPercent(projectileSpeed);
        string rangeLabel = FormatMultiplierPercent(range);
        string cooldownLabel = FormatMultiplierPercent(cooldown, true);

        float saberCd = attack.GetEffectiveWeaponCooldownSeconds(PlayerAttack.WeaponTestMode.Saber);
        float rifleCd = attack.GetEffectiveWeaponCooldownSeconds(PlayerAttack.WeaponTestMode.Rifle);
        float cannonCd = attack.GetEffectiveWeaponCooldownSeconds(PlayerAttack.WeaponTestMode.Cannon);
        float shotgunCd = attack.GetEffectiveWeaponCooldownSeconds(PlayerAttack.WeaponTestMode.Shotgun);

        statsSummaryBody.text =
            "Damage: " + damageLabel + "\n" +
            "Attack Speed: " + attackSpeedLabel + "\n" +
            "Projectile Speed: " + projectileSpeedLabel + "\n" +
            "Range: " + rangeLabel + "\n" +
            "Cooldown: " + cooldownLabel + "\n" +
            "Current CD (Saber/Rifle/Cannon/Shotgun): " +
            saberCd.ToString("0.00") + "s / " +
            rifleCd.ToString("0.00") + "s / " +
            cannonCd.ToString("0.00") + "s / " +
            shotgunCd.ToString("0.00") + "s";
    }

    private static string FormatMultiplierPercent(float multiplier, bool cooldownSemantics = false)
    {
        int pct = Mathf.RoundToInt((multiplier - 1f) * 100f);
        if (cooldownSemantics)
        {
            if (pct == 0)
                return "Base";
            if (pct < 0)
                return ("-" + Mathf.Abs(pct).ToString() + "% (faster)");
            return ("+" + pct.ToString() + "% (slower)");
        }

        if (pct == 0)
            return "Base";
        return (pct > 0 ? "+" : string.Empty) + pct.ToString() + "%";
    }

    private void BuildShopScrollContainer(Transform parent)
    {
        GameObject scrollGo = new GameObject("ShopScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollGo.transform.SetParent(parent, false);

        RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
        scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
        scrollRt.pivot = new Vector2(0.5f, 0.5f);
        scrollRt.anchoredPosition = new Vector2(0f, -6f);
        scrollRt.sizeDelta = new Vector2(1260f, 860f);

        Image bg = scrollGo.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.06f);
        bg.raycastTarget = true;

        GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewportGo.transform.SetParent(scrollGo.transform, false);

        RectTransform viewportRt = viewportGo.GetComponent<RectTransform>();
        viewportRt.anchorMin = Vector2.zero;
        viewportRt.anchorMax = Vector2.one;
        viewportRt.offsetMin = new Vector2(12f, 12f);
        viewportRt.offsetMax = new Vector2(-12f, -12f);

        Image viewportImage = viewportGo.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        viewportImage.raycastTarget = true;

        GameObject contentGo = new GameObject("Content", typeof(RectTransform));
        contentGo.transform.SetParent(viewportGo.transform, false);

        RectTransform contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 1900f);

        shopScrollRect = scrollGo.GetComponent<ScrollRect>();
        shopScrollRect.viewport = viewportRt;
        shopScrollRect.content = contentRt;
        shopScrollRect.horizontal = false;
        shopScrollRect.vertical = true;
        shopScrollRect.movementType = ScrollRect.MovementType.Elastic;
        shopScrollRect.scrollSensitivity = 48f;
        shopScrollRect.verticalNormalizedPosition = 1f;

        shopScrollContent = contentRt;
    }

    private void BuildWeaponGrid(Transform parent, Font font)
    {
        GameObject gridGo = new GameObject("WeaponGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGo.transform.SetParent(parent, false);

        RectTransform gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.anchorMin = new Vector2(0.5f, 1f);
        gridRt.anchorMax = new Vector2(0.5f, 1f);
        gridRt.pivot = new Vector2(0.5f, 1f);
        gridRt.anchoredPosition = new Vector2(0f, -20f);
        gridRt.sizeDelta = new Vector2(1120f, 372f);

        GridLayoutGroup grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(340f, 172f);
        grid.spacing = new Vector2(18f, 14f);
        grid.padding = new RectOffset(20, 20, 20, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < weaponOffers.Length; i++)
        {
            WeaponOffer offer = weaponOffers[i];
            GameObject card = new GameObject("WeaponCard_" + offer.title, typeof(RectTransform), typeof(Image), typeof(Button));
            card.transform.SetParent(gridGo.transform, false);
            weaponCardObjects[i] = card;

            Image cardBg = card.GetComponent<Image>();
            cardBg.color = new Color(0.16f, 0.16f, 0.22f, 0.95f);
            Button button = card.GetComponent<Button>();
            weaponButtons[i] = button;
            int index = i;
            button.onClick.AddListener(() => TryBuyWeapon(index));

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(card.transform, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.08f, 0.18f);
            iconRt.anchorMax = new Vector2(0.42f, 0.9f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            weaponIcons[i] = iconGo.GetComponent<Image>();
            weaponIcons[i].preserveAspect = true;

            GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            titleGo.transform.SetParent(card.transform, false);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.46f, 0.6f);
            titleRt.anchorMax = new Vector2(0.97f, 0.93f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            weaponTitles[i] = titleGo.GetComponent<Text>();
            weaponTitles[i].font = font;
            weaponTitles[i].fontSize = 22;
            weaponTitles[i].alignment = TextAnchor.MiddleLeft;
            weaponTitles[i].color = Color.white;

            GameObject stateGo = new GameObject("State", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            stateGo.transform.SetParent(card.transform, false);
            RectTransform stateRt = stateGo.GetComponent<RectTransform>();
            stateRt.anchorMin = new Vector2(0.46f, 0.12f);
            stateRt.anchorMax = new Vector2(0.97f, 0.58f);
            stateRt.offsetMin = Vector2.zero;
            stateRt.offsetMax = Vector2.zero;
            weaponStates[i] = stateGo.GetComponent<Text>();
            weaponStates[i].font = font;
            weaponStates[i].fontSize = 18;
            weaponStates[i].alignment = TextAnchor.UpperLeft;
            weaponStates[i].color = new Color(1f, 0.88f, 0.5f, 1f);

            Image icon = weaponIcons[i];
            if (icon != null)
                icon.sprite = LoadWeaponSprite(offer.spriteName);
        }
    }

    private void BuildBuffPackSection(Transform parent, Font font)
    {
        GameObject sectionGo = new GameObject("BuffPackSection", typeof(RectTransform));
        sectionGo.transform.SetParent(parent, false);

        RectTransform sectionRt = sectionGo.GetComponent<RectTransform>();
        sectionRt.anchorMin = new Vector2(0.5f, 1f);
        sectionRt.anchorMax = new Vector2(0.5f, 1f);
        sectionRt.pivot = new Vector2(0.5f, 1f);
        sectionRt.anchoredPosition = new Vector2(0f, -950f);
        sectionRt.sizeDelta = new Vector2(1120f, 380f);

        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        titleGo.transform.SetParent(sectionGo.transform, false);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -44f);
        titleRt.sizeDelta = new Vector2(500f, 42f);

        buffSectionTitle = titleGo.GetComponent<Text>();
        buffSectionTitle.font = font;
        buffSectionTitle.fontSize = 26;
        buffSectionTitle.alignment = TextAnchor.MiddleCenter;
        buffSectionTitle.color = new Color(1f, 0.9f, 0.65f, 1f);
        buffSectionTitle.text = "Buff Packs";

        GameObject gridGo = new GameObject("BuffPackGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGo.transform.SetParent(sectionGo.transform, false);

        RectTransform gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.anchorMin = new Vector2(0.5f, 0.50f);
        gridRt.anchorMax = new Vector2(0.5f, 0.50f);
        gridRt.pivot = new Vector2(0.5f, 0.5f);
        gridRt.anchoredPosition = Vector2.zero;
        gridRt.sizeDelta = new Vector2(1120f, 198f);

        GridLayoutGroup grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(360f, 176f);
        grid.spacing = new Vector2(18f, 0f);
        grid.padding = new RectOffset(20, 20, 0, 0);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < buffPackCardObjects.Length; i++)
        {
            GameObject card = new GameObject("BuffPackCard_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            card.transform.SetParent(gridGo.transform, false);
            buffPackCardObjects[i] = card;

            Image cardBg = card.GetComponent<Image>();
            cardBg.color = new Color(0.13f, 0.18f, 0.24f, 0.96f);

            Button button = card.GetComponent<Button>();
            buffPackButtons[i] = button;
            int index = i;
            button.onClick.AddListener(() => TryBuyBuffPack(index));

            GameObject packTitleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            packTitleGo.transform.SetParent(card.transform, false);
            RectTransform packTitleRt = packTitleGo.GetComponent<RectTransform>();
            packTitleRt.anchorMin = new Vector2(0.05f, 0.76f);
            packTitleRt.anchorMax = new Vector2(0.95f, 0.97f);
            packTitleRt.offsetMin = Vector2.zero;
            packTitleRt.offsetMax = Vector2.zero;
            buffPackTitles[i] = packTitleGo.GetComponent<Text>();
            buffPackTitles[i].font = font;
            buffPackTitles[i].fontSize = 20;
            buffPackTitles[i].alignment = TextAnchor.MiddleLeft;
            buffPackTitles[i].color = Color.white;

            GameObject descGo = new GameObject("Description", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            descGo.transform.SetParent(card.transform, false);
            RectTransform descRt = descGo.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.05f, 0.10f);
            descRt.anchorMax = new Vector2(0.95f, 0.72f);
            descRt.offsetMin = Vector2.zero;
            descRt.offsetMax = Vector2.zero;
            buffPackDescriptions[i] = descGo.GetComponent<Text>();
            buffPackDescriptions[i].font = font;
            buffPackDescriptions[i].fontSize = 15;
            buffPackDescriptions[i].alignment = TextAnchor.UpperLeft;
            buffPackDescriptions[i].color = new Color(0.93f, 0.95f, 1f, 1f);
            buffPackDescriptions[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            buffPackDescriptions[i].verticalOverflow = VerticalWrapMode.Truncate;

            GameObject stateGo = new GameObject("State", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            stateGo.transform.SetParent(card.transform, false);
            RectTransform stateRt = stateGo.GetComponent<RectTransform>();
            stateRt.anchorMin = new Vector2(0.05f, 0.02f);
            stateRt.anchorMax = new Vector2(0.95f, 0.16f);
            stateRt.offsetMin = Vector2.zero;
            stateRt.offsetMax = Vector2.zero;
            buffPackStates[i] = stateGo.GetComponent<Text>();
            buffPackStates[i].font = font;
            buffPackStates[i].fontSize = 15;
            buffPackStates[i].alignment = TextAnchor.LowerLeft;
            buffPackStates[i].color = new Color(1f, 0.88f, 0.56f, 1f);
        }

        GameObject refreshGo = new GameObject("RefreshButton", typeof(RectTransform), typeof(Image), typeof(Button));
        refreshGo.transform.SetParent(sectionGo.transform, false);
        RectTransform refreshRt = refreshGo.GetComponent<RectTransform>();
        refreshRt.anchorMin = new Vector2(0.5f, 0f);
        refreshRt.anchorMax = new Vector2(0.5f, 0f);
        refreshRt.pivot = new Vector2(0.5f, 0f);
        refreshRt.anchoredPosition = new Vector2(0f, 18f);
        refreshRt.sizeDelta = new Vector2(280f, 44f);

        Image refreshImage = refreshGo.GetComponent<Image>();
        refreshImage.color = new Color(0.36f, 0.22f, 0.08f, 0.98f);

        Button refreshButton = refreshGo.GetComponent<Button>();
        refreshButton.onClick.AddListener(TryRefreshBuffPacks);
        refreshBuffButton = refreshButton;

        GameObject refreshLabelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        refreshLabelGo.transform.SetParent(refreshGo.transform, false);
        RectTransform refreshLabelRt = refreshLabelGo.GetComponent<RectTransform>();
        refreshLabelRt.anchorMin = Vector2.zero;
        refreshLabelRt.anchorMax = Vector2.one;
        refreshLabelRt.offsetMin = Vector2.zero;
        refreshLabelRt.offsetMax = Vector2.zero;
        refreshBuffLabel = refreshLabelGo.GetComponent<Text>();
        refreshBuffLabel.font = font;
        refreshBuffLabel.fontSize = 18;
        refreshBuffLabel.alignment = TextAnchor.MiddleCenter;
        refreshBuffLabel.color = Color.white;

        GenerateBuffPackOffers();
    }

    private void BuildHealthPotionSection(Transform parent, Font font)
    {
        if (healthPotionSectionRoot != null)
            return;

        Transform stale = parent.Find("SkillPackSection");
        if (stale != null)
            Destroy(stale.gameObject);

        GameObject sectionGo = new GameObject("SkillPackSection", typeof(RectTransform));
        sectionGo.transform.SetParent(parent, false);
        healthPotionSectionRoot = sectionGo;

        RectTransform sectionRt = sectionGo.GetComponent<RectTransform>();
        sectionRt.anchorMin = new Vector2(0.5f, 1f);
        sectionRt.anchorMax = new Vector2(0.5f, 1f);
        sectionRt.pivot = new Vector2(0.5f, 1f);
        sectionRt.anchoredPosition = new Vector2(0f, -430f);
        sectionRt.sizeDelta = new Vector2(1120f, 500f);

        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        titleGo.transform.SetParent(sectionGo.transform, false);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -26f);
        titleRt.sizeDelta = new Vector2(500f, 42f);
        Text title = titleGo.GetComponent<Text>();
        title.font = font;
        title.fontSize = 26;
        title.alignment = TextAnchor.MiddleCenter;
        title.color = new Color(0.84f, 1f, 0.84f, 1f);
        title.text = "Skill Packs";

        GameObject gridGo = new GameObject("SkillPackGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGo.transform.SetParent(sectionGo.transform, false);
        RectTransform gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.anchorMin = new Vector2(0.5f, 0.46f);
        gridRt.anchorMax = new Vector2(0.5f, 0.46f);
        gridRt.pivot = new Vector2(0.5f, 0.5f);
        gridRt.anchoredPosition = Vector2.zero;
        gridRt.sizeDelta = new Vector2(1120f, 254f);

        GridLayoutGroup grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(546f, 118f);
        grid.spacing = new Vector2(16f, 16f);
        grid.padding = new RectOffset(6, 6, 0, 0);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;

        CreateHealCard(
            gridGo.transform,
            font,
            "CooldownTuningCard",
            "Cooldown Tuning",
            out healthPotionCardObject,
            out healthPotionTitle,
            out healthPotionDescription,
            out healthPotionState,
            out healthPotionButton,
            TryBuySkillCooldownReduction);

        CreateHealCard(
            gridGo.transform,
            font,
            "QuickHealCard",
            "Quick Heal",
            out quickHealCardObject,
            out quickHealTitle,
            out quickHealDescription,
            out quickHealState,
            out quickHealButton,
            TryBuyQuickHeal);

        CreateHealCard(
            gridGo.transform,
            font,
            "AllWeaponsSkillCard",
            "Arsenal Overdrive",
            out allWeaponsSkillCardObject,
            out allWeaponsSkillTitle,
            out allWeaponsSkillDescription,
            out allWeaponsSkillState,
            out allWeaponsSkillButton,
            TryBuyAllWeaponsSkill);

        CreateHealCard(
            gridGo.transform,
            font,
            "GrowthBoosterCard",
            "Growth Booster",
            out expRequirementSkillCardObject,
            out expRequirementSkillTitle,
            out expRequirementSkillDescription,
            out expRequirementSkillState,
            out expRequirementSkillButton,
            TryBuyExpRequirementReduction);

        CreateHealCard(
            gridGo.transform,
            font,
            "StaminaRecoveryCard",
            "Stamina Surge",
            out staminaRecoverySkillCardObject,
            out staminaRecoverySkillTitle,
            out staminaRecoverySkillDescription,
            out staminaRecoverySkillState,
            out staminaRecoverySkillButton,
            TryBuyStaminaRecoveryBoost);

        RefreshHealthPotionCard();
    }

    private static void CreateHealCard(
        Transform parent,
        Font font,
        string objectName,
        string titleText,
        out GameObject cardObject,
        out Text title,
        out Text description,
        out Text state,
        out Button button,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject card = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        card.transform.SetParent(parent, false);
        cardObject = card;

        Image cardBg = card.GetComponent<Image>();
        cardBg.color = new Color(0.22f, 0.14f, 0.16f, 0.98f);

        button = card.GetComponent<Button>();
        if (onClick != null)
            button.onClick.AddListener(onClick);

        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        titleGo.transform.SetParent(card.transform, false);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.03f, 0.64f);
        titleRt.anchorMax = new Vector2(0.60f, 0.96f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;
        title = titleGo.GetComponent<Text>();
        title.font = font;
        title.fontSize = 22;
        title.alignment = TextAnchor.MiddleLeft;
        title.color = Color.white;
        title.text = titleText;

        GameObject descGo = new GameObject("Description", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        descGo.transform.SetParent(card.transform, false);
        RectTransform descRt = descGo.GetComponent<RectTransform>();
        descRt.anchorMin = new Vector2(0.03f, 0.16f);
        descRt.anchorMax = new Vector2(0.78f, 0.62f);
        descRt.offsetMin = Vector2.zero;
        descRt.offsetMax = Vector2.zero;
        description = descGo.GetComponent<Text>();
        description.font = font;
        description.fontSize = 18;
        description.alignment = TextAnchor.UpperLeft;
        description.color = new Color(0.96f, 0.9f, 0.9f, 1f);
        description.horizontalOverflow = HorizontalWrapMode.Wrap;
        description.verticalOverflow = VerticalWrapMode.Truncate;

        GameObject stateGo = new GameObject("State", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        stateGo.transform.SetParent(card.transform, false);
        RectTransform stateRt = stateGo.GetComponent<RectTransform>();
        stateRt.anchorMin = new Vector2(0.80f, 0.16f);
        stateRt.anchorMax = new Vector2(0.98f, 0.88f);
        stateRt.offsetMin = Vector2.zero;
        stateRt.offsetMax = Vector2.zero;
        state = stateGo.GetComponent<Text>();
        state.font = font;
        state.fontSize = 18;
        state.alignment = TextAnchor.MiddleRight;
        state.color = new Color(1f, 0.88f, 0.56f, 1f);
    }

    private static Sprite LoadWeaponSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName))
            return null;

        Sprite sprite = Resources.Load<Sprite>(spriteName);
        if (sprite != null)
            return sprite;

        return Resources.Load<Sprite>("Weapons/" + spriteName);
    }

    private void GenerateBuffPackOffers()
    {
        List<int> availableIndices = new List<int>(buffPackTemplates.Length);
        for (int i = 0; i < buffPackTemplates.Length; i++)
            availableIndices.Add(i);

        for (int i = 0; i < currentBuffPacks.Length; i++)
        {
            if (availableIndices.Count == 0)
                availableIndices.AddRange(new[] { 0, 1, 2 });

            int choiceIndex = Random.Range(0, availableIndices.Count);
            int templateIndex = availableIndices[choiceIndex];
            availableIndices.RemoveAt(choiceIndex);

            BuffPackTemplate baseTemplate = buffPackTemplates[templateIndex];
            BuffPackTemplate template = BuildBalancedTemplate(baseTemplate.title, baseTemplate.basePrice);
            int price = Mathf.Max(1, template.basePrice + Random.Range(-2, 5));
            currentBuffPacks[i] = new BuffPackOffer(
                template.title,
                BuildBuffPackDescription(template),
                price,
                template.damageMultiplier,
                template.attackSpeedMultiplier,
                template.projectileSpeedMultiplier,
                template.rangeMultiplier,
                template.cooldownMultiplier);
            buffPackPurchased[i] = false;
        }

        RefreshBuffPackCards();
    }

    private static BuffPackTemplate BuildBalancedTemplate(string title, int basePrice)
    {
        float damage = 1f;
        float attackSpeed = 1f;
        float projectileSpeed = 1f;
        float range = 1f;
        float cooldown = 1f;

        BuffStat[] stats =
        {
            BuffStat.Damage,
            BuffStat.AttackSpeed,
            BuffStat.ProjectileSpeed,
            BuffStat.Range,
            BuffStat.Cooldown,
        };

        ShuffleStats(stats);

        for (int i = 0; i < stats.Length; i++)
        {
            bool positive = i < 3; // Always 3 positive + 2 negative.
            float value = RollBalancedMultiplier(stats[i], positive);
            switch (stats[i])
            {
                case BuffStat.Damage:
                    damage = value;
                    break;
                case BuffStat.AttackSpeed:
                    attackSpeed = value;
                    break;
                case BuffStat.ProjectileSpeed:
                    projectileSpeed = value;
                    break;
                case BuffStat.Range:
                    range = value;
                    break;
                case BuffStat.Cooldown:
                    cooldown = value;
                    break;
            }
        }

        return new BuffPackTemplate(title, basePrice, damage, attackSpeed, projectileSpeed, range, cooldown);
    }

    private static void ShuffleStats(BuffStat[] stats)
    {
        for (int i = 0; i < stats.Length - 1; i++)
        {
            int swapIndex = Random.Range(i, stats.Length);
            BuffStat tmp = stats[i];
            stats[i] = stats[swapIndex];
            stats[swapIndex] = tmp;
        }
    }

    private static float RollBalancedMultiplier(BuffStat stat, bool positive)
    {
        // Positive effects are intentionally much stronger than negatives.
        if (stat == BuffStat.Cooldown)
        {
            if (positive)
                return 1f - Random.Range(0.28f, 0.50f); // -28% ~ -50% cooldown (very strong)
            return 1f + Random.Range(0.04f, 0.10f);     // +4% ~ +10% cooldown (mild penalty)
        }

        if (positive)
            return 1f + Random.Range(0.28f, 0.50f);     // +28% ~ +50% buff
        return 1f - Random.Range(0.04f, 0.10f);         // -4% ~ -10% debuff
    }

    private static string BuildBuffPackDescription(BuffPackTemplate template)
    {
        List<string> lines = new List<string>(4);
        lines.Add("All weapons");
        AppendModifierLine(lines, "Damage", template.damageMultiplier);
        AppendModifierLine(lines, "Attack Speed", template.attackSpeedMultiplier);
        AppendModifierLine(lines, "Projectile Speed", template.projectileSpeedMultiplier);
        AppendModifierLine(lines, "Range", template.rangeMultiplier);
        AppendModifierLine(lines, "Cooldown", template.cooldownMultiplier);
        return string.Join("\n", lines.ToArray());
    }

    private static void AppendModifierLine(List<string> lines, string label, float multiplier)
    {
        if (Mathf.Abs(multiplier - 1f) < 0.01f)
            return;

        int delta = Mathf.RoundToInt((multiplier - 1f) * 100f);
        string sign = delta >= 0 ? "+" : string.Empty;
        lines.Add(label + " " + sign + delta + "%");
    }

    private void RefreshBuffPackCards()
    {
        PlayerAttack attack = GetPlayerAttack();
        CoinWallet wallet = CoinWallet.Instance;
        for (int i = 0; i < currentBuffPacks.Length; i++)
        {
            BuffPackOffer offer = currentBuffPacks[i];
            bool purchased = buffPackPurchased[i];
            bool canAfford = wallet != null && wallet.Coins >= offer.price;
            bool interactable = attack != null && wallet != null && !purchased && canAfford;

            if (buffPackTitles[i] != null)
                buffPackTitles[i].text = offer.title;
            if (buffPackDescriptions[i] != null)
                buffPackDescriptions[i].text = offer.description;
            if (buffPackStates[i] != null)
                buffPackStates[i].text = purchased ? "Sold Out" : "Buy " + offer.price + " Coins";
            if (buffPackButtons[i] != null)
                buffPackButtons[i].interactable = interactable;
            if (buffPackCardObjects[i] != null)
                buffPackCardObjects[i].GetComponent<Image>().color = purchased
                    ? new Color(0.20f, 0.20f, 0.20f, 0.95f)
                    : (canAfford ? new Color(0.13f, 0.18f, 0.24f, 0.96f) : new Color(0.10f, 0.12f, 0.16f, 0.96f));
        }

        if (refreshBuffLabel != null)
            refreshBuffLabel.text = "Refresh Packs (" + buffPackRefreshCost + " Coins)";

        if (refreshBuffButton != null)
            refreshBuffButton.interactable = wallet != null && wallet.Coins >= buffPackRefreshCost;
    }

    private void RefreshHealthPotionCard()
    {
        CoinWallet wallet = CoinWallet.Instance;
        PlayerHealth playerHealth = GetPlayerHealth();
        PlayerAttack attack = GetPlayerAttack();
        PlayerMovement playerMovement = GetPlayerMovement();
        PlayerStealthController stealthController = GetPlayerStealthController();

        int cooldownUpgradeCount = PlayerSkillCooldownTuning.UpgradeCount;
        int cooldownUpgradeMax = PlayerSkillCooldownTuning.UpgradeMaxCount;
        float skillCooldownSeconds = PlayerSkillCooldownTuning.CurrentCooldownSeconds;
        bool hasAnySkillController = playerMovement != null || stealthController != null;
        bool canUpgradeCooldown = hasAnySkillController && cooldownUpgradeCount < cooldownUpgradeMax;
        bool canAffordCooldownUpgrade = wallet != null && wallet.Coins >= skillCooldownPackPrice;
        bool cooldownUpgradeInteractable = canUpgradeCooldown && canAffordCooldownUpgrade;

        if (healthPotionButton != null)
            healthPotionButton.interactable = cooldownUpgradeInteractable;

        if (healthPotionCardObject != null)
            healthPotionCardObject.GetComponent<Image>().color = canUpgradeCooldown
                ? (canAffordCooldownUpgrade ? new Color(0.22f, 0.14f, 0.16f, 0.98f) : new Color(0.14f, 0.10f, 0.10f, 0.96f))
                : new Color(0.18f, 0.18f, 0.18f, 0.95f);

        if (healthPotionTitle != null)
            healthPotionTitle.text = "Cooldown Tuning";
        if (healthPotionDescription != null)
            healthPotionDescription.text = "Reduce E/R Cooldown -5s  |  Price 8 Coins";
        if (healthPotionState != null)
        {
            if (!hasAnySkillController)
                healthPotionState.text = "No Player";
            else if (!canUpgradeCooldown)
                healthPotionState.text = "Max  " + skillCooldownSeconds.ToString("0") + "s";
            else
                healthPotionState.text = "Lv." + cooldownUpgradeCount + "/" + cooldownUpgradeMax + "  " + skillCooldownSeconds.ToString("0") + "s";
        }

        bool quickCanAfford = wallet != null && wallet.Coins >= quickHealPrice;
        bool quickInteractable = wallet != null && playerHealth != null && quickCanAfford;

        if (quickHealButton != null)
            quickHealButton.interactable = quickInteractable;

        if (quickHealCardObject != null)
            quickHealCardObject.GetComponent<Image>().color = quickCanAfford
                ? new Color(0.17f, 0.2f, 0.14f, 0.98f)
                : new Color(0.11f, 0.13f, 0.10f, 0.96f);

        if (quickHealTitle != null)
            quickHealTitle.text = "Quick Heal";
        if (quickHealDescription != null)
            quickHealDescription.text = "Heal 50 HP  |  Price 2 Coins";
        if (quickHealState != null)
            quickHealState.text = playerHealth == null ? "No Player" : "Ready";

        float skillRemainingCooldown = attack != null ? attack.GetAllWeaponsSkillRemainingCooldown() : 0f;
        float skillRemainingDuration = attack != null ? attack.GetAllWeaponsSkillRemainingDuration() : 0f;
        bool allWeaponsActive = attack != null && attack.IsAllWeaponsSkillActive();
        bool allWeaponsReady = attack != null && !allWeaponsActive && skillRemainingCooldown <= 0.01f;
        bool canAffordAllWeapons = wallet != null && wallet.Coins >= allWeaponsSkillPackPrice;
        bool allWeaponsInteractable = allWeaponsReady && canAffordAllWeapons;

        if (allWeaponsSkillButton != null)
            allWeaponsSkillButton.interactable = allWeaponsInteractable;

        if (allWeaponsSkillCardObject != null)
            allWeaponsSkillCardObject.GetComponent<Image>().color = allWeaponsActive
                ? new Color(0.18f, 0.28f, 0.18f, 0.98f)
                : (canAffordAllWeapons ? new Color(0.14f, 0.20f, 0.24f, 0.98f) : new Color(0.10f, 0.12f, 0.15f, 0.96f));

        if (allWeaponsSkillTitle != null)
            allWeaponsSkillTitle.text = "Arsenal Overdrive";
        if (allWeaponsSkillDescription != null)
            allWeaponsSkillDescription.text = "Use all owned weapons for 10s  |  Price 8 Coins";
        if (allWeaponsSkillState != null)
        {
            if (attack == null)
                allWeaponsSkillState.text = "No Player";
            else if (allWeaponsActive)
                allWeaponsSkillState.text = "Active " + Mathf.CeilToInt(skillRemainingDuration) + "s";
            else if (skillRemainingCooldown > 0.01f)
                allWeaponsSkillState.text = "CD " + Mathf.CeilToInt(skillRemainingCooldown) + "s";
            else
                allWeaponsSkillState.text = "Ready";
        }

        int expReductionCount = DropCounterBoard.ExpPerLevelReductionPurchases;
        int expReductionMax = DropCounterBoard.MaxExpPerLevelReductionPurchasesCount;
        int expPerLevel = DropCounterBoard.CurrentExpPerPlayerLevel;
        bool canReduceExpRequirement = expReductionCount < expReductionMax;
        bool canAffordExpRequirement = wallet != null && wallet.Coins >= expRequirementPackPrice;
        bool expRequirementInteractable = canReduceExpRequirement && canAffordExpRequirement;

        if (expRequirementSkillButton != null)
            expRequirementSkillButton.interactable = expRequirementInteractable;

        if (expRequirementSkillCardObject != null)
            expRequirementSkillCardObject.GetComponent<Image>().color = canReduceExpRequirement
                ? (canAffordExpRequirement ? new Color(0.16f, 0.20f, 0.12f, 0.98f) : new Color(0.11f, 0.13f, 0.10f, 0.96f))
                : new Color(0.18f, 0.18f, 0.18f, 0.95f);

        if (expRequirementSkillTitle != null)
            expRequirementSkillTitle.text = "Growth Booster";
        if (expRequirementSkillDescription != null)
            expRequirementSkillDescription.text = "Level EXP -5  |  Price 18 Coins";
        if (expRequirementSkillState != null)
        {
            if (!canReduceExpRequirement)
                expRequirementSkillState.text = "Max  " + expPerLevel + " EXP";
            else
                expRequirementSkillState.text = "Lv." + expReductionCount + "/" + expReductionMax + "  " + expPerLevel + " EXP";
        }

        int staminaUpgradeCount = playerMovement != null ? playerMovement.GetStaminaRecoveryUpgradeCount() : 0;
        int staminaUpgradeMax = playerMovement != null ? playerMovement.GetStaminaRecoveryUpgradeMaxCount() : 3;
        float staminaRecoveryPct = playerMovement != null ? playerMovement.GetStaminaRecoveryMultiplier() * 100f : 100f;
        bool canUpgradeStaminaRecovery = playerMovement != null && staminaUpgradeCount < staminaUpgradeMax;
        bool canAffordStaminaRecovery = wallet != null && wallet.Coins >= staminaRecoveryPackPrice;
        bool staminaRecoveryInteractable = canUpgradeStaminaRecovery && canAffordStaminaRecovery;

        if (staminaRecoverySkillButton != null)
            staminaRecoverySkillButton.interactable = staminaRecoveryInteractable;

        if (staminaRecoverySkillCardObject != null)
            staminaRecoverySkillCardObject.GetComponent<Image>().color = canUpgradeStaminaRecovery
                ? (canAffordStaminaRecovery ? new Color(0.16f, 0.20f, 0.12f, 0.98f) : new Color(0.11f, 0.13f, 0.10f, 0.96f))
                : new Color(0.18f, 0.18f, 0.18f, 0.95f);

        if (staminaRecoverySkillTitle != null)
            staminaRecoverySkillTitle.text = "Stamina Surge";
        if (staminaRecoverySkillDescription != null)
            staminaRecoverySkillDescription.text = "Stamina Regen +30%  |  Price 8 Coins";
        if (staminaRecoverySkillState != null)
        {
            if (playerMovement == null)
                staminaRecoverySkillState.text = "No Player";
            else if (!canUpgradeStaminaRecovery)
                staminaRecoverySkillState.text = "Max  " + staminaRecoveryPct.ToString("0") + "%";
            else
                staminaRecoverySkillState.text = "Lv." + staminaUpgradeCount + "/" + staminaUpgradeMax + "  " + staminaRecoveryPct.ToString("0") + "%";
        }
    }

    private void TryBuySkillCooldownReduction()
    {
        CoinWallet wallet = CoinWallet.Instance;
        PlayerMovement playerMovement = GetPlayerMovement();
        PlayerStealthController stealthController = GetPlayerStealthController();
        bool hasAnySkillController = playerMovement != null || stealthController != null;
        if (wallet == null || !hasAnySkillController)
            return;

        if (PlayerSkillCooldownTuning.UpgradeCount >= PlayerSkillCooldownTuning.UpgradeMaxCount)
            return;

        if (!wallet.TrySpend(skillCooldownPackPrice))
            return;

        if (!PlayerSkillCooldownTuning.TryPurchaseUpgrade(out float oldCooldownSeconds, out float newCooldownSeconds))
        {
            wallet.AddCoins(skillCooldownPackPrice);
            return;
        }

        if (playerMovement != null)
            playerMovement.ApplyCooldownReductionImmediately(oldCooldownSeconds, newCooldownSeconds);
        if (stealthController != null)
            stealthController.ApplyCooldownReductionImmediately(oldCooldownSeconds, newCooldownSeconds);

        RefreshHealthPotionCard();
    }

    private void TryBuyAllWeaponsSkill()
    {
        CoinWallet wallet = CoinWallet.Instance;
        PlayerAttack attack = GetPlayerAttack();
        if (wallet == null || attack == null)
            return;

        if (!wallet.TrySpend(allWeaponsSkillPackPrice))
            return;

        if (!attack.TryActivateAllWeaponsSkill(allWeaponsSkillDurationSeconds))
        {
            wallet.AddCoins(allWeaponsSkillPackPrice);
            return;
        }

        RefreshHealthPotionCard();
    }

    private void TryBuyQuickHeal()
    {
        CoinWallet wallet = CoinWallet.Instance;
        PlayerHealth playerHealth = GetPlayerHealth();
        if (wallet == null || playerHealth == null)
            return;

        if (!wallet.TrySpend(quickHealPrice))
            return;

        playerHealth.Heal(quickHealHealAmount);
        RefreshHealthPotionCard();
    }

    private void TryBuyExpRequirementReduction()
    {
        CoinWallet wallet = CoinWallet.Instance;
        if (wallet == null)
            return;

        if (DropCounterBoard.ExpPerLevelReductionPurchases >= DropCounterBoard.MaxExpPerLevelReductionPurchasesCount)
            return;

        if (!wallet.TrySpend(expRequirementPackPrice))
            return;

        if (!DropCounterBoard.TryReduceExpPerLevelRequirement())
        {
            wallet.AddCoins(expRequirementPackPrice);
            return;
        }

        RefreshHealthPotionCard();
    }

    private void TryBuyStaminaRecoveryBoost()
    {
        CoinWallet wallet = CoinWallet.Instance;
        PlayerMovement playerMovement = GetPlayerMovement();
        if (wallet == null || playerMovement == null)
            return;

        if (playerMovement.GetStaminaRecoveryUpgradeCount() >= playerMovement.GetStaminaRecoveryUpgradeMaxCount())
            return;

        if (!wallet.TrySpend(staminaRecoveryPackPrice))
            return;

        if (!playerMovement.TryUpgradeStaminaRecovery(staminaRecoveryBoostMultiplier))
        {
            wallet.AddCoins(staminaRecoveryPackPrice);
            return;
        }

        RefreshHealthPotionCard();
    }

    private void TryBuyBuffPack(int index)
    {
        if (index < 0 || index >= currentBuffPacks.Length)
            return;

        if (buffPackPurchased[index])
            return;

        PlayerAttack attack = GetPlayerAttack();
        if (attack == null)
            return;

        CoinWallet wallet = CoinWallet.Instance;
        if (wallet == null)
            return;

        BuffPackOffer offer = currentBuffPacks[index];
        if (!wallet.TrySpend(offer.price))
            return;

        attack.ApplyShopCombatModifier(
            offer.damageMultiplier,
            offer.attackSpeedMultiplier,
            offer.projectileSpeedMultiplier,
            offer.rangeMultiplier,
            offer.cooldownMultiplier);

        buffPackPurchased[index] = true;
        RefreshBuffPackCards();
    }

    private void TryRefreshBuffPacks()
    {
        CoinWallet wallet = CoinWallet.Instance;
        if (wallet == null)
            return;

        if (!wallet.TrySpend(buffPackRefreshCost))
            return;

        GenerateBuffPackOffers();
    }

    private PlayerAttack GetPlayerAttack()
    {
        GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
        if (playerAttack != null && playerAttack.isActiveAndEnabled)
        {
            if (taggedPlayer == null || playerAttack.transform == taggedPlayer.transform || playerAttack.transform.IsChildOf(taggedPlayer.transform) || taggedPlayer.transform.IsChildOf(playerAttack.transform))
                return playerAttack;
        }

        if (taggedPlayer != null)
        {
            playerAttack = taggedPlayer.GetComponent<PlayerAttack>();
            if (playerAttack == null)
                playerAttack = taggedPlayer.GetComponentInChildren<PlayerAttack>(true);
            if (playerAttack == null)
                playerAttack = taggedPlayer.GetComponentInParent<PlayerAttack>();
            if (playerAttack != null)
                return playerAttack;
        }

        playerAttack = FindObjectOfType<PlayerAttack>();
        return playerAttack;
    }

    private PlayerHealth GetPlayerHealth()
    {
        return FindObjectOfType<PlayerHealth>();
    }

    private PlayerMovement GetPlayerMovement()
    {
        GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
        if (taggedPlayer != null)
        {
            PlayerMovement movement = taggedPlayer.GetComponent<PlayerMovement>();
            if (movement == null)
                movement = taggedPlayer.GetComponentInChildren<PlayerMovement>(true);
            if (movement == null)
                movement = taggedPlayer.GetComponentInParent<PlayerMovement>();
            if (movement != null)
                return movement;
        }

        return FindObjectOfType<PlayerMovement>();
    }

    private PlayerStealthController GetPlayerStealthController()
    {
        GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
        if (taggedPlayer != null)
        {
            PlayerStealthController stealth = taggedPlayer.GetComponent<PlayerStealthController>();
            if (stealth == null)
                stealth = taggedPlayer.GetComponentInChildren<PlayerStealthController>(true);
            if (stealth == null)
                stealth = taggedPlayer.GetComponentInParent<PlayerStealthController>();
            if (stealth != null)
                return stealth;
        }

        return FindObjectOfType<PlayerStealthController>();
    }

    private void RefreshWeaponCards()
    {
        PlayerAttack attack = GetPlayerAttack();
        CoinWallet wallet = CoinWallet.Instance;
        for (int i = 0; i < weaponOffers.Length; i++)
        {
            WeaponOffer offer = weaponOffers[i];
            bool unlocked = attack != null && attack.IsWeaponUnlocked(offer.mode);
            int level = unlocked && attack != null ? Mathf.Max(1, attack.GetWeaponLevel(offer.mode)) : 0;
            bool canAfford = offer.price <= 0 || (wallet != null && wallet.Coins >= offer.price);
            if (weaponTitles[i] != null)
                weaponTitles[i].text = offer.title + "  [" + offer.keyCode.ToString().Replace("Alpha", "") + "]";
            if (weaponStates[i] != null)
            {
                if (unlocked)
                    weaponStates[i].text = "Upgrade Lv." + level + "  (" + (offer.price <= 0 ? "Free" : (offer.price + " Coins")) + ")";
                else
                    weaponStates[i].text = offer.price <= 0 ? "Free" : ("Buy " + offer.price + " Coins");
            }
            if (weaponButtons[i] != null)
                weaponButtons[i].interactable = attack != null && canAfford;
            if (weaponCardObjects[i] != null)
                weaponCardObjects[i].GetComponent<Image>().color = unlocked ? new Color(0.22f, 0.28f, 0.22f, 0.98f) : new Color(0.16f, 0.16f, 0.22f, 0.95f);
        }
    }

    private void TryBuyWeapon(int index)
    {
        PlayerAttack attack = GetPlayerAttack();
        if (attack == null)
            return;

        WeaponOffer offer = weaponOffers[index];
        bool alreadyUnlocked = attack.IsWeaponUnlocked(offer.mode);

        CoinWallet wallet = CoinWallet.Instance;
        if (wallet == null)
            return;

        if (!wallet.TrySpend(offer.price))
            return;

        if (!attack.PurchaseWeapon(offer.mode))
            return;

        if (!alreadyUnlocked)
            GameplayHintOverlay.QueueWeaponSwitchHint(offer.keyCode);

        RefreshWeaponCards();
    }

    public void ToggleShop()
    {
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        EnsureUi();

        if (open && rootCanvas != null && (healthPotionSectionRoot == null || healthPotionCardObject == null || quickHealCardObject == null || allWeaponsSkillCardObject == null || expRequirementSkillCardObject == null || staminaRecoverySkillCardObject == null))
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildHealthPotionSection(shopScrollContent != null ? shopScrollContent : panel.transform, font);
        }

        isOpen = open;
        if (panel != null)
            panel.SetActive(open);
        if (healthPotionSectionRoot != null)
            healthPotionSectionRoot.SetActive(open);

        if (open)
        {
            if (shopScrollRect != null)
                shopScrollRect.verticalNormalizedPosition = 1f;

            RefreshWeaponCards();
            RefreshBuffPackCards();
            RefreshHealthPotionCard();
            RefreshStatsSummary();
        }
        else
        {
            GameplayHintOverlay.NotifyShopClosed();
        }

        GamePause.SetShopOpen(open);
    }
}