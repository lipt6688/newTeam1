using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vampire;

public class UIManager : MonoBehaviour
{
    public Text waveText;
    public Text coordinateText;
    public static UIManager instance;

    public Image[] hpImages;
    public Animator gameOverAnim;
    [SerializeField] private Vector2 coordinateUiOffset = new Vector2(-24f, 18f);
    [SerializeField] private int defaultHeartSlots = 5;
    [SerializeField] private float heartSpacing = 42f;
    [SerializeField] private Vector2 playerHpUiOffset = new Vector2(-24f, -20f);
    [SerializeField] private Color hpHighColor = new Color(0.17f, 0.8f, 0.26f, 1f);
    [SerializeField] private Color hpMidColor = new Color(0.96f, 0.77f, 0.18f, 1f);
    [SerializeField] private Color hpLowColor = new Color(0.9f, 0.2f, 0.2f, 1f);
    [SerializeField] private float lowHpThreshold = 0.25f;
    [SerializeField] private float hitFlashDuration = 0.14f;
    [SerializeField] private string victoryImageResourcePath = "Congratulations";
    [SerializeField] private Vector2 victoryImageMaxSize = new Vector2(1200f, 700f);
    [Header("Game Over UI")]
    [Tooltip("结算时全屏半透明压暗（刻意做的，不是 Bug）。觉得太暗可调低。")]
    [SerializeField, Range(0.15f, 0.85f)] private float gameOverBackdropAlpha = 0.62f;
    [SerializeField] private Vector2 gameOverShownAnchoredPosition = Vector2.zero;
    [Header("BGM")]
    [SerializeField] private string usualBgmResourcePath = "music/usual";
    [SerializeField] private string bossBgmResourcePath = "music/boss";
    [SerializeField, Range(0f, 1f)] private float usualBgmVolume = 0.24f;
    [SerializeField, Range(0f, 1f)] private float bossBgmVolume = 0.30f;
    private Transform coordinateTarget;
    private GameObject bossHpRoot;
    private Image bossHpFill;
    private Text bossHpLabel;
    private Text bossHpialue;
    private GameObject playerHpRoot;
    private Image playerHpFill;
    private Text playerHpialue;
    private Text playerSkillCooldownText;
    private Text playerWorldLevelText;
    private Text playerLevelText;
    private PlayerStealthController playerStealthController;
    private PlayerMovement playerMovement;
    private Canvas runtimeHudCanvas;
    private bool legacyHeartUiHidden;
    private float lastPlayerHpPercent = 1f;
    private float playerHpFlashUntil = -1f;
    private readonly HashSet<MonsterWorldKind> defeatedBossWorlds = new HashSet<MonsterWorldKind>();
    private float sessionStartRealtime;
    private GameObject victoryPanel;
    private bool victoryAwaitingContinue;
    private AudioSource bgmSource;
    private AudioClip usualBgmClip;
    private AudioClip bossBgmClip;
    private RectTransform gameOverRect;
    private GameObject gameOverBackdrop;
    private Image legacyGameOverOverlayImage;
    private GameObject legacyGameOverImageObject;
    private readonly List<Image> temporarilyDisabledBlackoutImages = new List<Image>();

    /// <summary>娓告垙缁撴潫 UI 宸叉縺娲绘椂锛屼笉鍐嶅脊鍑洪噾甯佸晢搴椼€?/summary>
    public bool IsGameOver { get; private set; }

    public bool IsVictory { get; private set; }

    private void Awake()
    {
        // Do NOT DontDestroyOnLoad this object: build is single gameplay scene — DDOL UIManager + LoadScene
        // leaves a stale instance vs. the new scene copy and causes all UI/HUD to vanish (blue clear only).
        if (instance != null && instance != this)
        {
            Destroy(instance.gameObject);
            instance = null;
        }

        instance = this;
        DisableHeartMechanism();
        EnsureRuntimeHudCanvas();
        HideHeartIcons();
        RemoveLegacyHeartUi();
        ForceDisableLegacyHealthFrame();
        EnsureCoinSystems();
        EnsureCoordinateText();
        EnsurePlayerHpUi();
        EnsureBossHpUi();
        EnsureGameOverBackdrop();
        HideGameOverUiImmediate();
        EnsureBgmSystem();
        UpdateBgmByBossState(false);
        GameplayHintOverlay.TryShowSprintHintOnFreshStart();
        sessionStartRealtime = Time.realtimeSinceStartup;
    }

    /// <summary>
    /// Call immediately before Destroy(gameObject) when reloading the scene. Destroy() is deferred until end of frame;
    /// OnDestroy runs AFTER the new scene's Awake, so the new UIManager would still see Instance pointing at this object and destroy itself.
    /// </summary>
    public void UnregisterSingletonBeforeDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            TryTriggerDebugVictorySettlement();

        HandleVictoryContinueInput();
        EnsureCoordinateText();
        EnsurePlayerHpUi();
        HideHeartIcons();
        RemoveLegacyHeartUi();
        ForceDisableLegacyHealthFrame();
        RefreshPlayerHpBarVisual();
        UpdateSkillCooldownUi();
        ForceDisableLegacyGameOverImage();

        if (coordinateTarget == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                coordinateTarget = player.transform;
        }

        if (coordinateText == null)
            return;

        if (coordinateTarget == null)
        {
            coordinateText.text = "X: --  Y: --";
            return;
        }

        Vector3 p = coordinateTarget.position;
        coordinateText.text = string.Format("X: {0:0.0}  Y: {1:0.0}", p.x, p.y);
    }

    private void EnsureCoordinateText()
    {
        if (coordinateText != null)
            return;

        GameObject existing = GameObject.Find("PlayerCoordinateText");
        if (existing != null)
        {
            coordinateText = existing.GetComponent<Text>();
            if (coordinateText != null)
                return;
        }

        Canvas canvas = FindHudCanvasPreferRuntime();
        if (canvas == null)
            return;

        GameObject go = new GameObject("PlayerCoordinateText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = coordinateUiOffset;
        rt.sizeDelta = new Vector2(260f, 36f);

        coordinateText = go.GetComponent<Text>();
        coordinateText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        coordinateText.fontSize = 22;
        coordinateText.alignment = TextAnchor.LowerRight;
        coordinateText.color = new Color(1f, 1f, 1f, 0.95f);
        coordinateText.text = "X: --  Y: --";
    }

    private void EnsureBossHpUi()
    {
        if (bossHpRoot != null)
            return;

        Canvas canvas = FindHudCanvasPreferRuntime();
        if (canvas == null)
            return;

        GameObject existing = GameObject.Find("BossHpBarRoot");
        if (existing != null)
        {
            bossHpRoot = existing;
            Transform fill = existing.transform.Find("BarBg/Fill");
            if (fill != null)
                bossHpFill = fill.GetComponent<Image>();
            Transform label = existing.transform.Find("BossName");
            if (label == null)
            {
                GameObject strayLabel = GameObject.Find("BossName");
                if (strayLabel != null)
                    label = strayLabel.transform;
            }
            if (label != null)
            {
                bossHpLabel = label.GetComponent<Text>();
                if (label.parent != existing.transform)
                    label.SetParent(existing.transform, false);
                RectTransform existingLabelRt = label.GetComponent<RectTransform>();
                existingLabelRt.anchorMin = new Vector2(0.5f, 1f);
                existingLabelRt.anchorMax = new Vector2(0.5f, 1f);
                existingLabelRt.pivot = new Vector2(0.5f, 1f);
                existingLabelRt.anchoredPosition = new Vector2(0f, -4f);
                existingLabelRt.sizeDelta = new Vector2(720f, 30f);
                label.SetAsLastSibling();
            }
            else
            {
                Font recoveredFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                GameObject recoveredLabelGo = new GameObject("BossName", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                recoveredLabelGo.transform.SetParent(existing.transform, false);
                RectTransform recoveredLabelRt = recoveredLabelGo.GetComponent<RectTransform>();
                recoveredLabelRt.anchorMin = new Vector2(0.5f, 1f);
                recoveredLabelRt.anchorMax = new Vector2(0.5f, 1f);
                recoveredLabelRt.pivot = new Vector2(0.5f, 1f);
                recoveredLabelRt.anchoredPosition = new Vector2(0f, -4f);
                recoveredLabelRt.sizeDelta = new Vector2(720f, 30f);
                bossHpLabel = recoveredLabelGo.GetComponent<Text>();
                bossHpLabel.font = recoveredFont;
                bossHpLabel.fontSize = 28;
                bossHpLabel.alignment = TextAnchor.MiddleCenter;
                bossHpLabel.color = new Color(1f, 0.96f, 0.86f, 1f);
                bossHpLabel.text = "BOSS";
                recoveredLabelGo.transform.SetAsLastSibling();
            }
            Transform value = existing.transform.Find("BarBg/Hpialue");
            if (value == null)
                value = existing.transform.Find("Hpialue");
            if (value != null)
                bossHpialue = value.GetComponent<Text>();
            return;
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        bossHpRoot = new GameObject("BossHpBarRoot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bossHpRoot.transform.SetParent(canvas.transform, false);

        RectTransform rootRt = bossHpRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 1f);
        rootRt.anchorMax = new Vector2(0.5f, 1f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        rootRt.anchoredPosition = new Vector2(0f, -12f);
        rootRt.sizeDelta = new Vector2(680f, 84f);

        Image rootImage = bossHpRoot.GetComponent<Image>();
        rootImage.color = new Color(0f, 0f, 0f, 0.5f);

        GameObject labelGo = new GameObject("BossName", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        labelGo.transform.SetParent(bossHpRoot.transform, false);
        RectTransform titleLabelRt = labelGo.GetComponent<RectTransform>();
        titleLabelRt.anchorMin = new Vector2(0.5f, 1f);
        titleLabelRt.anchorMax = new Vector2(0.5f, 1f);
        titleLabelRt.pivot = new Vector2(0.5f, 1f);
        titleLabelRt.anchoredPosition = new Vector2(0f, -4f);
        titleLabelRt.sizeDelta = new Vector2(720f, 30f);
        bossHpLabel = labelGo.GetComponent<Text>();
        bossHpLabel.font = font;
        bossHpLabel.fontSize = 28;
        bossHpLabel.alignment = TextAnchor.MiddleCenter;
        bossHpLabel.color = new Color(1f, 0.96f, 0.86f, 1f);
        bossHpLabel.text = "BOSS";

        GameObject barBg = new GameObject("BarBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barBg.transform.SetParent(bossHpRoot.transform, false);
        RectTransform barBgRt = barBg.GetComponent<RectTransform>();
        barBgRt.anchorMin = new Vector2(0f, 0f);
        barBgRt.anchorMax = new Vector2(1f, 0f);
        barBgRt.pivot = new Vector2(0.5f, 0f);
        barBgRt.anchoredPosition = new Vector2(0f, 10f);
        barBgRt.sizeDelta = new Vector2(-28f, 32f);
        Image barBgImage = barBg.GetComponent<Image>();
        barBgImage.color = new Color(0.18f, 0.06f, 0.06f, 0.9f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGo.transform.SetParent(barBg.transform, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);
        bossHpFill = fillGo.GetComponent<Image>();
        bossHpFill.type = Image.Type.Filled;
        bossHpFill.fillMethod = Image.FillMethod.Horizontal;
        bossHpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        bossHpFill.color = new Color(0.88f, 0.14f, 0.14f, 1f);
        bossHpFill.fillAmount = 1f;

        GameObject valueGo = new GameObject("Hpialue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        valueGo.transform.SetParent(barBg.transform, false);
        RectTransform valueRt = valueGo.GetComponent<RectTransform>();
        valueRt.anchorMin = new Vector2(0f, 0f);
        valueRt.anchorMax = new Vector2(1f, 1f);
        valueRt.offsetMin = Vector2.zero;
        valueRt.offsetMax = Vector2.zero;
        bossHpialue = valueGo.GetComponent<Text>();
        bossHpialue.font = font;
        bossHpialue.fontSize = 22;
        bossHpialue.alignment = TextAnchor.MiddleCenter;
        bossHpialue.color = Color.white;
        bossHpialue.text = "0/0";

        labelGo.transform.SetAsLastSibling();
        bossHpRoot.SetActive(false);
        if (bossHpLabel != null)
            bossHpLabel.gameObject.SetActive(false);
    }

    private void EnsurePlayerHpUi()
    {
        EnsureRuntimeHudCanvas();

        if (playerHpRoot != null)
        {
            if (runtimeHudCanvas != null && playerHpRoot.transform.parent != runtimeHudCanvas.transform)
                playerHpRoot.transform.SetParent(runtimeHudCanvas.transform, false);
            EnsurePlayerSkillCooldownText();
            return;
        }

        GameObject existing = GameObject.Find("PlayerHpBarRoot");
        if (existing != null)
        {
            playerHpRoot = existing;
            Transform fill = existing.transform.Find("BarBg/Fill");
            if (fill != null)
                playerHpFill = fill.GetComponent<Image>();
            NormalizePlayerHpValueText();
            EnsurePlayerSkillCooldownText();
            return;
        }

        Canvas canvas = runtimeHudCanvas;
        if (canvas == null)
            return;

        playerHpRoot = new GameObject("PlayerHpBarRoot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        playerHpRoot.transform.SetParent(canvas.transform, false);

        RectTransform rootRt = playerHpRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(1f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(1f, 1f);
        rootRt.anchoredPosition = playerHpUiOffset;
        rootRt.sizeDelta = new Vector2(460f, 78f);

        Image rootImage = playerHpRoot.GetComponent<Image>();
        rootImage.color = new Color(0f, 0f, 0f, 0.45f);

        GameObject barBg = new GameObject("BarBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barBg.transform.SetParent(playerHpRoot.transform, false);
        RectTransform barBgRt = barBg.GetComponent<RectTransform>();
        barBgRt.anchorMin = new Vector2(0f, 0f);
        barBgRt.anchorMax = new Vector2(1f, 1f);
        barBgRt.offsetMin = new Vector2(12f, 14f);
        barBgRt.offsetMax = new Vector2(-12f, -24f);
        Image barBgImage = barBg.GetComponent<Image>();
        barBgImage.color = new Color(0.2f, 0.12f, 0.12f, 0.95f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGo.transform.SetParent(barBg.transform, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);
        playerHpFill = fillGo.GetComponent<Image>();
        playerHpFill.type = Image.Type.Filled;
        playerHpFill.fillMethod = Image.FillMethod.Horizontal;
        playerHpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        playerHpFill.color = new Color(0.17f, 0.8f, 0.26f, 1f);
        playerHpFill.fillAmount = 1f;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject valueGo = new GameObject("Hpialue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        valueGo.transform.SetParent(barBg.transform, false);
        RectTransform valueRt = valueGo.GetComponent<RectTransform>();
        valueRt.anchorMin = new Vector2(0f, 0f);
        valueRt.anchorMax = new Vector2(1f, 1f);
        valueRt.offsetMin = Vector2.zero;
        valueRt.offsetMax = Vector2.zero;
        playerHpialue = valueGo.GetComponent<Text>();
        playerHpialue.font = font;
        playerHpialue.fontSize = 22;
        playerHpialue.alignment = TextAnchor.MiddleCenter;
        playerHpialue.color = Color.white;
        playerHpialue.text = "0/0";

        RefreshPlayerHpBarVisual();
        EnsurePlayerSkillCooldownText();
    }

    private void EnsurePlayerSkillCooldownText()
    {
        if (playerHpRoot == null)
            return;

        if (playerSkillCooldownText == null)
        {
            Transform existing = playerHpRoot.transform.Find("SkillCooldownText");
            if (existing != null)
                playerSkillCooldownText = existing.GetComponent<Text>();
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (playerSkillCooldownText == null)
        {
            GameObject cdGo = new GameObject("SkillCooldownText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            cdGo.transform.SetParent(playerHpRoot.transform, false);
            playerSkillCooldownText = cdGo.GetComponent<Text>();
        }

        RectTransform cdRt = playerSkillCooldownText.GetComponent<RectTransform>();
        cdRt.anchorMin = new Vector2(0f, 0f);
        cdRt.anchorMax = new Vector2(1f, 0f);
        cdRt.pivot = new Vector2(1f, 1f);
        cdRt.anchoredPosition = new Vector2(0f, -6f);
        cdRt.sizeDelta = new Vector2(-24f, 24f);

        playerSkillCooldownText.name = "SkillCooldownText";
        playerSkillCooldownText.font = font;
        playerSkillCooldownText.fontSize = 20;
        playerSkillCooldownText.alignment = TextAnchor.MiddleRight;
        playerSkillCooldownText.color = new Color(0.95f, 0.95f, 0.95f, 0.92f);

        if (string.IsNullOrEmpty(playerSkillCooldownText.text))
            playerSkillCooldownText.text = FormatSkillCooldownText(0f, 0f);
    }

    private void EnsurePlayerWorldLevelText()
    {
        if (playerHpRoot == null)
            return;

        if (playerWorldLevelText == null)
        {
            Transform existing = playerHpRoot.transform.Find("WorldLevelText");
            if (existing != null)
                playerWorldLevelText = existing.GetComponent<Text>();
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (playerWorldLevelText == null)
        {
            GameObject worldGo = new GameObject("WorldLevelText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            worldGo.transform.SetParent(playerHpRoot.transform, false);
            playerWorldLevelText = worldGo.GetComponent<Text>();
        }

        RectTransform worldRt = playerWorldLevelText.GetComponent<RectTransform>();
        worldRt.anchorMin = new Vector2(0f, 0f);
        worldRt.anchorMax = new Vector2(1f, 0f);
        worldRt.pivot = new Vector2(1f, 1f);
        worldRt.anchoredPosition = new Vector2(0f, -30f);
        worldRt.sizeDelta = new Vector2(-24f, 22f);

        playerWorldLevelText.name = "WorldLevelText";
        playerWorldLevelText.font = font;
        playerWorldLevelText.fontSize = 20;
        playerWorldLevelText.alignment = TextAnchor.MiddleRight;
        playerWorldLevelText.color = new Color(0.9f, 0.95f, 1f, 0.92f);

        if (string.IsNullOrEmpty(playerWorldLevelText.text))
            playerWorldLevelText.text = FormatWorldLevelText(WorldLevelRuntime.CurrentLevel);

        EnsurePlayerLevelText();
    }

    private void EnsurePlayerLevelText()
    {
        if (playerHpRoot == null)
            return;

        if (playerLevelText == null)
        {
            Transform existing = playerHpRoot.transform.Find("PlayerLevelText");
            if (existing != null)
                playerLevelText = existing.GetComponent<Text>();
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (playerLevelText == null)
        {
            GameObject levelGo = new GameObject("PlayerLevelText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            levelGo.transform.SetParent(playerHpRoot.transform, false);
            playerLevelText = levelGo.GetComponent<Text>();
        }

        RectTransform levelRt = playerLevelText.GetComponent<RectTransform>();
        levelRt.anchorMin = new Vector2(0f, 0f);
        levelRt.anchorMax = new Vector2(1f, 0f);
        levelRt.pivot = new Vector2(1f, 1f);
        levelRt.anchoredPosition = new Vector2(0f, -54f);
        levelRt.sizeDelta = new Vector2(-24f, 22f);

        playerLevelText.name = "PlayerLevelText";
        playerLevelText.font = font;
        playerLevelText.fontSize = 20;
        playerLevelText.alignment = TextAnchor.MiddleRight;
        playerLevelText.color = new Color(0.9f, 1f, 0.9f, 0.92f);

        if (string.IsNullOrEmpty(playerLevelText.text))
            playerLevelText.text = FormatPlayerLevelText(DropCounterBoard.PlayerLevel);
    }

    private void NormalizePlayerHpValueText()
    {
        if (playerHpRoot == null)
            return;

        Transform barBg = playerHpRoot.transform.Find("BarBg");
        if (barBg == null)
            return;

        List<Text> hpialueTexts = new List<Text>();
        Text[] barTexts = barBg.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < barTexts.Length; i++)
        {
            if (barTexts[i] != null && barTexts[i].name == "Hpialue")
                hpialueTexts.Add(barTexts[i]);
        }

        Transform strayRootialue = playerHpRoot.transform.Find("Hpialue");
        if (strayRootialue != null)
        {
            Text strayText = strayRootialue.GetComponent<Text>();
            if (strayText != null && !hpialueTexts.Contains(strayText))
                hpialueTexts.Add(strayText);
        }

        Text selected = null;
        for (int i = 0; i < hpialueTexts.Count; i++)
        {
            Text candidate = hpialueTexts[i];
            if (candidate != null && candidate.transform.IsChildOf(barBg))
            {
                selected = candidate;
                break;
            }
        }

        if (selected == null && hpialueTexts.Count > 0)
            selected = hpialueTexts[0];

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (selected == null)
        {
            GameObject valueGo = new GameObject("Hpialue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            valueGo.transform.SetParent(barBg, false);
            selected = valueGo.GetComponent<Text>();
        }

        if (!selected.transform.IsChildOf(barBg))
            selected.transform.SetParent(barBg, false);

        RectTransform valueRt = selected.GetComponent<RectTransform>();
        valueRt.anchorMin = new Vector2(0f, 0f);
        valueRt.anchorMax = new Vector2(1f, 1f);
        valueRt.offsetMin = Vector2.zero;
        valueRt.offsetMax = Vector2.zero;

        selected.name = "Hpialue";
        selected.font = font;
        selected.fontSize = 22;
        selected.alignment = TextAnchor.MiddleCenter;
        selected.color = Color.white;

        for (int i = 0; i < hpialueTexts.Count; i++)
        {
            Text duplicate = hpialueTexts[i];
            if (duplicate == null || duplicate == selected)
                continue;
            Destroy(duplicate.gameObject);
        }

        playerHpialue = selected;
        if (string.IsNullOrEmpty(playerHpialue.text))
            playerHpialue.text = "0/0";
    }

    /// <summary>Prefer the DDOL runtime HUD so labels are not parented under a random scene Canvas (e.g. Screen Space Camera with a stale camera), which can hide all HUD after restart.</summary>
    private Canvas FindHudCanvasPreferRuntime()
    {
        EnsureRuntimeHudCanvas();
        if (runtimeHudCanvas != null)
            return runtimeHudCanvas;
        return FindObjectOfType<Canvas>();
    }

    private void EnsureRuntimeHudCanvas()
    {
        if (runtimeHudCanvas != null)
            return;

        GameObject existing = GameObject.Find("RuntimeHudOverlayCanvas");
        if (existing != null)
        {
            runtimeHudCanvas = existing.GetComponent<Canvas>();
            if (runtimeHudCanvas != null)
                return;
        }

        GameObject canvasGo = new GameObject("RuntimeHudOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(canvasGo);

        runtimeHudCanvas = canvasGo.GetComponent<Canvas>();
        runtimeHudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        runtimeHudCanvas.sortingOrder = 5000;
        runtimeHudCanvas.pixelPerfect = false;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void DisableHeartMechanism()
    {
        defaultHeartSlots = 0;
        heartSpacing = 0f;
    }

    private void HideHeartIcons()
    {
        if (hpImages == null)
            return;

        for (int i = 0; i < hpImages.Length; i++)
        {
            if (hpImages[i] != null)
                hpImages[i].gameObject.SetActive(false);
        }

        if (!legacyHeartUiHidden && hpImages.Length > 0 && hpImages[0] != null)
        {
            Transform parent = hpImages[0].transform.parent;
            if (parent != null)
            {
                parent.gameObject.SetActive(false);
                legacyHeartUiHidden = true;
            }
        }
    }

    private void RemoveLegacyHeartUi()
    {
        Image[] images = FindObjectsOfType<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null)
                continue;

            Transform t = image.transform;
            if (playerHpRoot != null && t.IsChildOf(playerHpRoot.transform))
                continue;
            if (bossHpRoot != null && t.IsChildOf(bossHpRoot.transform))
                continue;

            string lowerName = image.gameObject.name.ToLowerInvariant();
            bool looksLikeHeart = lowerName.Contains("heart") ||
                                  lowerName.Contains("health") ||
                                  lowerName.StartsWith("hp_") ||
                                  lowerName.StartsWith("heart_");
            if (!looksLikeHeart)
                continue;

            image.gameObject.SetActive(false);
            Transform parent = image.transform.parent;
            if (parent != null)
            {
                string parentName = parent.gameObject.name.ToLowerInvariant();
                if (parentName.Contains("heart") || parentName == "hp" || parentName.Contains("health"))
                    parent.gameObject.SetActive(false);
            }
        }
    }

    private void ForceDisableLegacyHealthFrame()
    {
        string[] knownLegacyNames = { "Health Bar", "HealthBar", "HP", "Hp", "HeartBar", "PlayerHealthBar" };
        for (int i = 0; i < knownLegacyNames.Length; i++)
        {
            GameObject go = GameObject.Find(knownLegacyNames[i]);
            if (go == null)
                continue;

            if (playerHpRoot != null && go.transform.IsChildOf(playerHpRoot.transform))
                continue;
            if (bossHpRoot != null && go.transform.IsChildOf(bossHpRoot.transform))
                continue;

            go.SetActive(false);
        }
    }

    private static void EnsureCoinSystems()
    {
        WeaponShopUI existingShop = Object.FindObjectOfType<WeaponShopUI>(true);
        if (CoinWallet.Instance != null && (WeaponShopUI.Instance != null || existingShop != null))
        {
            return;
        }

        GameObject go = CoinWallet.Instance != null ? CoinWallet.Instance.gameObject : GameObject.Find("CoinSystems");
        if (go == null)
        {
            go = new GameObject("CoinSystems");
            DontDestroyOnLoad(go);
        }

        if (CoinWallet.Instance == null && go.GetComponent<CoinWallet>() == null)
            go.AddComponent<CoinWallet>();
        if (go.GetComponent<CoinHudPresenter>() == null)
            go.AddComponent<CoinHudPresenter>();
        if (existingShop == null && WeaponShopUI.Instance == null && go.GetComponent<WeaponShopUI>() == null)
            go.AddComponent<WeaponShopUI>();
        if (go.GetComponent<CheatCodeController>() == null)
            go.AddComponent<CheatCodeController>();
    }

    public void UpdateWaveText(int _num)
    {
        if (_num <= 9)
            waveText.text = "WAVE " + _num.ToString();
        else
            waveText.text = "WAVE " + _num.ToString();      
    }

    public void SetBossHpVisible(bool visible)
    {
        // Avoid building boss UI on hide when it was never created (e.g. BossMonster OnDisable).
        if (!visible && bossHpRoot == null)
            return;

        EnsureBossHpUi();
        if (bossHpRoot == null)
            return;

        if (bossHpRoot.activeSelf != visible)
            bossHpRoot.SetActive(visible);
        if (bossHpLabel != null && bossHpLabel.gameObject.activeSelf != visible)
            bossHpLabel.gameObject.SetActive(visible);

        UpdateBgmByBossState(visible);
    }

    public void UpdateBossHp(string bossName, float currentHp, float maxHp)
    {
        EnsureBossHpUi();
        if (bossHpRoot == null || bossHpFill == null)
            return;

        maxHp = Mathf.Max(1f, maxHp);
        currentHp = Mathf.Clamp(currentHp, 0f, maxHp);

        bossHpRoot.SetActive(true);
        UpdateBgmByBossState(true);
        if (bossHpLabel != null && !bossHpLabel.gameObject.activeSelf)
            bossHpLabel.gameObject.SetActive(true);
        if (bossHpLabel != null)
            bossHpLabel.text = string.IsNullOrEmpty(bossName) ? "BOSS" : bossName;

        bossHpFill.fillAmount = currentHp / maxHp;
        if (bossHpialue != null)
            bossHpialue.text = $"{Mathf.CeilToInt(currentHp)}/{Mathf.CeilToInt(maxHp)}";
    }

    /// <summary>鎸夊綋鍓嶈 / 涓婇檺姣斾緥鐐逛寒蹇冨舰锛堜笂闄愬彲澶т簬鍥炬爣鏁伴噺锛夈€?/summary>
    public void UpdateHp(int currentHp, int maxHp)
    {
        EnsurePlayerHpUi();
        HideHeartIcons();

        if (playerHpFill == null)
            return;

        maxHp = Mathf.Max(1, maxHp);
        currentHp = Mathf.Clamp(currentHp, 0, maxHp);
        lastPlayerHpPercent = (float)currentHp / maxHp;
        playerHpFill.fillAmount = lastPlayerHpPercent;
        RefreshPlayerHpBarVisual();
        if (playerHpialue != null)
            playerHpialue.text = $"{currentHp}/{maxHp}";
    }

    public void TriggerPlayerHitFlash()
    {
        playerHpFlashUntil = Time.unscaledTime + hitFlashDuration;
        RefreshPlayerHpBarVisual();
    }

    private void RefreshPlayerHpBarVisual()
    {
        if (playerHpFill == null)
            return;

        if (Time.unscaledTime <= playerHpFlashUntil)
        {
            playerHpFill.color = Color.white;
            return;
        }

        if (lastPlayerHpPercent <= lowHpThreshold)
        {
            float pulse = 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
            playerHpFill.color = Color.Lerp(hpLowColor, Color.white, pulse * 0.35f);
            return;
        }

        playerHpFill.color = Color.Lerp(hpLowColor, hpHighColor, Mathf.Clamp01((lastPlayerHpPercent - lowHpThreshold) / (1f - lowHpThreshold)));
        if (lastPlayerHpPercent <= 0.6f)
            playerHpFill.color = Color.Lerp(hpMidColor, playerHpFill.color, Mathf.InverseLerp(0.2f, 0.6f, lastPlayerHpPercent));
    }

    private void UpdateSkillCooldownUi()
    {
        EnsurePlayerSkillCooldownText();
        EnsurePlayerWorldLevelText();
        if (playerSkillCooldownText == null)
            return;

        TryResolvePlayerAbilityComponents();

        float stealthCd = 0f;
        if (playerStealthController != null)
            stealthCd = playerStealthController.GetCooldownRemaining();

        float blinkCd = 0f;
        if (playerMovement != null)
            blinkCd = playerMovement.GetBlinkCooldownRemaining();

        playerSkillCooldownText.text = FormatSkillCooldownText(stealthCd, blinkCd);
        if (playerWorldLevelText != null)
            playerWorldLevelText.text = FormatWorldLevelText(WorldLevelRuntime.CurrentLevel);
        if (playerLevelText != null)
            playerLevelText.text = FormatPlayerLevelText(DropCounterBoard.PlayerLevel);
    }

    private void TryResolvePlayerAbilityComponents()
    {
        Transform target = coordinateTarget;
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (target == null)
        {
            playerStealthController = null;
            playerMovement = null;
            return;
        }

        if (playerStealthController == null || playerStealthController.gameObject != target.gameObject)
            playerStealthController = target.GetComponent<PlayerStealthController>();

        if (playerMovement == null || playerMovement.gameObject != target.gameObject)
            playerMovement = target.GetComponent<PlayerMovement>();
    }

    private static string FormatSkillCooldownText(float stealthCd, float blinkCd)
    {
        return string.Format("Stealth: {0:0.0}s       Blink: {1:0.0}s", Mathf.Max(0f, stealthCd), Mathf.Max(0f, blinkCd));
    }

    private static string FormatWorldLevelText(float worldLevel)
    {
        return string.Format("World Level: {0:0.0}", Mathf.Max(1f, worldLevel));
    }

    private static string FormatPlayerLevelText(int playerLevel)
    {
        return string.Format("Player Level: Lv.{0}", Mathf.Max(1, playerLevel));
    }

    private void EnsureHeartSlots(int targetSlots)
    {
        if (targetSlots <= 0 || hpImages == null || hpImages.Length == 0)
            return;

        int current = hpImages.Length;
        if (current < targetSlots)
        {
            List<Image> expanded = new List<Image>(hpImages);
            Image template = hpImages[0];
            RectTransform templateRt = template != null ? template.GetComponent<RectTransform>() : null;
            Transform parent = templateRt != null ? templateRt.parent : null;

            if (template != null && templateRt != null && parent != null)
            {
                for (int i = current; i < targetSlots; i++)
                {
                    GameObject clone = Instantiate(template.gameObject, parent);
                    clone.name = $"HP_{i + 1}";
                    Image cloneImage = clone.GetComponent<Image>();
                    if (cloneImage != null)
                        expanded.Add(cloneImage);
                }
            }

            hpImages = expanded.ToArray();
        }

        RectTransform firstRt = hpImages[0] != null ? hpImages[0].GetComponent<RectTransform>() : null;
        if (firstRt == null)
            return;

        Vector2 basePos = firstRt.anchoredPosition;
        for (int i = 0; i < hpImages.Length; i++)
        {
            if (hpImages[i] == null)
                continue;

            RectTransform rt = hpImages[i].GetComponent<RectTransform>();
            if (rt == null)
                continue;

            rt.anchoredPosition = new Vector2(basePos.x + i * heartSpacing, basePos.y);
        }
    }

    public void GameOverAnimation()
    {
        IsGameOver = true;
        if (CoinWallet.Instance != null)
            CoinWallet.Instance.SetLocked(true);
        DropCounterBoard.SetLocked(true);
        GamePause.SetShopOpen(false);
        Time.timeScale = 0;
        EnsureGameOverBackdrop();
        ForceDisableLegacyGameOverImage();
        SetGameOverBackdropVisible(true);
        if (gameOverAnim != null)
        {
            if (!gameOverAnim.gameObject.activeSelf)
                gameOverAnim.gameObject.SetActive(true);
            if (gameOverRect == null)
                gameOverRect = gameOverAnim.GetComponent<RectTransform>();
            EnsureGameOverFullscreenLayout();
            if (gameOverRect != null)
                gameOverRect.anchoredPosition = gameOverShownAnchoredPosition;

            gameOverAnim.ResetTrigger("GameOver");
            gameOverAnim.SetTrigger("GameOver");
        }
    }

    /// <summary>渚?Game Over 闈㈡澘 Restart 鎸夐挳璋冪敤锛涙竻 DDOL 绠＄悊鍣ㄥ悗閲嶈浇褰撳墠鍦烘櫙銆?/summary>
    public void RestartGame()
    {
        Vampire.RestartSceneLoader.RequestRestart();
    }

    public void ResetRuntimeState()
    {
        IsGameOver = false;
        IsVictory = false;
        victoryAwaitingContinue = false;
        playerHpFlashUntil = -1f;
        lastPlayerHpPercent = 1f;
        defeatedBossWorlds.Clear();
        RemoveVictoryOverlay();

        if (bossHpRoot != null)
            bossHpRoot.SetActive(false);
        if (bossHpLabel != null)
            bossHpLabel.gameObject.SetActive(false);
        if (bossHpLabel != null)
            bossHpLabel.text = "BOSS";
        if (bossHpFill != null)
            bossHpFill.fillAmount = 1f;
        if (bossHpialue != null)
            bossHpialue.text = "0/0";
        if (playerHpFill != null)
            playerHpFill.fillAmount = 1f;
        if (playerHpialue != null)
            playerHpialue.text = "0/0";
        if (playerSkillCooldownText != null)
            playerSkillCooldownText.text = FormatSkillCooldownText(0f, 0f);
        if (playerWorldLevelText != null)
            playerWorldLevelText.text = FormatWorldLevelText(WorldLevelRuntime.CurrentLevel);
        if (playerLevelText != null)
            playerLevelText.text = FormatPlayerLevelText(DropCounterBoard.PlayerLevel);
        HideGameOverUiImmediate();
        UpdateBgmByBossState(false);
    }

    internal void HideGameOverUiImmediate()
    {
        SetGameOverBackdropVisible(false);
        ForceDisableLegacyGameOverImage();

        if (gameOverAnim == null)
            return;

        if (gameOverRect == null)
            gameOverRect = gameOverAnim.GetComponent<RectTransform>();

        EnsureGameOverFullscreenLayout();

        gameOverAnim.ResetTrigger("GameOver");
        if (gameOverAnim.gameObject.activeInHierarchy)
            gameOverAnim.Update(0f);

        if (gameOverRect != null)
            gameOverRect.anchoredPosition = gameOverShownAnchoredPosition;

        if (gameOverAnim.gameObject.activeSelf)
            gameOverAnim.gameObject.SetActive(false);
    }

    private void EnsureGameOverBackdrop()
    {
        if (gameOverBackdrop != null)
            return;

        EnsureRuntimeHudCanvas();
        Canvas c = runtimeHudCanvas;
        if (c == null)
            return;

        Transform existing = c.transform.Find("GameOverBackdrop");
        if (existing != null)
        {
            gameOverBackdrop = existing.gameObject;
            return;
        }

        gameOverBackdrop = new GameObject("GameOverBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        gameOverBackdrop.transform.SetParent(c.transform, false);
        RectTransform rt = gameOverBackdrop.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        Image image = gameOverBackdrop.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, Mathf.Clamp01(gameOverBackdropAlpha));
        image.raycastTarget = false;

        gameOverBackdrop.SetActive(false);
    }

    private void SetGameOverBackdropVisible(bool visible)
    {
        EnsureGameOverBackdrop();
        if (gameOverBackdrop == null)
            return;

        if (gameOverBackdrop.activeSelf != visible)
            gameOverBackdrop.SetActive(visible);

        if (visible)
        {
            DisableOtherBlackoutImages();
            gameOverBackdrop.transform.SetAsLastSibling();
            if (gameOverAnim != null)
                gameOverAnim.transform.SetAsLastSibling();
        }
        else
        {
            RestoreTemporarilyDisabledBlackoutImages();
        }
    }

    private void DisableOtherBlackoutImages()
    {
        temporarilyDisabledBlackoutImages.Clear();
        Image[] images = FindObjectsOfType<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null || !img.enabled)
                continue;
            if (img.gameObject == gameOverBackdrop)
                continue;
            if (legacyGameOverOverlayImage != null && img == legacyGameOverOverlayImage)
                continue;
            if (img.GetComponent<Button>() != null)
                continue;

            RectTransform rt = img.rectTransform;
            if (rt == null)
                continue;

            // Treat full-screen semi-transparent images as blackout candidates.
            bool looksFullscreen = rt.anchorMin.x <= 0.001f && rt.anchorMin.y <= 0.001f && rt.anchorMax.x >= 0.999f && rt.anchorMax.y >= 0.999f;
            bool looksDark = img.color.a > 0.15f && img.color.r <= 0.2f && img.color.g <= 0.2f && img.color.b <= 0.2f;
            if (!looksFullscreen || !looksDark)
                continue;

            img.enabled = false;
            temporarilyDisabledBlackoutImages.Add(img);
        }
    }

    private void RestoreTemporarilyDisabledBlackoutImages()
    {
        for (int i = 0; i < temporarilyDisabledBlackoutImages.Count; i++)
        {
            Image img = temporarilyDisabledBlackoutImages[i];
            if (img == null)
                continue;
            if (legacyGameOverOverlayImage != null && img == legacyGameOverOverlayImage)
                continue;
            img.enabled = true;
        }
        temporarilyDisabledBlackoutImages.Clear();
    }

    private void EnsureGameOverFullscreenLayout()
    {
        if (gameOverAnim == null)
            return;

        if (gameOverRect == null)
            gameOverRect = gameOverAnim.GetComponent<RectTransform>();

        if (gameOverRect != null)
        {
            gameOverRect.anchorMin = Vector2.zero;
            gameOverRect.anchorMax = Vector2.one;
            gameOverRect.offsetMin = Vector2.zero;
            gameOverRect.offsetMax = Vector2.zero;
            gameOverRect.pivot = new Vector2(0.5f, 0.5f);
        }

        Image[] images = gameOverAnim.GetComponentsInChildren<Image>(true);
        Image overlay = null;
        float bestArea = -1f;
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null)
                continue;
            if (img.GetComponent<Button>() != null)
                continue;
            if (img.color.a <= 0.15f || img.color.a >= 0.98f)
                continue;

            RectTransform rt = img.rectTransform;
            float area = Mathf.Abs(rt.sizeDelta.x * rt.sizeDelta.y);
            if (area > bestArea)
            {
                bestArea = area;
                overlay = img;
            }
        }

        if (overlay != null)
        {
            legacyGameOverOverlayImage = overlay;
            RectTransform rt = overlay.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            // Dedicated runtime backdrop handles dimming; disable legacy overlay to prevent double darkening.
            overlay.enabled = false;
        }

        if (legacyGameOverOverlayImage != null)
        {
            legacyGameOverOverlayImage.enabled = false;
        }

        Transform namedLegacy = gameOverAnim.transform.Find("Game Over Image");
        if (namedLegacy != null)
        {
            legacyGameOverImageObject = namedLegacy.gameObject;
            if (legacyGameOverImageObject.activeSelf)
                legacyGameOverImageObject.SetActive(false);
        }
    }

    private void ForceDisableLegacyGameOverImage()
    {
        if (legacyGameOverImageObject == null)
        {
            GameObject globalLegacy = GameObject.Find("Game Over Image");
            if (globalLegacy != null)
                legacyGameOverImageObject = globalLegacy;
            else if (gameOverAnim != null)
            {
                Transform childLegacy = gameOverAnim.transform.Find("Game Over Image");
                if (childLegacy != null)
                    legacyGameOverImageObject = childLegacy.gameObject;
            }
        }

        if (legacyGameOverImageObject != null && legacyGameOverImageObject.activeSelf)
            legacyGameOverImageObject.SetActive(false);

        if (legacyGameOverOverlayImage != null && legacyGameOverOverlayImage.enabled)
            legacyGameOverOverlayImage.enabled = false;
    }

    private void EnsureBgmSystem()
    {
        if (bgmSource == null)
        {
            Transform existing = transform.Find("UI_BGM_Source");
            if (existing != null)
                bgmSource = existing.GetComponent<AudioSource>();
        }

        if (bgmSource == null)
        {
            GameObject go = new GameObject("UI_BGM_Source", typeof(AudioSource));
            go.transform.SetParent(transform, false);
            bgmSource = go.GetComponent<AudioSource>();
        }

        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.priority = 64;

        if (usualBgmClip == null)
        {
            usualBgmClip = Resources.Load<AudioClip>(usualBgmResourcePath);
            if (usualBgmClip == null)
                usualBgmClip = Resources.Load<AudioClip>("Music/usual");
        }

        if (bossBgmClip == null)
        {
            bossBgmClip = Resources.Load<AudioClip>(bossBgmResourcePath);
            if (bossBgmClip == null)
                bossBgmClip = Resources.Load<AudioClip>("Music/boss");
        }
    }

    private void UpdateBgmByBossState(bool bossVisible)
    {
        EnsureBgmSystem();
        if (bgmSource == null)
            return;

        if (bossVisible)
        {
            if (bossBgmClip == null)
                return;

            if (bgmSource.clip != bossBgmClip)
            {
                bgmSource.clip = bossBgmClip;
                bgmSource.volume = bossBgmVolume;
                bgmSource.Play();
            }
            else if (!bgmSource.isPlaying)
            {
                bgmSource.volume = bossBgmVolume;
                bgmSource.Play();
            }

            return;
        }

        if (usualBgmClip == null)
            return;

        if (bgmSource.clip != usualBgmClip)
        {
            bgmSource.clip = usualBgmClip;
            bgmSource.volume = usualBgmVolume;
            bgmSource.Play();
        }
        else if (!bgmSource.isPlaying)
        {
            bgmSource.volume = usualBgmVolume;
            bgmSource.Play();
        }

    }

    public void ShowVictory(string settlementTimeText = null)
    {
        if (IsVictory || IsGameOver)
            return;
        IsVictory = true;
        victoryAwaitingContinue = false;
        if (CoinWallet.Instance != null)
            CoinWallet.Instance.SetLocked(true);
        DropCounterBoard.SetLocked(true);
        GamePause.SetShopOpen(false);
        Time.timeScale = 0f;
        string shownTime = string.IsNullOrEmpty(settlementTimeText)
            ? "用时：" + GetElapsedTimeText()
            : settlementTimeText;
        BuildVictoryOverlay(shownTime);
    }

    public void MarkVictorySettlementShown()
    {
        IsVictory = true;
        victoryAwaitingContinue = false;
        if (CoinWallet.Instance != null)
            CoinWallet.Instance.SetLocked(true);
        DropCounterBoard.SetLocked(true);
        GamePause.SetShopOpen(false);
        RemoveVictoryOverlay();
    }

    public void MarkGameOverSettlementShown()
    {
        IsGameOver = true;
        victoryAwaitingContinue = false;
        if (CoinWallet.Instance != null)
            CoinWallet.Instance.SetLocked(true);
        DropCounterBoard.SetLocked(true);
        GamePause.SetShopOpen(false);
        RemoveVictoryOverlay();
    }

    public bool TryTriggerDebugVictorySettlement()
    {
        if (IsGameOver || IsVictory)
            return false;

        if (GamePause.IsShopOpen)
            return true;

        LevelManager levelManager = LevelManager.Instance != null ? LevelManager.Instance : FindObjectOfType<LevelManager>();
        if (levelManager == null)
        {
            ShowVictory();
            return true;
        }

        return levelManager.TryShowVictorySettlement(true);
    }

    public void NotifyBossDefeated(MonsterWorldKind worldKind)
    {
        if (!defeatedBossWorlds.Add(worldKind))
            return;

        if (defeatedBossWorlds.Count >= 3)
        {
            LevelManager levelManager = LevelManager.Instance != null ? LevelManager.Instance : FindObjectOfType<LevelManager>();
            if (levelManager != null)
                levelManager.TryShowVictorySettlement(false);
            else
                ShowVictory();
        }
    }

    private void HandleVictoryContinueInput()
    {
        if (!victoryAwaitingContinue)
            return;

        if (!Input.anyKeyDown)
            return;

        ContinueAfterVictory();
    }

    private void ContinueAfterVictory()
    {
        victoryAwaitingContinue = false;
        IsVictory = false;
        Time.timeScale = 1f;
        if (CoinWallet.Instance != null)
            CoinWallet.Instance.SetLocked(false);
        DropCounterBoard.SetLocked(false);
        RemoveVictoryOverlay();
    }

    private void RemoveVictoryOverlay()
    {
        if (victoryPanel != null)
            Destroy(victoryPanel);
        victoryPanel = null;
    }

    private void BuildVictoryOverlay(string timeTextValue)
    {
        RemoveVictoryOverlay();

        Canvas c = runtimeHudCanvas != null ? runtimeHudCanvas : FindObjectOfType<Canvas>();
        if (c == null)
            return;

        victoryPanel = new GameObject("VictoryPanel", typeof(RectTransform), typeof(Image));
        victoryPanel.transform.SetParent(c.transform, false);
        RectTransform rt = victoryPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        victoryPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        float imageCenterY = 120f;
        float imageBottomY = imageCenterY - 160f;

        Sprite congratsSprite = Resources.Load<Sprite>(victoryImageResourcePath);
        if (congratsSprite != null)
        {
            GameObject imageGo = new GameObject("CongratulationsImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageGo.transform.SetParent(victoryPanel.transform, false);
            RectTransform imageRt = imageGo.GetComponent<RectTransform>();
            imageRt.anchorMin = new Vector2(0.5f, 0.5f);
            imageRt.anchorMax = new Vector2(0.5f, 0.5f);
            imageRt.pivot = new Vector2(0.5f, 0.5f);
            imageRt.anchoredPosition = new Vector2(0f, imageCenterY);

            Vector2 sourceSize = congratsSprite.rect.size;
            float widthLimit = Mathf.Max(200f, victoryImageMaxSize.x);
            float heightLimit = Mathf.Max(120f, victoryImageMaxSize.y);
            float scale = Mathf.Min(widthLimit / sourceSize.x, heightLimit / sourceSize.y, 1f);
            Vector2 scaledSize = sourceSize * scale;
            imageRt.sizeDelta = scaledSize;
            imageBottomY = imageCenterY - scaledSize.y * 0.5f;

            Image image = imageGo.GetComponent<Image>();
            image.sprite = congratsSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
        else
        {
            GameObject fallbackTitleGo = new GameObject("CongratulationsText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            fallbackTitleGo.transform.SetParent(victoryPanel.transform, false);
            RectTransform fallbackRt = fallbackTitleGo.GetComponent<RectTransform>();
            fallbackRt.anchorMin = new Vector2(0.5f, 0.5f);
            fallbackRt.anchorMax = new Vector2(0.5f, 0.5f);
            fallbackRt.pivot = new Vector2(0.5f, 0.5f);
            fallbackRt.anchoredPosition = new Vector2(0f, imageCenterY);
            fallbackRt.sizeDelta = new Vector2(900f, 120f);
            Text fallbackTitle = fallbackTitleGo.GetComponent<Text>();
            fallbackTitle.font = font;
            fallbackTitle.fontSize = 64;
            fallbackTitle.alignment = TextAnchor.MiddleCenter;
            fallbackTitle.color = Color.white;
            fallbackTitle.text = "Congratulations";
            imageBottomY = imageCenterY - 60f;
        }

        GameObject timeGo = new GameObject("Time", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        timeGo.transform.SetParent(victoryPanel.transform, false);
        RectTransform timeRt = timeGo.GetComponent<RectTransform>();
        timeRt.anchorMin = new Vector2(0.5f, 0.5f);
        timeRt.anchorMax = new Vector2(0.5f, 0.5f);
        timeRt.pivot = new Vector2(0.5f, 0.5f);
        timeRt.anchoredPosition = new Vector2(0f, Mathf.Max(-420f, imageBottomY - 72f));
        timeRt.sizeDelta = new Vector2(1000f, 96f);
        Text timeText = timeGo.GetComponent<Text>();
        timeText.font = font;
        timeText.fontSize = 50;
        timeText.alignment = TextAnchor.MiddleCenter;
        timeText.color = new Color(1f, 0.95f, 0.82f, 1f);
        timeText.text = string.IsNullOrEmpty(timeTextValue) ? ("用时：" + GetElapsedTimeText()) : timeTextValue;

        victoryPanel.transform.SetAsLastSibling();
    }

    private string GetElapsedTimeText()
    {
        float elapsed = Mathf.Max(0f, Time.realtimeSinceStartup - sessionStartRealtime);
        int totalSeconds = Mathf.FloorToInt(elapsed);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        return minutes.ToString("00") + ":" + seconds.ToString("00");
    }

}




