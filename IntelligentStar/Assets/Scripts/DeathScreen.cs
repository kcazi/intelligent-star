using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class DeathScreen : MonoBehaviour
{
    [Header("UI References")]
    public GameObject deathPanel;
    public TMP_Text roundText;
    public TMP_Text killsText;
    public GameObject crosshair;

    [Header("Game References")]
    public WaveManager WM;

    [Header("Settings")]
    public float deathScreenDelay = 2f;

    private void Start()
    {
        Time.timeScale = 1f;
        deathPanel.SetActive(false);
        RunStats.ResetStats();
    }

    public void ShowDeathScreen()
    {
        Debug.Log("ShowDeathScreen called!");

        int finalRound = WM != null ? WM.waveNumber + 1 : 1;
        int finalKills = RunStats.Kills;

        StartCoroutine(DisplayResults(finalRound, finalKills));
    }

    private IEnumerator DisplayResults(int round, int kills)
    {
        // Allow the death animation to play
        yield return new WaitForSeconds(deathScreenDelay);

        // Display final statistics
        roundText.text = "Round Reached: " + round;
        killsText.text = "Kills: " + kills;

        // Show the death screen
        deathPanel.SetActive(true);
        Debug.Log("Death panel activated!");

        // Hide the gameplay crosshair
        if (crosshair != null)
        {
            crosshair.SetActive(false);
        }

        // Restore the normal mouse cursor
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Freeze gameplay
        Time.timeScale = 0f;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}