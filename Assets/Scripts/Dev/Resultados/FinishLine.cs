using System;
using UnityEngine;

public class FinishLine : MonoBehaviour
{
    public event Action PlayerFinished;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerFinished?.Invoke();
        }
    }
}