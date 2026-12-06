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
    }

    private void Start()
    {
        if (controlJugador != null)
            controlJugador.enabled = false;

        if (pauseMenu != null)
            pauseMenu.enabled = false;

        StartCoroutine(Contar());
    }

    private IEnumerator Contar()
    {
        imagenCountdown.sprite = Numero3;

        if (audioSource != null && beepClip != null)
            audioSource.PlayOneShot(beepClip);

        yield return new WaitForSeconds(duracionNumero);

        imagenCountdown.sprite = Numero2;

        if (audioSource != null && beepClip != null)
            audioSource.PlayOneShot(beepClip);

        yield return new WaitForSeconds(duracionNumero);

        imagenCountdown.sprite = Numero1;

        if (audioSource != null && beepClip != null)
            audioSource.PlayOneShot(beepClip);

        yield return new WaitForSeconds(duracionNumero);

        imagenCountdown.sprite = ImagenInicia;
        imagenCountdown.rectTransform.sizeDelta = tamañoInicia;

        if (audioSource != null && startClip != null)
            audioSource.PlayOneShot(startClip);

        yield return new WaitForSeconds(1f);

        imagenCountdown.gameObject.SetActive(false);

        CountdownActivo = false;

        if (controlJugador != null)
            controlJugador.enabled = true;

        if (pauseMenu != null)
            pauseMenu.enabled = true;

        OnCountdownFinished?.Invoke();
    }
}