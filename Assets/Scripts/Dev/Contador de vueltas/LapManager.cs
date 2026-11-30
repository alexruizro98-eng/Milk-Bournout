using System;
using UnityEngine;

public class LapManager : MonoBehaviour
{
    [SerializeField] private int totalLaps = 3;
    [SerializeField] private int totalCheckpoints = 3;

    public event Action<int, int> LapChanged;
    public event Action RaceCompleted;

    public int CurrentLap { get; private set; } = 1;

    private int nextCheckpoint;

    private void Start()
    {
        LapChanged?.Invoke(CurrentLap, totalLaps);
    }

    public void RegisterCheckpoint(int checkpointIndex)
    {
        if (checkpointIndex != nextCheckpoint)
            return;

        nextCheckpoint++;

        Debug.Log($"Checkpoint {checkpointIndex} completado");
    }

    public bool CanCompleteLap()
    {
        return nextCheckpoint >= totalCheckpoints;
    }

    public void CompleteLap()
    {
        if (!CanCompleteLap())
            return;

        nextCheckpoint = 0;

        if (CurrentLap >= totalLaps)
        {
            RaceCompleted?.Invoke();
            return;
        }

        CurrentLap++;

        LapChanged?.Invoke(CurrentLap, totalLaps);
    }

    public int GetTotalLaps()
    {
        return totalLaps;
    }
}