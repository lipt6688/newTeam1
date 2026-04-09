using UnityEngine;
using UnityEngine.UI;
using Vampire;

public class KingCityCoordinateHud : MonoBehaviour
{
    [SerializeField] private Vector2 uiOffset = new Vector2(24f, 18f);
    [SerializeField] private float gateOutsideDistance = 1.6f;

    private Text text;
    private RectTransform textRect;
    private WorldMapCoordinator coordinator;
    private Transform playerTransform;
    private Rigidbody2D playerRb;

    private static readonly MonsterWorldKind[] LineWorlds =
    {
        MonsterWorldKind.Fire,
        MonsterWorldKind.Grass,
        MonsterWorldKind.Ice
    };

    public void Init(WorldMapCoordinator worldMapCoordinator)
    {
        coordinator = worldMapCoordinator;
    }

    private void Update()
    {
        EnsureText();
        if (text == null)
            return;

        ResolvePlayer();
        HandleTeleportClick();

        if (coordinator == null)
        {
            text.text = "King City: --";
            return;
        }

        Vector2 f = coordinator.GetKingCityCenterWorld(MonsterWorldKind.Fire);
        Vector2 g = coordinator.GetKingCityCenterWorld(MonsterWorldKind.Grass);
        Vector2 i = coordinator.GetKingCityCenterWorld(MonsterWorldKind.Ice);

        text.text =
            $"Fire King City: ({f.x:0.0}, {f.y:0.0})\n" +
            $"Grass King City: ({g.x:0.0}, {g.y:0.0})\n" +
            $"Ice King City: ({i.x:0.0}, {i.y:0.0})";
    }

    private void ResolvePlayer()
    {
        if (playerTransform != null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return;

        playerTransform = player.transform;
        playerRb = player.GetComponent<Rigidbody2D>();
    }

    private void HandleTeleportClick()
    {
        if (!Input.GetMouseButtonDown(0) || coordinator == null || textRect == null)
            return;

        Canvas canvas = text != null ? text.canvas : null;
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(textRect, Input.mousePosition, eventCamera, out Vector2 localPoint))
            return;

        Rect rect = textRect.rect;
        if (localPoint.x < rect.xMin || localPoint.x > rect.xMax || localPoint.y < rect.yMin || localPoint.y > rect.yMax)
            return;

        float lineHeight = rect.height / 3f;
        if (lineHeight <= 0.01f)
            return;

        float yFromTop = rect.yMax - localPoint.y;
        int lineIndex = Mathf.Clamp(Mathf.FloorToInt(yFromTop / lineHeight), 0, 2);
        TeleportToKingCityGate(LineWorlds[lineIndex]);
    }

    private void TeleportToKingCityGate(MonsterWorldKind world)
    {
        if (playerTransform == null || coordinator == null)
            return;

        Rect inner = coordinator.GetKingCityInnerRectWorld(world, 0f);
        float gateX = (inner.xMin + inner.xMax) * 0.5f;
        float gateY = inner.yMin - Mathf.Max(0.5f, gateOutsideDistance);
        Vector2 target = new Vector2(gateX, gateY);

        if (playerRb != null)
        {
            playerRb.position = target;
            playerRb.velocity = Vector2.zero;
        }

        Vector3 p = playerTransform.position;
        playerTransform.position = new Vector3(target.x, target.y, p.z);
    }

    private void EnsureText()
    {
        if (text != null)
            return;

        Canvas canvas = FindRuntimeHudOrAnyCanvas();
        if (canvas == null)
            return;

        GameObject existing = GameObject.Find("KingCityCoordinateText");
        if (existing != null)
        {
            text = existing.GetComponent<Text>();
            textRect = existing.GetComponent<RectTransform>();
            if (text != null)
                return;
        }

        GameObject go = new GameObject("KingCityCoordinateText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = uiOffset;
        rt.sizeDelta = new Vector2(320f, 90f);
        textRect = rt;

        text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 18;
        text.alignment = TextAnchor.LowerLeft;
        text.color = new Color(1f, 1f, 1f, 0.95f);
        text.raycastTarget = true;
        text.text = "King City: --";

        if (textRect == null)
            textRect = text.GetComponent<RectTransform>();
    }

    private static Canvas FindRuntimeHudOrAnyCanvas()
    {
        GameObject runtime = GameObject.Find("RuntimeHudOverlayCanvas");
        if (runtime != null)
        {
            Canvas c = runtime.GetComponent<Canvas>();
            if (c != null)
                return c;
        }

        return FindObjectOfType<Canvas>();
    }
}
