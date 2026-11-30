using UnityEngine;

public class RaceController : MonoBehaviour
{
    [SerializeField] private CountdownTimer countdownTimer;
    [SerializeField] private FinishLine finishLine;
    [SerializeField] private ResultsScreen resultsScreen;

    private bool raceEnded;

    private void Awake()
    {
        countdownTimer.TimeExpired += OnTimeExpired;
        finishLine.PlayerFinished += OnPlayerFinished;
    }

    private void OnDestroy()
    {
        countdownTimer.TimeExpired -= OnTimeExpired;
        finishLine.PlayerFinished -= OnPlayerFinished;
    }

    private void OnTimeExpired()
    {
        EndRace();
    }

    private void OnPlayerFinished()
    {
        EndRace();
    }

    private void EndRace()
    {
        if (raceEnded)
            return;

        raceEnded = true;

        countdownTimer.StopTimer();

        resultsScreen.Show();
    }
}