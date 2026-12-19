// MoneyHUD.cs  (put on an empty object; builds its own text in the top-right corner)
using TMPro;
using UnityEngine;

public class MoneyHUD : MonoBehaviour
{
    TMP_Text text;

    void Awake()
    {
        var canvas = UIBuilder.CreateCanvas("MoneyCanvas", 20, transform);
        text = UIBuilder.Text(canvas.transform, "", 44f, TextAlignmentOptions.Right, Vector2.zero, new Vector2(500f, 70f));

        // Pin to the top-right corner.
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -30f);
        text.color = new Color(1f, 0.9f, 0.3f);
    }

    void OnEnable()
    {
        if (GameSession.Instance != null) GameSession.Instance.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (GameSession.Instance != null) GameSession.Instance.Changed -= Refresh;
    }

    void Refresh()
    {
        if (text != null && GameSession.Instance != null)
            text.text = $"${GameSession.Instance.Money}";
    }
}