using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
    [SerializeField] private int checkpointIndex;
    [SerializeField] private LapManager lapManager;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        lapManager.RegisterCheckpoint(checkpointIndex);
    }
}