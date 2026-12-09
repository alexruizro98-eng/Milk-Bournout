
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Condición de derrota: se pierde cuando se acaba el tiempo de rescate (BabyRescueTimer).
/// Al perder, desactiva el control de la carriola y permite reiniciar la escena con R.
/// Ponlo en un objeto vacío de la escena (por ejemplo "GameManager").
/// </summary>
public class GameOverManager : MonoBehaviour
{
    [SerializeField] BabyRescueTimer rescueTimer;

    //para detener sonido del motor cuando pierde
    [SerializeField] StrollerAudio strollerAudio;

    [Tooltip("Componentes que se desactivan al perder. Normalmente el PlayerInput de la carriola " +
             "(al desactivarlo también deja de funcionar la R de reaparecer, que pasa a reiniciar la partida).")]
    [SerializeField] Behaviour[] disableOnDefeat;

    public bool IsDefeated { get; private set; }

    /// <summary>true si el jugador completó la carrera.</summary>
    public bool IsFinished { get; private set; }

    public event Action OnDefeat;

    void OnEnable()
    {
        if (rescueTimer != null) rescueTimer.OnExpired += Defeat;
    }

    void OnDisable()
    {
        if (rescueTimer != null) rescueTimer.OnExpired -= Defeat;
    }

    void Update()
    {
        if ((IsDefeated || IsFinished) && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Restart();
    }

    /// <summary>Derrota (la llaman el rescate de bebés o el reloj de la carrera). No hace nada si ya ganaste.</summary>
    public void Defeat()
    {
        if (IsDefeated || IsFinished) return;
        IsDefeated = true;

        // Detener el sonido del motor
        if (strollerAudio != null)
        {
            strollerAudio.DetenerMotor();
        }

        foreach (Behaviour b in disableOnDefeat)
            if (b != null) b.enabled = false;

        OnDefeat?.Invoke();
    }

    public void Finish()
    {
        if (IsDefeated || IsFinished) return;

        IsFinished = true;

        foreach (Behaviour b in disableOnDefeat)
        {
            if (b != null)
                b.enabled = false;
        }
    }

    /// <summary>Reinicia la escena actual (debe estar en File > Build Settings).</summary>
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
