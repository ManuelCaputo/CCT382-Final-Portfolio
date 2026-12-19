using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public VoidEventChannel gameWon;
    public VoidEventChannel gameLost;

    [Header("UI")]
    public GameObject endPanel;
    public TMP_Text endText;

    bool ended;

    void OnEnable()
    {
        if (gameWon != null) gameWon.OnRaised += Win;
        if (gameLost != null) gameLost.OnRaised += Lose;
    }

    void OnDisable()
    {
        if (gameWon != null) gameWon.OnRaised -= Win;
        if (gameLost != null) gameLost.OnRaised -= Lose;
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (endPanel != null) endPanel.SetActive(false);
    }

    void Win() => End("YOU WIN!");
    void Lose() => End("YOU LOSE!");

    void End(string message)
    {
        if (ended) return;
        ended = true;

        if (endText != null) endText.text = message;
        if (endPanel != null) endPanel.SetActive(true);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Hook this to the Restart button's OnClick.
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}