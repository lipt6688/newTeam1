using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameplayHintOverlay : MonoBehaviour
{
    private enum HintCloseMode
    {
        Timed,
        UntilKey,
    }

    private struct HintMessage
    {
        public readonly string text;
        public readonly float duration;
        public readonly HintCloseMode closeMode;
        public readonly KeyCode primaryKey;
        public readonly KeyCode secondaryKey;

        public HintMessage(string text, float duration)
        {
            this.text = text;
            this.duration = duration;
            closeMode = HintCloseMode.Timed;
            primaryKey = KeyCode.None;
            secondaryKey = KeyCode.None;
        }

        public HintMessage(string text, KeyCode primaryKey, KeyCode secondaryKey = KeyCode.None)
        {
            this.text = text;
            duration = 0f;
            closeMode = HintCloseMode.UntilKey;
            this.primaryKey = primaryKey;
            this.secondaryKey = secondaryKey;
        }
    }

    public static GameplayHintOverlay Instance { get; private set; }

    private static bool sprintHintShown;
    private static bool stealthHintShown;
    private static bool blinkHintShown;
    private static bool shopHintShown;
    private static bool weaponSwitchHintShown;
    private static bool weaponSwitchHintPending;
    private static KeyCode pendingWeaponKey = KeyCode.None;

    private readonly Queue<HintMessage> queue = new Queue<HintMessage>();
    private Canvas canvas;
    private GameObject panel;
    private Text hintText;
    private Coroutine playCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureUi();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void EnsureExists()
    {
        if (Instance != null)
            return;

        GameObject root = GameObject.Find("GameplayHintOverlay");
        if (root == null)
            root = new GameObject("GameplayHintOverlay");

        if (root.GetComponent<GameplayHintOverlay>() == null)
            root.AddComponent<GameplayHintOverlay>();
    }

    public static void TryShowSprintHintOnFreshStart()
    {
        if (sprintHintShown)
            return;

        sprintHintShown = true;
        stealthHintShown = true;
        blinkHintShown = true;

        EnsureExists();
        // Timed hints so gameplay is never blocked waiting for keys (Input issues / invisible UI look like a freeze).
        Instance.Enqueue(new HintMessage("Shift：冲刺　E：潜行　R：闪现（可在设置里改键）", 6.5f));

        if (Instance.playCoroutine == null)
            Instance.playCoroutine = Instance.StartCoroutine(Instance.PlayQueue());
    }

    public static void NotifyCoinCount(int coins)
    {
        if (shopHintShown || coins < 10)
            return;

        shopHintShown = true;
        ShowHintUntilKey("You have 10+ coins. Press G to open the shop.", KeyCode.G);
    }

    public static void QueueWeaponSwitchHint(KeyCode keyCode)
    {
        if (weaponSwitchHintShown)
            return;

        weaponSwitchHintPending = true;
        pendingWeaponKey = keyCode;
    }

    public static void NotifyShopClosed()
    {
        if (!weaponSwitchHintPending || weaponSwitchHintShown)
            return;

        weaponSwitchHintPending = false;
        weaponSwitchHintShown = true;

        string keyLabel = KeyCodeToLabel(pendingWeaponKey);
        ShowHintUntilKey("Weapon unlocked. Press " + keyLabel + " to switch weapon.", pendingWeaponKey);
        pendingWeaponKey = KeyCode.None;
    }

    public static void ShowHint(string message, float duration)
    {
        if (string.IsNullOrEmpty(message))
            return;

        EnsureExists();
        Instance.Enqueue(new HintMessage(message, Mathf.Max(1.5f, duration)));
    }

    public static void ShowHintUntilKey(string message, KeyCode key, KeyCode secondaryKey = KeyCode.None)
    {
        if (string.IsNullOrEmpty(message) || key == KeyCode.None)
            return;

        EnsureExists();
        Instance.Enqueue(new HintMessage(message, key, secondaryKey));
    }

    private void Enqueue(HintMessage message)
    {
        queue.Enqueue(message);
        if (playCoroutine == null)
            playCoroutine = StartCoroutine(PlayQueue());
    }

    private IEnumerator PlayQueue()
    {
        while (queue.Count > 0)
        {
            HintMessage message = queue.Dequeue();
            EnsureUi();

            if (hintText != null)
                hintText.text = message.text;
            if (panel != null)
            {
                panel.SetActive(true);
                panel.transform.SetAsLastSibling();
            }

            if (message.closeMode == HintCloseMode.UntilKey)
            {
                while (!IsDismissKeyPressed(message.primaryKey, message.secondaryKey))
                    yield return null;
            }
            else
            {
                yield return new WaitForSecondsRealtime(message.duration);
            }

            if (panel != null)
                panel.SetActive(false);

            yield return new WaitForSecondsRealtime(0.12f);
        }

        playCoroutine = null;
    }

    private void EnsureUi()
    {
        if (canvas == null)
        {
            canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null)
                canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 8000;

            CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();
        }

        if (panel != null && hintText != null)
            return;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        panel = new GameObject("HintPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(transform, false);

        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0f);
        panelRt.anchorMax = new Vector2(0.5f, 0f);
        panelRt.pivot = new Vector2(0.5f, 0f);
        panelRt.anchoredPosition = new Vector2(0f, 84f);
        panelRt.sizeDelta = new Vector2(860f, 56f);

        Image bg = panel.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.72f);

        GameObject textGo = new GameObject("HintText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textGo.transform.SetParent(panel.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(18f, 6f);
        textRt.offsetMax = new Vector2(-18f, -6f);

        hintText = textGo.GetComponent<Text>();
        hintText.font = font;
        hintText.fontSize = 24;
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.color = new Color(1f, 0.94f, 0.78f, 1f);

        panel.SetActive(false);
    }

    private static string KeyCodeToLabel(KeyCode keyCode)
    {
        string keyName = keyCode.ToString();
        if (keyName.StartsWith("Alpha"))
            return keyName.Replace("Alpha", string.Empty);
        return keyName;
    }

    private static bool IsDismissKeyPressed(KeyCode primaryKey, KeyCode secondaryKey)
    {
        if (primaryKey != KeyCode.None && Input.GetKeyDown(primaryKey))
            return true;
        if (secondaryKey != KeyCode.None && Input.GetKeyDown(secondaryKey))
            return true;
        return false;
    }
}
