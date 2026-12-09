using UnityEngine;

/// <summary>
/// Obstáculo que se lanza hacia la carriola cuando se acerca.
/// Ciclo: Quieto → Aviso (tiembla) → Embestida (va hacia donde estará la carriola) → Espera → Regresa → Quieto.
/// Al chocar, la carriola lo siente como cualquier choque (StrollerImpact puede tirar bebés).
/// </summary>
[DisallowMultipleComponent]
public class ChasingObstacle : MonoBehaviour
{
    enum Phase { Idle, Warning, Lunging, Holding, Returning }

    [Header("Detección")]
    [Tooltip("Distancia (m) a la que la carriola lo activa.")]
    [SerializeField] float detectionRadius = 18f;
    [Tooltip("Solo se activa si la carriola va acercándose (no si ya lo pasó o se aleja).")]
    [SerializeField] bool onlyWhenApproaching = true;
    [Tooltip("Carriola a vigilar. Si lo dejas vacío se busca sola en la escena.")]
    [SerializeField] StrollerController stroller;

    [Header("Aviso")]
    [Tooltip("Segundos que tiembla antes de lanzarse (le da chance al jugador de reaccionar). 0 = sin aviso.")]
    [SerializeField] float warningTime = 0.5f;
    [Tooltip("Cuánto tiembla durante el aviso (m).")]
    [SerializeField] float warningShake = 0.08f;

    [Header("Embestida")]
    [SerializeField] float lungeSpeed = 16f;
    [Tooltip("Cuánto acelera hasta la velocidad de embestida (m/s²).")]
    [SerializeField] float lungeAcceleration = 40f;
    [Tooltip("Apunta a donde estará la carriola dentro de estos segundos (0 = apunta a donde está ahora).")]
    [SerializeField] float leadTime = 0.5f;
    [Tooltip("Cuánto puede girar mientras avanza para seguir a la carriola (°/s). 0 = va recto, se puede esquivar.")]
    [SerializeField] float homingTurnSpeed = 40f;
    [Tooltip("Distancia máxima (m) que se aleja de su posición inicial.")]
    [SerializeField] float maxTravel = 14f;
    [Tooltip("Mantiene su altura: solo se mueve en el plano horizontal.")]
    [SerializeField] bool keepHeight = true;
    [Tooltip("Gira sobre sí mismo mientras embiste (°/s). Útil para algo que rueda.")]
    [SerializeField] float spinSpeed = 360f;
    [Tooltip("Se detiene al golpear a la carriola.")]
    [SerializeField] bool stopOnHit = true;

    [Header("Después")]
    [Tooltip("Segundos que se queda quieto al final de la embestida.")]
    [SerializeField] float holdTime = 1.5f;
    [Tooltip("Vuelve a su lugar. Si lo desactivas se queda donde terminó.")]
    [SerializeField] bool returnHome = true;
    [SerializeField] float returnSpeed = 6f;
    [Tooltip("Puede lanzarse otra vez después de volver. Si no, solo una vez.")]
    [SerializeField] bool rearm = true;
    [Tooltip("Segundos de espera tras volver a su lugar antes de poder lanzarse otra vez.")]
    [SerializeField] float rearmDelay = 1f;

    [Header("Feedback (opcional)")]
    [SerializeField] float cameraShakeOnHit = 0.3f;
    [SerializeField] AudioClip warningSound;
    [SerializeField] AudioClip lungeSound;
    [SerializeField, Range(0f, 1f)] float volume = 0.8f;

    Rigidbody rb;
    Rigidbody strollerRb;
    FollowCamera cam;
    Phase phase = Phase.Idle;
    float phaseTimer;
    float currentSpeed;
    Vector3 homePosition;
    Quaternion homeRotation;
    Vector3 direction;
    bool used;

    void Awake()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;

        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        if (stroller == null) stroller = FindFirstObjectByType<StrollerController>();
        cam = FindFirstObjectByType<FollowCamera>();
        if (stroller != null) strollerRb = stroller.GetComponent<Rigidbody>();

        if (stroller == null)
            Debug.LogWarning($"{name}: no encontré la carriola; el obstáculo no se activará.", this);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        phaseTimer += dt;

        switch (phase)
        {
            case Phase.Idle: UpdateIdle(); break;
            case Phase.Warning: UpdateWarning(); break;
            case Phase.Lunging: UpdateLunge(dt); break;
            case Phase.Holding: UpdateHold(); break;
            case Phase.Returning: UpdateReturn(dt); break;
        }
    }

    void UpdateIdle()
    {
        if (stroller == null || (used && !rearm)) return;
        if (phaseTimer < rearmDelay) return;

        Vector3 toMe = rb.position - stroller.transform.position;
        if (keepHeight) toMe.y = 0f;
        if (toMe.magnitude > detectionRadius) return;

        if (onlyWhenApproaching)
        {
            Vector3 velocity = strollerRb.linearVelocity;
            if (Vector3.Dot(velocity, toMe) <= 0f) return;
        }

        SetPhase(Phase.Warning);
        Play(warningSound);
    }

    void UpdateWarning()
    {
        // Tiembla en su sitio.
        Vector3 jitter = Random.insideUnitSphere * warningShake;
        if (keepHeight) jitter.y = 0f;
        rb.MovePosition(homePosition + jitter);

        if (phaseTimer >= warningTime)
        {
            rb.MovePosition(homePosition);
            Vector3 aim = AimPoint() - rb.position;
            if (keepHeight) aim.y = 0f;
            direction = aim.sqrMagnitude > 0.01f ? aim.normalized : transform.forward;

            currentSpeed = 0f;
            used = true;
            SetPhase(Phase.Lunging);
            Play(lungeSound);
        }
    }

    void UpdateLunge(float dt)
    {
        // Sigue un poco a la carriola (si homingTurnSpeed > 0).
        if (homingTurnSpeed > 0f && stroller != null)
        {
            Vector3 aim = AimPoint() - rb.position;
            if (keepHeight) aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f)
                direction = Vector3.RotateTowards(direction, aim.normalized, homingTurnSpeed * Mathf.Deg2Rad * dt, 0f);
        }

        currentSpeed = Mathf.MoveTowards(currentSpeed, lungeSpeed, lungeAcceleration * dt);
        Vector3 next = rb.position + direction * currentSpeed * dt;

        Vector3 fromHome = next - homePosition;
        if (keepHeight) fromHome.y = 0f;
        if (fromHome.magnitude >= maxTravel)
        {
            rb.MovePosition(homePosition + fromHome.normalized * maxTravel + (keepHeight ? Vector3.up * (rb.position.y - homePosition.y) : Vector3.zero));
            EndLunge();
            return;
        }

        rb.MovePosition(next);
        if (spinSpeed != 0f)
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, spinSpeed * dt, 0f));
    }

    void UpdateHold()
    {
        if (phaseTimer < holdTime) return;

        if (returnHome) SetPhase(Phase.Returning);
        else if (rearm) { homePosition = rb.position; SetPhase(Phase.Idle); }
        else enabled = false;
    }

    void UpdateReturn(float dt)
    {
        Vector3 next = Vector3.MoveTowards(rb.position, homePosition, returnSpeed * dt);
        rb.MovePosition(next);
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, homeRotation, 360f * dt));

        if ((next - homePosition).sqrMagnitude < 0.0004f)
        {
            rb.MovePosition(homePosition);
            rb.MoveRotation(homeRotation);
            SetPhase(Phase.Idle);
        }
    }

    // Punto al que apunta: la carriola, adelantado por su velocidad.
    Vector3 AimPoint()
    {
        Vector3 point = stroller.transform.position;
        if (leadTime > 0f)
            point += strollerRb.linearVelocity * leadTime; 
        return point;
    }

    void EndLunge()
    {
        SetPhase(Phase.Holding);
    }

    void SetPhase(Phase next)
    {
        phase = next;
        phaseTimer = 0f;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (phase != Phase.Lunging) return;
        if (collision.collider.GetComponentInParent<StrollerController>() == null) return;

        if (cam != null && cameraShakeOnHit > 0f) cam.AddShake(cameraShakeOnHit);
        if (stopOnHit) EndLunge();
    }

    void Play(AudioClip clip)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, volume);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? homePosition : transform.position;
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.9f);
        Gizmos.DrawWireSphere(center, detectionRadius);
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(center, maxTravel);
    }
}
