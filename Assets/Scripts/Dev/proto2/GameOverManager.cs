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
    [Tooltip("Componentes que se desactivan al perder. Normalmente el PlayerInput de la carriola " +
             "(al desactivarlo también deja de funcionar la R de reaparecer, que pasa a reiniciar la partida).")]
    [SerializeField] Behaviour[] disableOnDefeat;

    public bool IsDefeated { get; private set; }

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
        if (IsDefeated && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Restart();
    }

    void Defeat()
    {
        if (IsDefeated) return;
        IsDefeated = true;

        foreach (Behaviour b in disableOnDefeat)
            if (b != null) b.enabled = false;

        OnDefeat?.Invoke();
    }

    /// <summary>Reinicia la escena actual (debe estar en File > Build Settings).</summary>
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
