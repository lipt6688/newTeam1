using UnityEngine;
using UnityEngine.UI;

public class CoinHudPresenter : MonoBehaviour
{
    private Canvas rootCanvas;
    private Text coinText;
    private Image staminaFill;
    private RectTransform staminaFillRect;
    private float staminaFillMaxWidth = 330f;
    private PlayerMovement trackedMovement;

    private void Start()
    {
        EnsureHud();
    }

    private void Update()
    {
        EnsureHud();
        RefreshStaminaBar();
    }

    public void EnsureHud()
    {
        if (coinText != null)
            return;

        rootCanvas = FindRootCanvas();
        if (rootCanvas == null)
            return;

        GameObject existing = GameObject.Find("CoinHudBar");
        if (existing != null)
        {
            coinText = existing.GetComponent<Text>();
            if (coinText != null)
            {
                coinText.transform.SetParent(rootCanvas.transform, false);
                CoinHud.Bind(coinText);
                EnsureStaminaBar(rootCanvas.transform, font: null);
                return;
            }
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject hud = new GameObject("CoinHudBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
        hud.transform.SetParent(rootCanvas.transform, false);

        RectTransform rt = hud.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(20f, -18f);
        rt.sizeDelta = new Vector2(340f, 48f);

        coinText = hud.GetComponent<Text>();
        coinText.font = font;
        coinText.fontSize = 30;
        coinText.alignment = TextAnchor.MiddleLeft;
        coinText.color = Color.white;
        coinText.horizontalOverflow = HorizontalWrapMode.Overflow;
        coinText.text = "Coins 0    EXP 0";

        Outline outline = hud.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        CoinHud.Bind(coinText);
        EnsureStaminaBar(rootCanvas.transform, font);
    }

    private void EnsureStaminaBar(Transform parent, Font font)
    {
        if (staminaFill != null)
        {
            ConfigureStaminaFillRect();
            return;
        }

        GameObject existingRoot = GameObject.Find("StaminaHudRoot");
        if (existingRoot != null)
        {
            Transform existingFill = existingRoot.transform.Find("BarBg/Fill");
            if (existingFill != null)
            {
                staminaFill = existingFill.GetComponent<Image>();
                staminaFillRect = existingFill.GetComponent<RectTransform>();
                existingRoot.transform.SetParent(parent, false);
                ConfigureStaminaFillRect();
                return;
            }
        }

        GameObject root = new GameObject("StaminaHudRoot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        root.transform.SetParent(parent, false);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(0f, 1f);
        rootRt.pivot = new Vector2(0f, 1f);
        rootRt.anchoredPosition = new Vector2(20f, -66f);
        rootRt.sizeDelta = new Vector2(340f, 24f);

        Image rootImage = root.GetComponent<Image>();
        rootImage.color = new Color(0f, 0f, 0f, 0.55f);

        Outline rootOutline = root.GetComponent<Outline>();
        rootOutline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        rootOutline.effectDistance = new Vector2(1f, -1f);

        GameObject barBg = new GameObject("BarBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barBg.transform.SetParent(root.transform, false);
        RectTransform bgRt = barBg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0f);
        bgRt.anchorMax = new Vector2(1f, 1f);
        bgRt.offsetMin = new Vector2(4f, 4f);
        bgRt.offsetMax = new Vector2(-4f, -4f);
        Image bgImage = barBg.GetComponent<Image>();
        bgImage.color = new Color(0.15f, 0.12f, 0.06f, 0.95f);

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(barBg.transform, false);
        staminaFillRect = fill.GetComponent<RectTransform>();
        staminaFillRect.anchorMin = new Vector2(0f, 0f);
        staminaFillRect.anchorMax = new Vector2(0f, 1f);
        staminaFillRect.pivot = new Vector2(0f, 0.5f);
        staminaFillRect.anchoredPosition = new Vector2(1f, 0f);
        staminaFillRect.sizeDelta = new Vector2(staminaFillMaxWidth, -2f);

        staminaFill = fill.GetComponent<Image>();
        staminaFill.type = Image.Type.Simple;
        staminaFill.color = new Color(1f, 0.86f, 0.18f, 0.98f);
        ConfigureStaminaFillRect();
    }

    private void RefreshStaminaBar()
    {
        if (staminaFill == null || staminaFillRect == null)
            return;

        if (trackedMovement == null || !trackedMovement.isActiveAndEnabled)
            trackedMovement = ResolvePlayerMovement();

        float normalized = trackedMovement != null ? trackedMovement.GetStaminaNormalized() : 1f;
        float clamped = Mathf.Clamp01(normalized);
        staminaFillRect.sizeDelta = new Vector2(staminaFillMaxWidth * clamped, staminaFillRect.sizeDelta.y);
    }

    private void ConfigureStaminaFillRect()
    {
        if (staminaFillRect == null)
            return;

        RectTransform bgRt = staminaFillRect.parent as RectTransform;
        if (bgRt != null)
            staminaFillMaxWidth = Mathf.Max(60f, bgRt.rect.width - 2f);

        staminaFillRect.anchorMin = new Vector2(0f, 0f);
        staminaFillRect.anchorMax = new Vector2(0f, 1f);
        staminaFillRect.pivot = new Vector2(0f, 0.5f);
        staminaFillRect.anchoredPosition = new Vector2(1f, 0f);
        staminaFillRect.sizeDelta = new Vector2(staminaFillMaxWidth, -2f);
    }

    private static PlayerMovement ResolvePlayerMovement()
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

    private static Canvas FindRootCanvas()
    {
        GameObject runtime = GameObject.Find("RuntimeHudOverlayCanvas");
        if (runtime != null)
        {
            Canvas canvas = runtime.GetComponent<Canvas>();
            if (canvas != null)
                return canvas;
        }

        return FindObjectOfType<Canvas>();
    }
}