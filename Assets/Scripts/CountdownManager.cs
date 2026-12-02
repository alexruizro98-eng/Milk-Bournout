using UnityEngine;
using UnityEngine.UI;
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
    public AudioClip beepClip;     // Sonido para 3,2,1
    public AudioClip startClip;    // Sonido para ¡YA!/INICIA

    void Start()
    {
        controlJugador.enabled = false;
        StartCoroutine(Contar());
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
        controlJugador.enabled = true;
    }
}