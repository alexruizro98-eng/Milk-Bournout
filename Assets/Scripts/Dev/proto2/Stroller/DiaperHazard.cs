using System.Collections;
using UnityEngine;

//Pañal en la pista: al pasar sobre él, la carriola patina (pierde agarre, el volante responde menos
// y gira sola un momento).

[RequireComponent(typeof(Collider))]
public class DiaperHazard : MonoBehaviour
{
    [Header("Patinar")]
    [SerializeField] private float slipDuration = 1.6f;
    [Tooltip("0 = hielo, 1 = agarre normal.")]
    [SerializeField, Range(0f, 1f)] private float gripMultiplier = 0.08f;
    [Tooltip("Cuánto responde el volante mientras patina.")]
    [SerializeField, Range(0f, 1f)] private float steerMultiplier = 0.35f;
    [Tooltip("Giro involuntario en grados por segundo.")]
    [SerializeField] private float spinSpeed = 220f;
    [Tooltip("La carriola no patina si va más lento que esto (m/s).")]
    [SerializeField] private float minSpeed = 2f;

    [Header("Pañal")]
    [Tooltip("Si está activo, el pañal desaparece al pisarlo.")]
    [SerializeField] private bool consumeOnHit = false;
    [Tooltip("Segundos para reaparecer (solo si consumeOnHit). 0 = no reaparece.")]
    [SerializeField] private float respawnTime = 6f;

    [Header("Feedback")]
    [SerializeField] private float cameraShake = 0.25f;
    [SerializeField] private AudioClip slipSound;
    [SerializeField, Range(0f, 1f)] private float slipVolume = 0.9f;

    private Collider hazardCollider;
    private Renderer[] renderers;
    private FollowCamera cam;

    private void Awake()
    {
        hazardCollider = GetComponent<Collider>();
        hazardCollider.isTrigger = true;
        renderers = GetComponentsInChildren<Renderer>();
        cam = FindFirstObjectByType<FollowCamera>();
    }

    private void OnTriggerEnter(Collider other)
    {
        StrollerController stroller = other.GetComponentInParent<StrollerController>();
        if (stroller == null) return;
        if (stroller.ForwardSpeed < minSpeed) return;

        if (!stroller.Slip(slipDuration, gripMultiplier, steerMultiplier, spinSpeed)) return;

        if (cam != null && cameraShake > 0f) cam.AddShake(cameraShake);
        if (slipSound != null) AudioSource.PlayClipAtPoint(slipSound, stroller.transform.position, slipVolume);

        if (consumeOnHit) StartCoroutine(ConsumeRoutine());
    }

    private IEnumerator ConsumeRoutine()
    {
        hazardCollider.enabled = false;
        foreach (Renderer r in renderers) r.enabled = false;

        if (respawnTime <= 0f) yield break;
        yield return new WaitForSeconds(respawnTime);

        foreach (Renderer r in renderers) r.enabled = true;
        hazardCollider.enabled = true;
    }
}
