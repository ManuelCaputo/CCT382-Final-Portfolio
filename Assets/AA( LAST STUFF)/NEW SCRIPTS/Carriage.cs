// Carriage.cs  (put on the carriage object)
using UnityEngine;

public class Carriage : Interactable
{
    public static Carriage Instance { get; private set; }

    [Tooltip("Exact name of the night scene (must be in File > Build Profiles).")]
    public string nightSceneName = "Night";

    void Reset() => prompt = "Press E to board the carriage";

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Once all nights are done there is nothing left to start.
    public override bool CanInteract() =>
        GameSession.Instance != null && !GameSession.Instance.GameFinished;

    public override string GetPrompt() =>
        $"Press E to board the carriage (Night {GameSession.Instance.CurrentNight})";

    public override void Interact()
    {
        int night = GameSession.Instance.CurrentNight;
        ConfirmUI.Show($"Are you ready to begin Night {night}?", StartNight);
    }

    void StartNight()
    {
        if (!Application.CanStreamedLevelBeLoaded(nightSceneName))
        {
            Debug.LogError($"Carriage: scene '{nightSceneName}' is not in File > Build Profiles > Scenes, or the name is wrong.");
            PlayerControlLock.Unlock();
            return;
        }

        SceneFader.Load(nightSceneName);
    }
}