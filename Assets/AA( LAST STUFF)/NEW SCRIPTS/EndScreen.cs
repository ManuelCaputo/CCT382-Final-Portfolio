// EndScreen.cs
using TMPro;
using UnityEngine;

public enum EndScreenMode { GameOver, Victory }

public class EndScreen : MonoBehaviour
{
    public EndScreenMode mode = EndScreenMode.GameOver;

    [Header("Scenes")]
    public string titleScene = "Title";
    [Tooltip("Retry reloads this scene (GameOver only).")]
    public string nightScene = "Night";

    [Header("Text")]
    public string gameOverText = "GAME OVER";
    public string gameOverSubtitle = "The carriage has fallen.";
    public string victoryText = "VICTORY!";
    public string victorySubtitle = "You defended the carriage through all three nights.";

    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        bool win = mode == EndScreenMode.Victory;

        var canvas = UIBuilder.CreateCanvas("EndCanvas", 10, transform);
        UIBuilder.FullScreen(canvas.transform, "Background",
                             win ? new Color(0.1f, 0.08f, 0.02f, 1f) : new Color(0.1f, 0.02f, 0.02f, 1f));

        var title = UIBuilder.Text(canvas.transform, win ? victoryText : gameOverText, 130f,
                                   TextAlignmentOptions.Center, new Vector2(0f, 220f), new Vector2(1600f, 220f));
        title.fontStyle = FontStyles.Bold;
        title.color = win ? new Color(1f, 0.85f, 0.3f) : new Color(0.9f, 0.2f, 0.2f);

        var sub = UIBuilder.Text(canvas.transform, win ? victorySubtitle : gameOverSubtitle, 40f,
                                 TextAlignmentOptions.Center, new Vector2(0f, 80f), new Vector2(1500f, 80f));
        sub.color = new Color(0.9f, 0.85f, 0.75f);

        if (win)
        {
            UIBuilder.Button(canvas.transform, "MAIN MENU", new Vector2(0f, -80f), new Vector2(480f, 100f), MainMenu, out _);
        }
        else
        {
            UIBuilder.Button(canvas.transform, "RETRY", new Vector2(0f, -70f), new Vector2(480f, 100f), Retry, out _);
            UIBuilder.Button(canvas.transform, "MAIN MENU", new Vector2(0f, -200f), new Vector2(480f, 100f), MainMenu, out _);
        }
    }

    // Same night again. Money and upgrades are kept, because the night was never completed.
    void Retry()
    {
        if (!Application.CanStreamedLevelBeLoaded(nightScene))
        {
            Debug.LogError($"EndScreen: scene '{nightScene}' is not in Build Profiles.");
            return;
        }
        SceneFader.Load(nightScene);
    }

    void MainMenu() => SceneFader.Load(titleScene);
}