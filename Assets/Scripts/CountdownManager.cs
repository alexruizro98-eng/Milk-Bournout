using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;

public class CountdownManager : MonoBehaviour
{
    [Header("UI")]
    public Image imagenCountdown;
    public float duracionNumero = 1f;
    public MonoBehaviour controlJugador;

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

    // Estado del conteo
    public bool CountdownActivo { get; private set; }

    void Start()
    {
        CountdownActivo = true;

        if (controlJugador != null)
            controlJugador.enabled = false;

        StartCoroutine(Contar());
    }

    void Update()
    {
        // Mientras el conteo esté activo, consumir ESC
        if (CountdownActivo &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // No hacer nada
        }
    }

    IEnumerator Contar()
    {
        imagenCountdown.sprite = Numero3;
        audioSource.PlayOneShot(beepClip);
        yield return new WaitForSeconds(duracionNumero);

        imagenCountdown.sprite = Numero2;
        audioSource.PlayOneShot(beepClip);
        yield return new WaitForSeconds(duracionNumero);

        imagenCountdown.sprite = Numero1;
        audioSource.PlayOneShot(beepClip);
        yield return new WaitForSeconds(duracionNumero);

        imagenCountdown.sprite = ImagenInicia;
        imagenCountdown.rectTransform.sizeDelta = tamañoInicia;
        audioSource.PlayOneShot(startClip);

        yield return new WaitForSeconds(1f);

        imagenCountdown.gameObject.SetActive(false);

        CountdownActivo = false;

        if (controlJugador != null)
            controlJugador.enabled = true;
    }
}