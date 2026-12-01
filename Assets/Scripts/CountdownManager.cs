using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CountdownManager : MonoBehaviour
{
    public Image imagenCountdown;
    public float duracionNumero = 1f;
    public MonoBehaviour controlJugador;

    //Modifica el tamaño de Imagen Inicia

    public Vector2 tamañoInicia = new Vector2(750, 350);

    public Sprite Numero3;
    public Sprite Numero2;
    public Sprite Numero1;
    public Sprite ImagenInicia;
    

//bloquea el control del jugador y comienza la cuenta regresiva
    void Start()
{
    controlJugador.enabled = false;
    StartCoroutine(Contar());
}

IEnumerator Contar()
{
    imagenCountdown.sprite = Numero3;
    yield return new WaitForSeconds(duracionNumero);

    imagenCountdown.sprite = Numero2;
    yield return new WaitForSeconds(duracionNumero);

    imagenCountdown.sprite = Numero1;
    yield return new WaitForSeconds(duracionNumero);

    imagenCountdown.sprite = ImagenInicia;
    imagenCountdown.rectTransform.sizeDelta = tamañoInicia;
    yield return new WaitForSeconds(1f);

    imagenCountdown.gameObject.SetActive(false);
    controlJugador.enabled = true;
}
}

