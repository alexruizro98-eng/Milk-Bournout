using UnityEngine;

public class BabyBadPickup : MonoBehaviour
{
    [SerializeField] private float timePenalty = 30f;
    [SerializeField] private CountdownTimer countdownTimer;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        countdownTimer.RemoveTime(timePenalty);

        Destroy(gameObject);
    }
}