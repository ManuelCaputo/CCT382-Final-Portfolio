// ShopUI.cs  (builds itself, no setup needed)
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ShopUI : MonoBehaviour
{
    static ShopUI instance;

    public static int OpenCount { get; private set; }

    public static void Open()
    {
        if (instance == null) instance = new GameObject("ShopUI").AddComponent<ShopUI>();
        instance.Show();
        OpenCount++;
    }

    struct Row
    {
        public UpgradeType type;
        public TMP_Text desc;
        public Button button;
        public TMP_Text buttonLabel;
    }

    GameObject root;
    TMP_Text moneyText;
    Row[] rows;
    bool open;

    void Awake()
    {
        var canvas = UIBuilder.CreateCanvas("ShopCanvas", 50, transform);
        var panel = UIBuilder.Panel(canvas.transform, "Shop", new Color(0.12f, 0.08f, 0.04f, 0.95f),
                                    new Vector2(1200f, 760f), Vector2.zero);
        root = panel.gameObject;

        UIBuilder.Text(panel, "SHERIFF'S SHOP", 54f, TextAlignmentOptions.Center,
                       new Vector2(0f, 310f), new Vector2(1000f, 80f));
        moneyText = UIBuilder.Text(panel, "", 38f, TextAlignmentOptions.Center,
                                   new Vector2(0f, 240f), new Vector2(1000f, 60f));

        var types = new[] { UpgradeType.GunDamage, UpgradeType.BaseDurability, UpgradeType.HorseDuration };
        var names = new[] { "Gun Damage", "Base Camp Durability", "Horse Ability Duration" };
        rows = new Row[types.Length];

        for (int i = 0; i < types.Length; i++)
        {
            float y = 100f - i * 150f;
            UpgradeType type = types[i];   // copy for the button callback

            UIBuilder.Panel(panel, "RowBackground", new Color(1f, 1f, 1f, 0.06f), new Vector2(1100f, 130f), new Vector2(0f, y));
            UIBuilder.Text(panel, names[i], 36f, TextAlignmentOptions.Left,
                           new Vector2(-170f, y + 28f), new Vector2(700f, 50f));
            var desc = UIBuilder.Text(panel, "", 26f, TextAlignmentOptions.Left,
                                      new Vector2(-170f, y - 22f), new Vector2(700f, 50f));
            desc.color = new Color(0.85f, 0.8f, 0.7f);

            var button = UIBuilder.Button(panel, "", new Vector2(380f, y), new Vector2(300f, 80f),
                                          () => Buy(type), out TMP_Text label);
            rows[i] = new Row { type = type, desc = desc, button = button, buttonLabel = label };
        }

        UIBuilder.Button(panel, "CLOSE (Esc)", new Vector2(0f, -320f), new Vector2(300f, 70f), Hide, out _);

        root.SetActive(false);
    }

    void Update()
    {
        if (open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Hide();
    }

    void OnDestroy()
    {
        if (open && GameSession.Instance != null) GameSession.Instance.Changed -= Refresh;
    }

    void Show()
    {
        if (open) return;
        open = true;
        root.SetActive(true);
        PlayerControlLock.Lock();
        GameSession.Instance.Changed += Refresh;
        Refresh();
    }

    void Hide()
    {
        if (!open) return;
        open = false;
        root.SetActive(false);
        GameSession.Instance.Changed -= Refresh;
        PlayerControlLock.Unlock();
    }

    void Buy(UpgradeType type) => GameSession.Instance.TryBuy(type);

    void Refresh()
    {
        var gs = GameSession.Instance;
        moneyText.text = $"Money: ${gs.Money}";

        foreach (var r in rows)
        {
            bool owned = gs.Owns(r.type);
            bool afford = gs.CanAfford;

            r.desc.text = Describe(gs, r.type);
            r.button.interactable = !owned && afford;
            r.buttonLabel.text = owned ? "OWNED"
                               : afford ? $"BUY  ${gs.upgradeCost}"
                               : $"${gs.upgradeCost} - can't afford";
        }
    }

    static string Describe(GameSession gs, UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.GunDamage: return $"Revolver damage +{Pct(gs.gunDamageMultiplier)}%";
            case UpgradeType.BaseDurability: return $"Base camp max health +{Pct(gs.baseHealthMultiplier)}%";
            default: return $"Horse ride time +{Pct(gs.horseDurationMultiplier)}%";
        }
    }

    static int Pct(float multiplier) => Mathf.RoundToInt((multiplier - 1f) * 100f);
}