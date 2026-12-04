
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class PauseMenu : MonoBehaviour
{
    [Header("Paneles")]
    public GameObject pausePanel;
    public GameObject optionsPanel;

    [Header("Escenas")]
    public string mainMenuScene = "MainMenu";

    public static bool IsPaused { get; private set; }

    void Start()
    {
        ResumeGame();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (optionsPanel.activeSelf)
            {
                CloseOptions();
            }
            else if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        IsPaused = true;

        Time.timeScale = 0f;
        AudioListener.pause = true;

        pausePanel.SetActive(true);
        optionsPanel.SetActive(false);

        ClearSelection();
    }

    public void ResumeGame()
    {
        IsPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);

        ClearSelection();
    }

    public void OpenOptions()
    {
        pausePanel.SetActive(false);
        optionsPanel.SetActive(true);

        ClearSelection();
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        pausePanel.SetActive(true);

        ClearSelection();
    }

    public void RestartGame()
    {
        ResumeGame();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void ReturnToMainMenu()
    {
        ResumeGame();

        SceneManager.LoadScene(mainMenuScene);
    }

    void ClearSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current
                .SetSelectedGameObject(null);
        }
    }
}
