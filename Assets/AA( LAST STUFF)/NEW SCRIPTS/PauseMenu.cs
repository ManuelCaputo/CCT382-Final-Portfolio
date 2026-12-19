// PauseMenu.cs
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Tooltip("Exact name of the title scene.")]
    public string titleScene = "Title";

    GameObject root;
    Button resumeButton, menuButton, quitButton;
    Revolver revolver;
    bool revolverWasEnabled;
    bool paused;

    void Awake()
    {
        var canvas = UIBuilder.CreateCanvas("PauseCanvas", 70, transform);

        root = UIBuilder.FullScreen(canvas.transform, "PauseDim", new Color(0f, 0f, 0f, 0.7f)).gameObject;
        var panel = UIBuilder.Panel(root.transform, "PausePanel", new Color(0.12f, 0.08f, 0.04f, 0.97f),
                                    new Vector2(700f, 700f), Vector2.zero);

        UIBuilder.Text(panel, "PAUSED", 72f, TextAlignmentOptions.Center,
                       new Vector2(0f, 250f), new Vector2(600f, 100f));

        resumeButton = UIBuilder.Button(panel, "RESUME", new Vector2(0f, 90f), new Vector2(420f, 100f), Resume, out _);
        menuButton = UIBuilder.Button(panel, "MAIN MENU", new Vector2(0f, -40f), new Vector2(420f, 100f), MainMenu, out _);
        quitButton = UIBuilder.Button(panel, "QUIT", new Vector2(0f, -170f), new Vector2(420f, 100f), Quit, out _);

        root.SetActive(false);
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null || !k.escapeKey.wasPressedThisFrame) return;

        if (paused) { Resume(); return; }

        // Don't open on top of the shop / confirmation window, or on the same Esc that just closed one.
        if (PlayerControlLock.IsLocked) return;
        if (Time.frameCount == PlayerControlLock.LastUnlockFrame) return;

        Pause();
    }

    void Pause()
    {
        paused = true;
        PlayerControlLock.Paused = true;

        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Block shooting while paused (remember whether the gun was on, e.g. it is off while riding? no - restore exactly).
        revolver = FindFirstObjectByType<Revolver>();
        if (revolver != null) { revolverWasEnabled = revolver.enabled; revolver.enabled = false; }

        resumeButton.interactable = menuButton.interactable = quitButton.interactable = true;
        root.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Resume()
    {
        if (!paused) return;
        paused = false;
        PlayerControlLock.Paused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (revolver != null) revolver.enabled = revolverWasEnabled;

        root.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void MainMenu()
    {
        resumeButton.interactable = menuButton.interactable = quitButton.interactable = false;
        AudioListener.pause = false;
        SceneFader.Load(titleScene);   // the fader resets the time scale after fading out
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        AudioListener.pause = false;
    }
}