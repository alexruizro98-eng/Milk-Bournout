using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class Pause : MonoBehaviour
{
    public GameObject panelPausa;
    public GameObject panelVolumen;

    public bool estaPausado = false;

    private void Awake()
    {
        Time.timeScale = 1f;

        estaPausado = false;

        if (panelPausa != null)
            panelPausa.SetActive(false);

        if (panelVolumen != null)
            panelVolumen.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (estaPausado)
                Reanudar();
            else
                Pausar();
        }
    }

    public void Pausar()
    {
        panelPausa.SetActive(true);
        Time.timeScale = 0f;
        estaPausado = true;
    }

    public void Reanudar()
    {
        panelPausa.SetActive(false);
        Time.timeScale = 1f;
        estaPausado = false;
    }

    public void Reiniciar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

   public void IrAlMenuPrincipal()
    {
        Time.timeScale = 1f;
        estaPausado = false;

        SceneManager.LoadScene("UI");
    }
}