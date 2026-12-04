using UnityEngine;

public class RaceController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CountdownTimer countdownTimer;
    [SerializeField] private LapManager lapManager;
    [SerializeField] private ResultsScreen resultScreen;

    [Header("UI")]
    [SerializeField] private GameObject gameOverPanel;

    private bool raceEnded;

    private void Awake()
    {
        countdownTimer.TimeExpired += OnTimeExpired;
        lapManager.RaceCompleted += OnRaceCompleted;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        countdownTimer.TimeExpired -= OnTimeExpired;
        lapManager.RaceCompleted -= OnRaceCompleted;
    }

    private void OnTimeExpired()
    {
        EndRace();
    }

    private void OnRaceCompleted()
    {
        EndRace();
    }

    private void EndRace()
    {
        if (raceEnded)
            return;

        raceEnded = true;

        countdownTimer.StopTimer();

        // Mostrar resultados (si lo sigues usando)
        if (resultScreen != null)
            resultScreen.Show();

        // Mostrar panel Game Over
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // Opcional: detener el juego
        Time.timeScale = 0f;

        Debug.Log("Carrera finalizada");
    }
}