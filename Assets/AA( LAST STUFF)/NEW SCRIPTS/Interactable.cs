// Interactable.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Base class for anything the player uses with E (sheriff, carriage...).
public abstract class Interactable : MonoBehaviour
{
    [Tooltip("Text shown at the bottom of the screen when the player is close.")]
    public string prompt = "Press E to interact";
    [Tooltip("How close the player must be.")]
    public float range = 3f;

    public abstract void Interact();

    // Override to hide the prompt in some situations (e.g. game finished).
    public virtual bool CanInteract() => true;
    public virtual string GetPrompt() => prompt;

    void OnEnable() => InteractionManager.Register(this);
    void OnDisable() => InteractionManager.Unregister(this);

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}

// Picks ONE interactable (the nearest in range), so two can never fire together.
public class InteractionManager : MonoBehaviour
{
    static InteractionManager instance;
    static readonly List<Interactable> all = new List<Interactable>();

    Transform player;
    HorseMount horse;
    Interactable current;

    public static void Register(Interactable i)
    {
        if (!all.Contains(i)) all.Add(i);
        if (instance == null) instance = new GameObject("InteractionManager").AddComponent<InteractionManager>();
    }

    public static void Unregister(Interactable i) => all.Remove(i);

    void Update()
    {
        current = null;
        if (PlayerControlLock.IsLocked) return;

        if (player == null)
        {
            var rev = FindFirstObjectByType<Revolver>();
            if (rev == null) return;
            player = rev.transform;
            horse = rev.GetComponent<HorseMount>();
        }
        if (horse != null && horse.IsRiding) return;   // no talking from horseback

        float best = float.MaxValue;
        foreach (var i in all)
        {
            if (i == null || !i.CanInteract()) continue;

            Vector3 d = i.transform.position - player.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist <= i.range && dist < best) { best = dist; current = i; }
        }

        if (current != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            current.Interact();
    }

    void OnGUI()
    {
        if (current == null || PlayerControlLock.IsLocked) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, Screen.height - 140, Screen.width, 50), current.GetPrompt(), style);
    }
}