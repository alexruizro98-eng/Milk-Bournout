using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Fin de la partida. Dos finales:
///   - Derrota: se acaba el tiempo de rescate (BabyRescueTimer), o el reloj de la carrera (RaceManager).
///   - Victoria: se completan todas las vueltas (RaceManager llama a Finish()).
/// En cualquiera de los dos desactiva el control de la carriola y permite reiniciar la escena con R.
/// </summary>
public class GameOverManager : MonoBehaviour
{
    [Header("Timers")]
    [SerializeField] private BabyRescueTimer rescueTimer;

    [Header("UI")]
    [Tooltip("Panel de derrota. (La victoria la muestra RaceHUD con su propio panel.)")]
    [SerializeField] private GameObject gameOverPanel;

    [Tooltip("Componentes que se desactivan al terminar la partida (derrota o victoria). Normalmente el PlayerInput de la carriola.")]
    [SerializeField] private Behaviour[] disableOnDefeat;

    public bool IsDefeated { get; private set; }
    /// <summary>true si el jugador completó la carrera.</summary>
    public bool IsFinished { get; private set; }
    /// <summary>true si la partida ya terminó, ganando o perdiendo.</summary>
    public bool IsOver => IsDefeated || IsFinished;

    public event Action OnDefeat;
    public event Action OnFinish;

    private void Awake()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (rescueTimer != null)
            rescueTimer.OnExpired += Defeat;
    }

    private void OnDisable()
    {
        if (rescueTimer != null)
            rescueTimer.OnExpired -= Defeat;
    }

    private void Update()
    {
        if (IsOver &&
            Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            Restart();
        }
    }

    /// <summary>
    /// Derrota. La llaman el rescate de bebés y RaceManager (tiempo agotado).
    /// No hace nada si la partida ya terminó (por ejemplo, si ya cruzaste la meta final).
    /// </summary>
    public void Defeat()
    {
        if (IsOver)
            return;

        IsDefeated = true;
        DisableControl();

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        OnDefeat?.Invoke();

        Debug.Log("GAME OVER");
    }

    /// <summary>Victoria: la llama RaceManager al completar la última vuelta.</summary>
    public void Finish()
    {
        if (IsOver)
            return;

        IsFinished = true;
        DisableControl();

        OnFinish?.Invoke();

        Debug.Log("CARRERA COMPLETADA");
    }

    private void DisableControl()
    {
        foreach (Behaviour b in disableOnDefeat)
        {
            if (b != null)
                b.enabled = false;
        }
    }

    // Reinicia la escena actual (debe estar en File > Build Settings).
    public void Restart()
    {
        HitStop.Cancel();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}