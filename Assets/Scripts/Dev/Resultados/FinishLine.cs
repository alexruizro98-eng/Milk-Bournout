using UnityEngine;

public class FinishLine : MonoBehaviour
{
    [SerializeField] private LapManager lapManager;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (!lapManager.CanCompleteLap())
            return;

        lapManager.CompleteLap();
    }
}