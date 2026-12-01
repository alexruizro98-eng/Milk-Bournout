using UnityEngine;

public class LapTracker : MonoBehaviour
{
    [SerializeField] private LapManager lapManager;

    private bool canCountLap;

    private void Start()
    {
        canCountLap = true;
    }

    public void TryCompleteLap()
    {
        if (!canCountLap)
            return;

        lapManager.CompleteLap();

        canCountLap = false;
    }

    public void EnableLapCounting()
    {
        canCountLap = true;
    }
}