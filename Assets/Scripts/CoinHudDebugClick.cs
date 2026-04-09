using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vampire;

public class CoinHudDebugClick : MonoBehaviour, IPointerClickHandler
{
    private const int DebugCoinsPerClick = 50;
    private const int DebugExpPerClick = 50;

    private RectTransform cachedRectTransform;

    public static void EnsureBound(Text targetText)
    {
        if (targetText == null)
            return;

        if (targetText.GetComponent<CoinHudDebugClick>() == null)
            targetText.gameObject.AddComponent<CoinHudDebugClick>();
    }

    private void Awake()
    {
        cachedRectTransform = transform as RectTransform;
        EnsureEventSystem();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (cachedRectTransform == null)
            cachedRectTransform = transform as RectTransform;
        if (cachedRectTransform == null)
            return;

        Vector2 localPoint;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                cachedRectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out localPoint))
        {
            return;
        }

        Rect rect = cachedRectTransform.rect;
        float normalizedX = rect.width > 0.01f
            ? Mathf.Clamp01((localPoint.x - rect.xMin) / rect.width)
            : 0f;

        if (normalizedX <= 0.55f)
        {
            if (CoinWallet.Instance != null)
                CoinWallet.Instance.AddCoins(DebugCoinsPerClick);
            return;
        }

        DropCounterBoard.AddExp(DebugExpPerClick);
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null)
            return;

        GameObject eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Object.DontDestroyOnLoad(eventSystemGo);
    }
}
