using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CountdownManager : MonoBehaviour
{
    [Header("UI")]
    public Image imagenCountdown;
    public float duracionNumero = 1f;

    [Header("Scripts a bloquear")]
    public MonoBehaviour controlJugador;
    public MonoBehaviour pauseMenu;

    [Header("Tamaño Imagen Inicia")]
    public Vector2 tamañoInicia = new Vector2(750, 350);

    [Header("Sprites")]
    public Sprite Numero3;
    public Sprite Numero2;
    public Sprite Numero1;
    public Sprite ImagenInicia;

    [Header("Cinemática de inicio (opcional)")]
    [Tooltip("Se reproduce ANTES del 3-2-1. Si no tiene contenido, o la dejas vacía, el juego empieza como siempre.")]
    public CinematicSlot intro;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip beepClip;
    public AudioClip startClip;

    public bool CountdownActivo { get; private set; }

    /// <summary>Se dispara cuando termina la cuenta y el jugador ya puede moverse. RaceManager arranca el reloj aquí.</summary>
    public event Action OnCountdownFinished;

    // Se marca activo en Awake (no en Start) para que otros scripts lo vean activo desde su propio Start.
    private void Awake()
    {
        CountdownActivo = true;

        // Una escena nueva siempre debe arrancar a velocidad normal. Si algún script (pausa, derrota, hit-stop)
        // dejó Time.timeScale en 0, la cuenta se quedaría congelada para siempre.
        if (Time.timeScale != 1f)
        {
           // Debug.LogWarning($"[Cuenta] Time.timeScale valía {Time.timeScale} al empezar la escena; lo puse en 1.", this);
            Time.timeScale = 1f;
        }
    }

    private void Start()
    {
        if (imagenCountdown == null)
        {
            Debug.LogError("[Cuenta] Falta 'Imagen Countdown' en el CountdownManager: no puedo mostrar el 3-2-1. Devuelvo el control al jugador.", this);
            Terminar();
            return;
        }
        Debug.Log("[Cuenta] Empieza el 3-2-1.", this);

        if (controlJugador != null)
            controlJugador.enabled = false;

        if (pauseMenu != null)
            pauseMenu.enabled = false;

        StartCoroutine(IntroYContar());
    }

    private IEnumerator IntroYContar()
    {
        if (intro != null && intro.HasContent)
        {
            imagenCountdown.enabled = false; // que no se vea el 3-2-1 detrás de la cinemática
            bool listo = false;
            intro.Play(() => listo = true);
            while (!listo) yield return null;
            imagenCountdown.enabled = true;
        }

        yield return Contar();
    }

    private IEnumerator Contar()
    {
        imagenCountdown.sprite = Numero3;

        if (audioSource != null && beepClip != null)
            audioSource.PlayOneShot(beepClip);

        yield return new WaitForSecondsRealtime(duracionNumero);

        imagenCountdown.sprite = Numero2;

        if (audioSource != null && beepClip != null)
            audioSource.PlayOneShot(beepClip);

        yield return new WaitForSecondsRealtime(duracionNumero);

        imagenCountdown.sprite = Numero1;

        if (audioSource != null && beepClip != null)
            audioSource.PlayOneShot(beepClip);

        yield return new WaitForSecondsRealtime(duracionNumero);

        imagenCountdown.sprite = ImagenInicia;
        imagenCountdown.rectTransform.sizeDelta = tamañoInicia;

        if (audioSource != null && startClip != null)
            audioSource.PlayOneShot(startClip);

        yield return new WaitForSecondsRealtime(1f);

        imagenCountdown.gameObject.SetActive(false);
        Terminar();
    }

    private void Terminar()
    {
        CountdownActivo = false;

        if (controlJugador != null)
            controlJugador.enabled = true;

        if (pauseMenu != null)
            pauseMenu.enabled = true;

       // Debug.Log("[Cuenta] Terminó: el jugador ya puede moverse.", this);
        OnCountdownFinished?.Invoke();
    }
}