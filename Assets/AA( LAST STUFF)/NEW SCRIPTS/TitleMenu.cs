// TitleMenu.cs
using TMPro;
using UnityEngine;

public class TitleMenu : MonoBehaviour
{
    public string gameTitle = "NIGHTFALL AT THE CARRIAGE";
    public string subtitle = "Defend the carriage. Survive three nights.";
    public string townScene = "Town";
    public Color backgroundColor = new Color(0.08f, 0.05f, 0.03f, 1f);

    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var canvas = UIBuilder.CreateCanvas("TitleCanvas", 10, transform);
        UIBuilder.FullScreen(canvas.transform, "Background", backgroundColor);

        var title = UIBuilder.Text(canvas.transform, gameTitle, 110f, TextAlignmentOptions.Center,
                                   new Vector2(0f, 250f), new Vector2(1600f, 200f));
        title.fontStyle = FontStyles.Bold;
        title.color = new Color(1f, 0.85f, 0.45f);

        var sub = UIBuilder.Text(canvas.transform, subtitle, 38f, TextAlignmentOptions.Center,
                                 new Vector2(0f, 120f), new Vector2(1400f, 70f));
        sub.color = new Color(0.85f, 0.8f, 0.7f);

        UIBuilder.Button(canvas.transform, "PLAY", new Vector2(0f, -60f), new Vector2(420f, 100f), Play, out _);
        UIBuilder.Button(canvas.transform, "QUIT", new Vector2(0f, -190f), new Vector2(420f, 100f), Quit, out _);
    }

    void Play()
    {
        if (GameSession.Instance != null) GameSession.Instance.NewGame();   // fresh money, night 1, no upgrades
        SceneFader.Load(townScene);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}