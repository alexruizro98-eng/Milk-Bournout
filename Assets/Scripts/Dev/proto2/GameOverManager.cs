using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Condición de derrota:
/// - Se acaba el tiempo de rescate (BabyRescueTimer).
/// - Se acaba el tiempo de carrera (CountdownTimer).
/// Al perder, desactiva el control de la carriola y permite reiniciar la escena con R.
/// </summary>
public class GameOverManager : MonoBehaviour
{
    [Header("Timers")]
    [SerializeField] private BabyRescueTimer rescueTimer;
    [SerializeField] private CountdownTimer countdownTimer;

    [Header("UI")]
    [SerializeField] private GameObject gameOverPanel;

    [Tooltip("Componentes que se desactivan al perder. Normalmente el PlayerInput de la carriola.")]
    [SerializeField] private Behaviour[] disableOnDefeat;

    public bool IsDefeated { get; private set; }

    public event Action OnDefeat;

    private void Awake()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (rescueTimer != null)
            rescueTimer.OnExpired += Defeat;

        if (countdownTimer != null)
            countdownTimer.TimeExpired += Defeat;
    }

    private void OnDisable()
    {
        if (rescueTimer != null)
            rescueTimer.OnExpired -= Defeat;

        if (countdownTimer != null)
            countdownTimer.TimeExpired -= Defeat;
    }

    private void Update()
    {
        if (IsDefeated &&
            Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            Restart();
        }
    }

    private void Defeat()
    {
        if (IsDefeated)
            return;

        IsDefeated = true;

        foreach (Behaviour b in disableOnDefeat)
        {
            if (b != null)
                b.enabled = false;
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        OnDefeat?.Invoke();

        Debug.Log("GAME OVER");
    }

    /// <summary>
    /// Reinicia la escena actual.
    /// </summary>
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}