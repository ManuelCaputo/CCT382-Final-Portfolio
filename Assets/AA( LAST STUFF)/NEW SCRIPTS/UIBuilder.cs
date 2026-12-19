// UIBuilder.cs
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Events;
using UnityEngine.UI;

// Small helpers so menus can be built in code (no manual Canvas setup).
public static class UIBuilder
{
    public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent)
    {
        EnsureEventSystem();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    // Buttons need an EventSystem. Scenes without one get one automatically.
    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
    }

    // A rectangle centred on the screen (position is an offset from the centre).
    public static RectTransform Panel(Transform parent, string name, Color color, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        Center(rect, size, pos);
        go.GetComponent<Image>().color = color;
        return rect;
    }

    // A panel that covers the whole screen (backgrounds, dimming).
    public static RectTransform FullScreen(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return rect;
    }

    public static TMP_Text Text(Transform parent, string text, float fontSize, TextAlignmentOptions align,
                                Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Center(go.GetComponent<RectTransform>(), size, pos);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button Button(Transform parent, string label, Vector2 pos, Vector2 size, UnityAction onClick,
                                out TMP_Text labelText)
    {
        var rect = Panel(parent, "Button", new Color(0.25f, 0.18f, 0.1f, 1f), size, pos);
        var button = rect.gameObject.AddComponent<Button>();

        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.85f, 0.6f);
        colors.pressedColor = new Color(0.8f, 0.6f, 0.3f);
        colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.8f);
        button.colors = colors;

        labelText = Text(rect, label, 28f, TextAlignmentOptions.Center, Vector2.zero, size);
        if (onClick != null) button.onClick.AddListener(onClick);
        return button;
    }

    static void Center(RectTransform rect, Vector2 size, Vector2 pos)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = pos;
    }
}