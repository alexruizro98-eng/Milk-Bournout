using UnityEngine;

public class RaceController : MonoBehaviour
{
    [SerializeField] private CountdownTimer countdownTimer;
    [SerializeField] private LapManager lapManager;
    [SerializeField] private ResultsScreen resultScreen;

    private bool raceEnded;

    private void Awake()
    {
        countdownTimer.TimeExpired += OnTimeExpired;
        lapManager.RaceCompleted += OnRaceCompleted;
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

        resultScreen.Show();

        Debug.Log("Carrera finalizada");
    }
}