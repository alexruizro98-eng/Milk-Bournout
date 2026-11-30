using TMPro;
using UnityEngine;
//Este script actualiza el texto
public class TimerHUD : MonoBehaviour
{
    [SerializeField] private CountdownTimer timer;
    [SerializeField] private TextMeshProUGUI timerText;

    private void Update()
    {
        float time = timer.CurrentTime;

        int minutes = Mathf.FloorToInt(time / 60);
        int seconds = Mathf.FloorToInt(time % 60);

        timerText.text = $"{minutes:00}:{seconds:00}";
    }
}