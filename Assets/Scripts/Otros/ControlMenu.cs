using UnityEngine;
using UnityEngine.SceneManagement;

public class ControlMenu : MonoBehaviour
{
    public GameObject panelMusica;
    public UnityEngine.UI.Slider sliderVolumen;
    public AudioSource musicaFondo;

    public void Jugar()
    {
        SceneManager.LoadScene("Pista");
    }

    public void AbrirMusica()
    {
        panelMusica.SetActive(true);
    }

    public void CerrarMusica()
    {
        panelMusica.SetActive(false);
    }

    public void CambiarVolumen()
    {
        if (musicaFondo != null)
        {
            musicaFondo.volume = sliderVolumen.value;
        }
    }
}
