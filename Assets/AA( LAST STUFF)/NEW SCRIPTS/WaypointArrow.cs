// WaypointArrow.cs  (put on an empty object; builds its own arrow at the top of the screen)
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaypointArrow : MonoBehaviour
{
    [Tooltip("Leave empty to point at the Carriage.")]
    public Transform target;
    [Tooltip("The arrow hides when the player is closer than this.")]
    public float hideWithin = 5f;
    [Tooltip("Offset from the centre of the screen (the screen is 1920x1080).")]
    public Vector2 screenPosition = new Vector2(0f, 400f);
    public Vector2 arrowSize = new Vector2(70f, 70f);
    public Color color = new Color(1f, 0.85f, 0.2f);
    public bool showDistance = true;

    RectTransform arrow;
    TMP_Text label;
    Transform player;

    void Awake()
    {
        var canvas = UIBuilder.CreateCanvas("ArrowCanvas", 15, transform);

        arrow = UIBuilder.Panel(canvas.transform, "Arrow", color, arrowSize, screenPosition);
        var img = arrow.GetComponent<Image>();
        img.sprite = MakeTriangle();
        img.raycastTarget = false;

        label = UIBuilder.Text(canvas.transform, "", 32f, TextAlignmentOptions.Center,
                               screenPosition + new Vector2(0f, -65f), new Vector2(500f, 50f));
        label.color = color;
    }

    void Update()
    {
        Transform t = target != null ? target : (Carriage.Instance != null ? Carriage.Instance.transform : null);

        if (player == null)
        {
            var rev = FindFirstObjectByType<Revolver>();
            if (rev != null) player = rev.transform;
        }

        bool show = t != null && player != null && Camera.main != null
                    && !PlayerControlLock.IsLocked
                    && GameSession.Instance != null && !GameSession.Instance.GameFinished;

        Vector3 toTarget = Vector3.zero;
        if (show)
        {
            toTarget = t.position - player.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < hideWithin) show = false;
        }

        arrow.gameObject.SetActive(show);
        label.gameObject.SetActive(show && showDistance);
        if (!show) return;

        // Angle between where the camera looks and the direction to the target.
        Vector3 camForward = Camera.main.transform.forward;
        camForward.y = 0f;
        float angle = Vector3.SignedAngle(camForward, toTarget, Vector3.up);
        arrow.localEulerAngles = new Vector3(0f, 0f, -angle);   // 0 = target straight ahead

        if (showDistance) label.text = $"Carriage  {Mathf.RoundToInt(toTarget.magnitude)} m";
    }

    // A white upward-pointing triangle drawn in code, so no image asset is needed.
    static Sprite MakeTriangle()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            float halfWidth = (size * 0.5f) * (1f - y / (float)size);   // narrow at the top
            for (int x = 0; x < size; x++)
            {
                bool inside = Mathf.Abs(x - (size - 1) * 0.5f) <= halfWidth;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}