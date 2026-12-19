// SceneFader.cs
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Persistent black overlay. Use SceneFader.Load("SceneName") for every scene change.
public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance { get; private set; }

    public float fadeTime = 0.6f;

    Image overlay;
    bool busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("SceneFader").AddComponent<SceneFader>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    void BuildOverlay()
    {
        var canvasGo = new GameObject("FadeCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var imgGo = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(canvasGo.transform, false);
        var rect = imgGo.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        overlay = imgGo.GetComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0f);
        overlay.raycastTarget = false;
    }

    public static void Load(string sceneName)
    {
        if (Instance != null) Instance.StartCoroutine(Instance.LoadRoutine(sceneName));
        else SceneManager.LoadScene(sceneName);
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        if (busy) yield break;
        busy = true;

        overlay.raycastTarget = true;                 // block clicks during the fade
        yield return Fade(0f, 1f);

        Time.timeScale = 1f;                          // in case we left from a paused game
        yield return SceneManager.LoadSceneAsync(sceneName);

        yield return Fade(1f, 0f);
        overlay.raycastTarget = false;
        busy = false;
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;               // works while paused
            overlay.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / fadeTime));
            yield return null;
        }
        overlay.color = new Color(0f, 0f, 0f, to);
    }
}