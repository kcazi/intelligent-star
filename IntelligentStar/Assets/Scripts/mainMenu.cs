using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    public string gameplayScene = "Level_Alpha";

    [Header("UI References")]
    public GameObject creditsPanel;

    private void Start()
    {
        Time.timeScale = 1f;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        creditsPanel.SetActive(false);
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;

        RunStats.ResetStats();

        SceneManager.LoadScene(gameplayScene);
    }

    public void OpenCredits()
    {
        creditsPanel.SetActive(true);
    }

    public void CloseCredits()
    {
        creditsPanel.SetActive(false);
    }

    public void ExitGame()
    {
        Debug.Log("Exiting Game");

        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}