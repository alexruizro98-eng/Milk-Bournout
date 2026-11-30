
using TMPro;
using UnityEngine;

public class TimerHUD : MonoBehaviour
{
    [SerializeField] private CountdownTimer timer;
    [SerializeField] private TextMeshProUGUI timerText;

    [SerializeField] private float tiempoAlerta = 30f;
    [SerializeField] private Color colorNormal = Color.white;
    [SerializeField] private Color colorAlerta = Color.red;

    [SerializeField] private GameObject imagenFinTiempo;

    private void Update()
    {
        float time = timer.CurrentTime;

        int minutes = Mathf.FloorToInt(time / 60);
        int seconds = Mathf.FloorToInt(time % 60);

        timerText.text = $"{minutes:00}:{seconds:00}";

        timerText.color = time <= tiempoAlerta
            ? colorAlerta
            : colorNormal;

        if (time <= 0f)
        {
            imagenFinTiempo.SetActive(true);
            timer.StopTimer();
            Time.timeScale = 0f;
        }
    }
}