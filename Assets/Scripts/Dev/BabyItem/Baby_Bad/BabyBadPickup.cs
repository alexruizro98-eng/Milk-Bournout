using System.Collections;
using UnityEngine;

/// <summary>
/// Bebé malo: al tocarlo resta tiempo al reloj de la carrera (RaceManager) y reaparece después.
/// El RaceHUD muestra el "-30 s" en rojo.
/// </summary>
public class BabyBadPickup : MonoBehaviour
{
    [SerializeField] private float timePenalty = 30f;
    [Tooltip("Reloj de la carrera. Si lo dejas vacío se busca en la escena.")]
    [SerializeField] private RaceManager race;
    [SerializeField] private float respawnTime = 5f;

    private Collider itemCollider;
    private Renderer[] renderers;
    private bool taken;

    private void Awake()
    {
        itemCollider = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        if (race == null) race = FindFirstObjectByType<RaceManager>();
        if (race == null)
            Debug.LogWarning($"{name}: no encontré el RaceManager; este item no restará tiempo.", this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (taken) return;

        // Vale la etiqueta Player o cualquier collider de la carriola.
        bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<StrollerController>() != null;
        if (!isPlayer) return;

        taken = true;
        if (race != null) race.RemoveTime(timePenalty);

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
        taken = false;
    }
}