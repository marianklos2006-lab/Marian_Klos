using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Керування паузою, перезапуском рівня та поверненням у меню.</summary>
public class GameUIController : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private ProgressionManager progression;

    private void Start()
    {
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void PauseGame()
    {
        if (pausePanel != null)
            pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SaveGame()
    {
        if (progression == null)
            progression = FindObjectOfType<ProgressionManager>();
        if (progression != null)
            progression.SaveNow();
        Debug.Log("Збереження виконано.");
    }

    public void ReturnToMainMenu()
    {
        SaveGame();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}
