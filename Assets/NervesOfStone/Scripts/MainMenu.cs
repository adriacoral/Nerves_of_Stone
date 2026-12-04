
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Escenas")]
    public string gameplayScene = "Nivel01";

    [Header("Paneles")]
    public GameObject mainPanel;
    public GameObject optionsPanel;

    void Start()
    {
        Time.timeScale = 1f;

        CloseOptions();
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(gameplayScene);
    }

    public void OpenOptions()
    {
        mainPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Debug.Log("Saliendo del juego");

        Application.Quit();
    }
}
