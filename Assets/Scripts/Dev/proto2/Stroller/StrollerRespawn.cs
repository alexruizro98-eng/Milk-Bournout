using UnityEngine;

/// <summary>
/// Devuelve la carriola a su posición inicial en tres casos:
///   1) El jugador pulsa R.
///   2) Se atora: acelera pero casi no se mueve durante varios segundos.
///   3) Se cae del mapa.
/// La posición inicial es donde está la carriola al darle Play.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class StrollerRespawn : MonoBehaviour
{
    [Header("Atorado")]
    [Tooltip("Por debajo de esta velocidad (m/s) se considera detenida.")]
    [SerializeField] float stuckSpeed = 0.5f;
    [Tooltip("Segundos acelerando sin moverse antes de reaparecer.")]
    [SerializeField] float stuckTime = 3f;

    [Header("Caída")]
    [Tooltip("Metros por debajo de la altura inicial a los que se considera que cayó del mapa.")]
    [SerializeField] float fallDistance = 20f;

    [Header("Vueltas (opcional)")]
    [Tooltip("Si lo asignas, reaparece en el último punto de control cruzado en lugar de en la salida.")]
    [SerializeField] LapTracker lapTracker;

    Rigidbody rb;
    IStrollerInput input;
    StrollerController controller;

    Vector3 startPosition;
    Quaternion startRotation;
    bool respawnRequested;
    bool prevRespawnHeld;
    float stuckTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        input = GetComponent<IStrollerInput>();
        controller = GetComponent<StrollerController>();

        // Si no se asignó a mano, se busca el LapTracker de la escena para reaparecer en el último checkpoint.
        if (lapTracker == null) lapTracker = FindFirstObjectByType<LapTracker>();

        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    // La pulsación se lee en Update para no perderla entre pasos de física.
    void Update()
    {
        bool held = input.Respawn;
        if (held && !prevRespawnHeld) respawnRequested = true;
        prevRespawnHeld = held;
    }

    void FixedUpdate()
    {
        if (respawnRequested || HasFallen() || IsStuck(Time.fixedDeltaTime))
            Respawn();
    }

    bool HasFallen()
    {
        return transform.position.y < startPosition.y - fallDistance;
    }

    bool IsStuck(float dt)
    {
        // Velocidad total (con componente vertical): en la subida de un loop la velocidad horizontal puede ser ~0.
        Vector3 velocity = rb.linearVelocity; // Unity 2022 o anterior: rb.velocity

        bool tryingToMove = Mathf.Abs(input.Throttle) > 0.1f;
        if (tryingToMove && velocity.magnitude < stuckSpeed)
            stuckTimer += dt;
        else
            stuckTimer = 0f;

        return stuckTimer >= stuckTime;
    }

    void Respawn()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        Vector3 position = startPosition;
        Quaternion rotation = startRotation;
        if (lapTracker != null && lapTracker.TryGetRespawnPose(out Vector3 cpPosition, out Quaternion cpRotation))
        {
            position = cpPosition;
            rotation = cpRotation;
            Debug.Log($"[Respawn] Reaparece en el último checkpoint ({position}).", this);
        }
        else
        {
            Debug.Log(lapTracker == null
                ? "[Respawn] Reaparece en la salida: no hay LapTracker en la escena."
                : "[Respawn] Reaparece en la salida: aún no has cruzado ningún checkpoint (o la carrera no ha empezado).", this);
        }
        rb.position = position;
        rb.rotation = rotation;

        controller.ResetMotion();

        respawnRequested = false;
        stuckTimer = 0f;
    }
}