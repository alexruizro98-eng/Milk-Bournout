using UnityEngine;

public class ResultsScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    //agregando para la imagen al completas 3 vueltas
     [SerializeField] private GameObject imagenVueltasCompletadas;

    public void Show()
    {
        panel.SetActive(true);
       
    }
    //para que aparezca solo cuando se completen las 3 vueltas
     public void ShowLapsCompleted()
    {
        imagenVueltasCompletadas.SetActive(true);
    }
}