
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TownHint : MonoBehaviour
{
    [Header("Text")]
    [TextArea(2, 4)]
    public string message = "Talk to the Sheriff first to see what upgrades he has.";
    [Tooltip("Adds a second line showing how much money the player has.")]
    public bool showMoney = true;
    public float fontSize = 40f;

    [Header("Layout")]
    public Vector2 boxSize = new Vector2(600f, 150f);
    [Tooltip("Gap from the left and bottom edges of the screen.")]
    public Vector2 margin = new Vector2(40f, 40f);
    public Color boxColor = new Color(0.1f, 0.06f, 0.03f, 0.8f);
    public Color textColor = Color.white;
    public float fadeSpeed = 4f;

    CanvasGroup group;
    TextMeshProUGUI label;
    int opensAtStart;
    bool dismissed;
    int shownMoney = -1;

    void Start()
    {
        // Remember how many times the shop had been opened when this scene loaded.
        opensAtStart = ShopUI.OpenCount;
        Build();
    }

    void Build()
    {
        // Sorting order 40 keeps it under the shop (50).
        Canvas canvas = UIBuilder.CreateCanvas("TownHintCanvas", 40, transform);

        var boxGo = new GameObject(
            "HintBox",
            typeof(RectTransform),
            typeof(Image),
            typeof(CanvasGroup)
        );

        boxGo.transform.SetParent(canvas.transform, false);

        var rect = boxGo.GetComponent<RectTransform>();

        // Position in the bottom-left corner.
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.sizeDelta = boxSize;
        rect.anchoredPosition = margin;

        var image = boxGo.GetComponent<Image>();
        image.color = boxColor;
        image.raycastTarget = false;

        group = boxGo.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var textGo = new GameObject(
            "HintText",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        textGo.transform.SetParent(boxGo.transform, false);

        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(30f, 10f);
        textRect.offsetMax = new Vector2(-30f, -10f);

        label = textGo.GetComponent<TextMeshProUGUI>();
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Left;
        label.color = textColor;
        label.raycastTarget = false;

        RefreshText();
    }

    void RefreshText()
    {
        string text = message;

        var session = GameSession.Instance;

        if (showMoney && session != null)
        {
            text += "\nYou have $" + session.Money;
            shownMoney = session.Money;
        }

        label.text = text;
    }

    void Update()
    {
        if (group == null) return;

        // Once the shop has been opened this visit, dismiss the hint.
        if (!dismissed && ShopUI.OpenCount > opensAtStart)
            dismissed = true;

        // Fade out while any menu is open.
        bool show = !dismissed && !PlayerControlLock.IsLocked;

        group.alpha = Mathf.MoveTowards(
            group.alpha,
            show ? 1f : 0f,
            fadeSpeed * Time.unscaledDeltaTime
        );

        // Keep the money display updated.
        if (!dismissed &&
            showMoney &&
            GameSession.Instance != null &&
            GameSession.Instance.Money != shownMoney)
        {
            RefreshText();
        }
    }
}
