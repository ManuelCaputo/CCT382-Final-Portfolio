// ConfirmUI.cs  (builds itself, no setup needed)
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ConfirmUI : MonoBehaviour
{
    static ConfirmUI instance;

    // Shows "message" with Yes / No. onYes runs only if the player picks Yes.
    public static void Show(string message, Action onYes)
    {
        if (instance == null) instance = new GameObject("ConfirmUI").AddComponent<ConfirmUI>();
        instance.Open(message, onYes);
    }

    GameObject root;
    TMP_Text messageText;
    Button yesButton, noButton;
    Action yesAction;
    bool open;

    void Awake()
    {
        var canvas = UIBuilder.CreateCanvas("ConfirmCanvas", 60, transform);
        var panel = UIBuilder.Panel(canvas.transform, "Confirm", new Color(0.12f, 0.08f, 0.04f, 0.95f),
                                    new Vector2(900f, 420f), Vector2.zero);
        root = panel.gameObject;

        messageText = UIBuilder.Text(panel, "", 46f, TextAlignmentOptions.Center,
                                     new Vector2(0f, 80f), new Vector2(800f, 180f));

        yesButton = UIBuilder.Button(panel, "YES", new Vector2(-170f, -120f), new Vector2(260f, 90f), OnYes, out _);
        noButton = UIBuilder.Button(panel, "NO", new Vector2(170f, -120f), new Vector2(260f, 90f), OnNo, out _);

        root.SetActive(false);
    }

    void Update()
    {
        if (open && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            OnNo();
    }

    void Open(string message, Action onYes)
    {
        if (open) return;
        open = true;
        yesAction = onYes;
        messageText.text = message;
        yesButton.interactable = noButton.interactable = true;
        root.SetActive(true);
        PlayerControlLock.Lock();
    }

    void OnNo()
    {
        if (!open) return;
        open = false;
        root.SetActive(false);
        PlayerControlLock.Unlock();
    }

    void OnYes()
    {
        if (!open) return;
        open = false;
        yesButton.interactable = noButton.interactable = false;   // no double clicks
        root.SetActive(false);
        // Stay locked: the scene is about to change (the lock resets itself on load).
        yesAction?.Invoke();
    }
}