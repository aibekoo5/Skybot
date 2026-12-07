using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject pauseButton;
    public string menuScene = "Main menu";

    public static bool IsPaused { get; private set; }

    PlayerInput playerInput;

    void Start()
    {
        playerInput = FindAnyObjectByType<PlayerInput>();
        SetPaused(false);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) SetPaused(!IsPaused);
    }

    public void Pause() => SetPaused(true);
    public void Resume() => SetPaused(false);

    public void SetPaused(bool value)
    {
        IsPaused = value;
        if (pausePanel != null) pausePanel.SetActive(value);
        if (pauseButton != null) pauseButton.SetActive(!value);

        Time.timeScale = value ? 0f : 1f;
        AudioListener.pause = value;
        if (AudioManager.Instance != null) AudioManager.Instance.SetPaused(value);

        if (playerInput == null) return;
        if (value) playerInput.DeactivateInput();
        else playerInput.ActivateInput();
    }

    public void Restart()
    {
        SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ToMenu()
    {
        SetPaused(false);
        SceneManager.LoadScene(menuScene);
    }

    void OnDestroy()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (AudioManager.Instance != null) AudioManager.Instance.SetPaused(false);
    }
}
