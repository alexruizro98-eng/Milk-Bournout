using System.Collections;
using UnityEngine;

public class BabyBadPickup : MonoBehaviour
{
    [SerializeField] private float timePenalty = 30f;
    [SerializeField] private CountdownTimer countdownTimer;
    [SerializeField] private float respawnTime = 5f;

    private Collider itemCollider;
    private Renderer[] renderers;

    private void Awake()
    {
        itemCollider = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        countdownTimer.RemoveTime(timePenalty);

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        itemCollider.enabled = false;

        foreach (Renderer r in renderers)
            r.enabled = false;

        yield return new WaitForSeconds(respawnTime);

        foreach (Renderer r in renderers)
            r.enabled = true;

        itemCollider.enabled = true;
    }
}