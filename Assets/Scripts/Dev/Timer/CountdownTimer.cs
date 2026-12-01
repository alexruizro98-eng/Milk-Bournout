using System;
using UnityEngine;

public class CountdownTimer : MonoBehaviour
{
    public event Action TimeExpired;

    [SerializeField] private float startTime = 300f;

    public float CurrentTime => currentTime;

    private float currentTime;
    private bool isRunning;

    private void Start()
    {
        currentTime = startTime;
        isRunning = true;
    }

    private void Update()
    {
        if (!isRunning)
            return;

        currentTime -= Time.deltaTime;

        if (currentTime <= 0f)
        {
            currentTime = 0f;
            isRunning = false;

            TimeExpired?.Invoke();
        }
    }

    public void StopTimer()
    {
        isRunning = false;
    }

    public void RemoveTime(float seconds)
    {
        if (!isRunning)
            return;

        currentTime -= seconds;

        if (currentTime <= 0f)
        {
            currentTime = 0f;
            isRunning = false;

            TimeExpired?.Invoke();
        }
    }
}