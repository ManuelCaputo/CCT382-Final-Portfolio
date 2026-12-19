// BaseCamp.cs  (put on the carriage copy in the NIGHT scene)
using System;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class BaseCamp : MonoBehaviour
{
    public static BaseCamp Instance { get; private set; }

    [Header("Health")]
    [Tooltip("Max health before the Base Camp Durability upgrade.")]
    public float baseMaxHealth = 500f;

    [Header("Health bar (built automatically)")]
    public bool showBar = true;
    public Vector2 barSize = new Vector2(700f, 34f);
    [Tooltip("Offset from the top-centre of the screen.")]
    public Vector2 barPosition = new Vector2(0f, -30f);
    public Color fullColor = new Color(0.3f, 0.7f, 1f);
    public Color lowColor = new Color(0.9f, 0.15f, 0.15f);
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.65f);
    public float barSmooth = 10f;

    public float MaxHealth { get; private set; }
    public float Health { get; private set; }
    public bool IsDestroyed { get; private set; }
    public Vector3 Center => bounds.center;

    public event Action Damaged;
    public event Action Destroyed;

    Bounds bounds;
    RectTransform fillRect;
    Image fillImage;
    TMP_Text label;
    float displayed = 1f;

    void Awake()
    {
        Instance = this;

        // The durability upgrade is applied here, so every night starts with full (upgraded) health.
        float mult = GameSession.Instance != null ? GameSession.Instance.BaseHealthMultiplier : 1f;
        MaxHealth = baseMaxHealth * mult;
        Health = MaxHealth;

        ComputeBounds();
        if (showBar) BuildBar();
        UpdateLabel();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void ComputeBounds()
    {
        var cols = GetComponentsInChildren<Collider>();
        if (cols.Length > 0)
        {
            bounds = cols[0].bounds;
            for (int i = 1; i < cols.Length; i++) bounds.Encapsulate(cols[i].bounds);
            return;
        }

        var rends = GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            bounds = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) bounds.Encapsulate(rends[i].bounds);
            return;
        }

        bounds = new Bounds(transform.position, Vector3.one * 2f);
    }

    public void TakeDamage(float amount)
    {
        if (IsDestroyed || amount <= 0f) return;

        Health = Mathf.Max(0f, Health - amount);
        Damaged?.Invoke();
        UpdateLabel();

        if (Health <= 0f)
        {
            IsDestroyed = true;
            Destroyed?.Invoke();
        }
    }

    // Horizontal distance from a point to the edge of the camp (so big camps work).
    public float DistanceFrom(Vector3 position)
    {
        Vector3 d = bounds.ClosestPoint(position) - position;
        d.y = 0f;
        return d.magnitude;
    }

    // A walkable point next to the camp for monsters to run to.
    public Vector3 ApproachPoint(Vector3 from)
    {
        Vector3 closest = bounds.ClosestPoint(from);
        return NavMesh.SamplePosition(closest, out NavMeshHit hit, 8f, NavMesh.AllAreas) ? hit.position : closest;
    }

    void Update()
    {
        if (fillRect == null) return;

        float target = MaxHealth > 0f ? Health / MaxHealth : 0f;
        displayed = Mathf.Lerp(displayed, target, 1f - Mathf.Exp(-barSmooth * Time.deltaTime));
        ApplyBar(displayed);
    }

    void BuildBar()
    {
        var canvas = UIBuilder.CreateCanvas("CampBarCanvas", 20, transform);

        var bg = UIBuilder.Panel(canvas.transform, "CampBarBackground", backgroundColor, barSize, Vector2.zero);
        bg.anchorMin = bg.anchorMax = bg.pivot = new Vector2(0.5f, 1f);
        bg.anchoredPosition = barPosition;

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg, false);
        fillRect = fill.GetComponent<RectTransform>();
        fillImage = fill.GetComponent<Image>();

        label = UIBuilder.Text(bg, "", 24f, TextAlignmentOptions.Center, Vector2.zero, barSize);
        ApplyBar(1f);
    }

    void ApplyBar(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(fraction, 1f);
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        fillImage.color = Color.Lerp(lowColor, fullColor, fraction);
    }

    void UpdateLabel()
    {
        if (label != null) label.text = $"CARRIAGE  {Mathf.CeilToInt(Health)} / {Mathf.CeilToInt(MaxHealth)}";
    }

    [ContextMenu("Debug: Damage camp by 100")]
    void DebugDamage() => TakeDamage(100f);
}