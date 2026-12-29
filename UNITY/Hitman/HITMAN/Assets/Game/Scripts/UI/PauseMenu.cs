using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class PauseMenu : MonoBehaviour
{
    public GameObject pauseCanvas;

    private bool isPaused;
    private Button resumeButton;
    private InputManager inputManager;

    private void Start()
    {
        if (pauseCanvas == null || !pauseCanvas.TryGetComponent(out Canvas canvas)) return;

        inputManager = FindFirstObjectByType<InputManager>();
        resumeButton = MenuPresentation.FindButton(canvas, nameof(ResumeGame));
        MenuPresentation.Apply(canvas, "Pausa", true,
            (resumeButton, "Continuar"),
            (MenuPresentation.FindButton(canvas, nameof(ReturnToMainMenu)), "Menú principal"),
            (MenuPresentation.FindButton(canvas, nameof(QuitGame)), "Salir"));
        ResumeGame();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
            TogglePause();
    }

    public void TogglePause()
    {
        if (pauseCanvas == null) return;
        if (isPaused)
        {
            ResumeGame();
            return;
        }

        isPaused = true;
        Time.timeScale = 0f;
        inputManager?.ClearGameplayActions();
        pauseCanvas.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        MenuPresentation.Select(resumeButton);
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        inputManager?.ClearGameplayActions();
        if (pauseCanvas != null) pauseCanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private void OnDisable()
    {
        if (isPaused) Time.timeScale = 1f;
    }
}