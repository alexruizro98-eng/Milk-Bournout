using UnityEngine;

/// <summary>
/// Carriola arcade: adelante, atrás, giro, aceleración con curva, derrape, salto y turbo.
/// Funciona en zonas planas y también sobre rampas, paredes y loops: se pega a la superficie
/// que tiene debajo, se inclina para seguirla y avanza sobre ella.
/// Lee un IStrollerInput y los valores de un StrollerStats.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class StrollerController : MonoBehaviour
{
    [SerializeField] StrollerStats stats;

    [Header("Suelo")]
    [SerializeField] LayerMask groundMask = ~0;
    [Tooltip("Margen extra (m) bajo el collider para detectar la superficie. La distancia total se calcula sola según el tamaño del collider. En curvas cerradas, súbelo un poco.")]
    [SerializeField] float groundCheckMargin = 0.3f;

    float groundCheckDistance;
    Rigidbody rb;
    IStrollerInput input;

    float forwardSpeed;
    bool grounded;
    Vector3 groundNormal = Vector3.up;
    float timeSinceGround;
    //bool jumpRequested;
    //bool prevJumpHeld;
    bool drifting;

    // Patinazo (pañal): mientras dura, casi no hay agarre lateral, el volante responde menos y la carriola gira sola.
    float slipTimer;
    float slipDuration;
    float slipGripMultiplier = 1f;
    float slipSteerMultiplier = 1f;
    float slipSpin;
    float slipSpinDir = 1f;
    float driftDirection;
    bool turboRequested;
    bool prevTurboHeld;
    float turboTimer;
    float turboCooldownTimer;
    float turboAccessTimer;

    /// <summary>true mientras el turbo está empujando.</summary>
    public bool IsTurboActive => turboTimer > 0f;
    /// <summary>true si pulsar Q ahora mismo activaría el turbo (hay permiso y no está en espera).</summary>
    public bool CanUseTurbo => HasTurboAccess && turboCooldownTimer <= 0f && turboTimer <= 0f;
    /// <summary>Segundos de espera antes de poder volver a usar el turbo.</summary>
    public float TurboCooldownRemaining => Mathf.Max(0f, turboCooldownTimer);
    /// <summary>0..1: cuánto queda del permiso de turbo (para el biberón).</summary>
    public float TurboAccessFraction => stats.turboAccessDuration > 0f ? Mathf.Clamp01(turboAccessTimer / stats.turboAccessDuration) : 0f;
    /// <summary>Velocidad máxima sin turbo y con turbo (para la barra de velocidad).</summary>
    public float MaxSpeed => stats.maxForwardSpeed;
    public float MaxTurboSpeed => stats.maxForwardSpeed * stats.turboMultiplier;
    /// <summary>true mientras el jugador tiene el permiso de turbo (recogió el item y no se acabó el tiempo).</summary>
    public bool HasTurboAccess => turboAccessTimer > 0f;
    /// <summary>Segundos restantes de permiso de turbo. Útil para el HUD.</summary>
    public float TurboAccessRemaining => Mathf.Max(0f, turboAccessTimer);

    // Estado de solo lectura para animación, cámara, audio y HUD (WheelController, etc.).
    /// <summary>Velocidad con signo en el eje de avance (negativa = reversa).</summary>
    public float ForwardSpeed => forwardSpeed;
    public bool IsGrounded => grounded;
    /// <summary>Layers que cuentan como pista. Lo usan otros scripts (OffTrackDetector) para no duplicar el dato.</summary>
    public LayerMask GroundMask => groundMask;
    public bool IsDrifting => drifting;

    public bool IsSlipping => slipTimer > 0f;

    /// <summary>1 al empezar el patinazo, 0 al terminar (para HUD o efectos).</summary>
    public float SlipFraction => slipDuration > 0f ? Mathf.Clamp01(slipTimer / slipDuration) : 0f;

    /// <summary>Se dispara al empezar un patinazo.</summary>
    public event System.Action OnSlipStarted;

    /// <summary>
    /// Hace patinar la carriola. gripMultiplier: 0 = hielo, 1 = normal. steerMultiplier: cuánto responde el volante.
    /// spinSpeed: grados/segundo de giro involuntario (se va apagando). Si ya patina, no se reinicia.
    /// </summary>
    public bool Slip(float duration, float gripMultiplier = 0.08f, float steerMultiplier = 0.35f, float spinSpeed = 220f)
    {
        if (slipTimer > 0f || duration <= 0f) return false;

        slipTimer = slipDuration = duration;
        slipGripMultiplier = Mathf.Clamp01(gripMultiplier);
        slipSteerMultiplier = Mathf.Clamp01(steerMultiplier);
        slipSpin = spinSpeed;

        // Gira hacia donde el jugador ya estaba girando; si va recto, al azar.
        float steer = input != null ? input.Steer : 0f;
        slipSpinDir = Mathf.Abs(steer) > 0.1f ? Mathf.Sign(steer) : (Random.value < 0.5f ? -1f : 1f);

        drifting = false;
        OnSlipStarted?.Invoke();
        return true;
    }
    /// <summary>-1 = derrapa a la izquierda, 1 = a la derecha, 0 = no derrapa.</summary>
    public float DriftDirection => drifting ? driftDirection : 0f;

    /// <summary>Lo llama el item: habilita la tecla de turbo durante turboAccessDuration segundos.</summary>
    public void GrantTurbo()
    {
        turboAccessTimer = stats.turboAccessDuration;
    }

    /// <summary>Limpia el estado de movimiento (lo usa StrollerRespawn al reaparecer).</summary>
    public void ResetMotion()
    {
        forwardSpeed = 0f;
        drifting = false;
        slipTimer = 0f;
        turboTimer = 0f;
        //jumpRequested = false;
        groundNormal = Vector3.up;
        timeSinceGround = 10f;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false; // la gravedad (y la adherencia a superficies) las aplicamos nosotros
        rb.constraints = RigidbodyConstraints.None;

        // La rotación la decide este script (SteerAndAlign), no la física. Con una inercia enorme, la fricción
        // del suelo o los choques apenas pueden hacer girar la carriola (sobre todo si el chasis es una esfera,
        // que de otro modo "rodaría" y se desviaría sola).
        rb.inertiaTensor = Vector3.one * 1000f;
        rb.inertiaTensorRotation = Quaternion.identity;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        input = GetComponent<IStrollerInput>();
        CacheGroundCheckDistance();
    }

    // La gravedad la aplica este script. Si el script se desactiva (por ejemplo al perder la partida),
    // se le devuelve la gravedad normal al Rigidbody; si no, la carriola se quedaría flotando.
    void OnEnable()
    {
        if (rb != null) rb.useGravity = false;
    }

    void OnDisable()
    {
        if (rb != null) rb.useGravity = true;
    }

    // Mide desde el pivote hasta la base de los colliders, así funciona con cubo, esfera o cualquier forma y escala.
    void CacheGroundCheckDistance()
    {
        Bounds bounds = default;
        bool found = false;
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger) continue;
            if (!found) { bounds = c.bounds; found = true; }
            else bounds.Encapsulate(c.bounds);
        }

        float pivotToBottom = found ? Mathf.Max(0.1f, rb.position.y - bounds.min.y) : 0.5f;
        groundCheckDistance = pivotToBottom + groundCheckMargin;
    }

    // Salto y turbo se leen en Update para no perder pulsaciones cortas entre pasos de física.
    void Update()
    {
        //bool jumpHeld = input.Jump;
       // if (jumpHeld && !prevJumpHeld) jumpRequested = true;
        //prevJumpHeld = jumpHeld;

        bool turboHeld = input.Turbo;
        if (turboHeld && !prevTurboHeld) turboRequested = true;
        prevTurboHeld = turboHeld;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        if (slipTimer > 0f) slipTimer -= dt;

        CheckGround(dt);
        UpdateDrift();
        UpdateTurbo(dt);

        Vector3 velocity = rb.linearVelocity; // Unity 2022 o anterior: rb.velocity

        if (grounded)
            velocity = GroundMovement(velocity, dt);

        // Salto: impulso en la dirección de la normal de la superficie (en suelo plano = hacia arriba).
       // if (jumpRequested && grounded)
        //{
        //    float normalSpeed = Vector3.Dot(velocity, groundNormal);
         //   if (normalSpeed <= 0.1f)
         //       velocity += groundNormal * (stats.jumpVelocity - normalSpeed);
       // }
       // jumpRequested = false;

        // Sobre una superficie: adherencia hacia ella (suelo, pared o techo).
        // En el aire, o justo al saltar: gravedad normal del mundo.
        bool leavingSurface = grounded && Vector3.Dot(velocity, groundNormal) > 0.5f;
        if (grounded && !leavingSurface)
            velocity -= groundNormal * (stats.surfaceAdhesion * dt);
        else
            velocity += Physics.gravity * (stats.gravityMultiplier * dt);

        rb.linearVelocity = velocity;
        SteerAndAlign(dt);
    }

    // Detecta la superficie que hay bajo la carriola (según SU abajo, no el del mundo).
    void CheckGround(float dt)
    {
        Vector3 down = rb.rotation * Vector3.down;

        if (Physics.Raycast(rb.position, down, out RaycastHit hit, groundCheckDistance,
                            groundMask, QueryTriggerInteraction.Ignore))
        {
            // Normal suavizada: evita temblor en mallas facetadas (rampas curvas).
            groundNormal = grounded
                ? Vector3.Slerp(groundNormal, hit.normal, Mathf.Clamp01(stats.normalSmoothing * dt)).normalized
                : hit.normal;
            timeSinceGround = 0f;
        }
        else
        {
            timeSinceGround += dt;
        }

        grounded = timeSinceGround <= stats.groundGraceTime;
        if (!grounded) groundNormal = Vector3.up;
    }

    // Aceleración con curva y agarre lateral, sobre el plano de la superficie.
    Vector3 GroundMovement(Vector3 velocity, float dt)
    {
        Quaternion rotation = rb.rotation;
        Vector3 fwd = Vector3.ProjectOnPlane(rotation * Vector3.forward, groundNormal).normalized;
        Vector3 right = Vector3.Cross(groundNormal, fwd);

        forwardSpeed = Vector3.Dot(velocity, fwd);
        float lateralSpeed = Vector3.Dot(velocity, right);
        float normalSpeed = Vector3.Dot(velocity, groundNormal);

        float throttle = input.Throttle;
        bool turbo = turboTimer > 0f && throttle >= 0f;
        float maxForward = stats.maxForwardSpeed * (turbo ? stats.turboMultiplier : 1f);

        float target = throttle >= 0f
            ? throttle * maxForward
            : throttle * stats.maxReverseSpeed;
        if (turbo) target = maxForward; // el turbo empuja aunque no aceleres

        // En paredes y techos nunca te quedas parado: hay una velocidad mínima hacia adelante.
        bool steep = groundNormal.y < stats.steepNormalY;
        bool forced = steep && !turbo && target < stats.steepMinSpeed;
        if (forced) target = stats.steepMinSpeed;

        float rate;
        if (turbo)
            rate = stats.turboAcceleration;
        else if (forced)
            rate = stats.acceleration;
        else if (Mathf.Approximately(throttle, 0f))
            rate = stats.coastDeceleration;
        else if (Mathf.Abs(forwardSpeed) > 0.1f && Mathf.Sign(throttle) != Mathf.Sign(forwardSpeed))
            rate = stats.brakeDeceleration;
        else
            rate = stats.acceleration * stats.accelerationCurve.Evaluate(
                Mathf.Clamp01(Mathf.Abs(forwardSpeed) / maxForward));

        forwardSpeed = Mathf.MoveTowards(forwardSpeed, target, rate * dt);

        float grip = drifting ? stats.driftGrip : stats.lateralGrip;
        if (slipTimer > 0f) grip *= slipGripMultiplier;
        lateralSpeed = Mathf.MoveTowards(lateralSpeed, 0f, grip * dt);

        return fwd * forwardSpeed
             + right * lateralSpeed
             + groundNormal * normalSpeed;
    }

    void UpdateDrift()
    {
        bool wantsDrift = input.Drift && slipTimer <= 0f;

        if (!drifting)
        {
            if (wantsDrift && grounded && forwardSpeed >= stats.minDriftSpeed && Mathf.Abs(input.Steer) > 0.3f)
            {
                drifting = true;
                driftDirection = Mathf.Sign(input.Steer);
            }
        }
        else if (!wantsDrift || forwardSpeed < stats.minDriftSpeed * 0.6f)
        {
            drifting = false;
        }
    }

    void UpdateTurbo(float dt)
    {
        turboTimer -= dt;
        turboCooldownTimer -= dt;
        turboAccessTimer -= dt;

        // Q solo funciona si el jugador tiene el permiso del item y ya pasó la espera entre turbos.
        if (turboRequested && HasTurboAccess && turboCooldownTimer <= 0f)
        {
            turboTimer = stats.turboDuration;
            turboCooldownTimer = stats.turboCooldown;
        }
        turboRequested = false;
    }

    // Gira (volante) e inclina la carriola para seguir la superficie.
    // La rotación se aplica como velocidad angular, así la física siempre respeta el resultado.
    void SteerAndAlign(float dt)
    {
        float steer = input.Steer;

        // En derrape, girar a favor cierra la curva y girar en contra la abre.
        if (drifting)
        {
            float t = (steer * driftDirection + 1f) * 0.5f;
            steer = driftDirection * Mathf.Lerp(stats.driftMinSteer, stats.driftMaxSteer, t);
        }

        if (slipTimer > 0f) steer *= slipSteerMultiplier;

        float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / stats.fullTurnSpeed);
        float reverseSign = forwardSpeed >= 0f ? 1f : -1f;
        float yawDegrees = steer * stats.turnSpeed * speedFactor * reverseSign * dt; // giro de este paso

        // Giro involuntario del patinazo: fuerte al inicio y se apaga al terminar.
        if (slipTimer > 0f && grounded)
            yawDegrees += slipSpinDir * slipSpin * SlipFraction * speedFactor * dt;

        Quaternion current = rb.rotation;

        // 1) Inclinación: el "arriba" de la carriola se acerca a la normal de la superficie
        //    (en el aire, se endereza hacia el arriba del mundo).
        Vector3 targetUp = grounded ? groundNormal : Vector3.up;
        float alignSpeed = grounded ? stats.groundAlignSpeed : stats.airAlignSpeed;
        Quaternion aligned = Quaternion.FromToRotation(current * Vector3.up, targetUp) * current;
        Quaternion target = Quaternion.Slerp(current, aligned, Mathf.Clamp01(alignSpeed * dt));

        // 2) Giro del volante alrededor de su propio eje "arriba" (no del eje Y del mundo).
        target = Quaternion.AngleAxis(yawDegrees, target * Vector3.up) * target;

        // 3) Velocidad angular necesaria para llegar a esa rotación en este paso.
        Quaternion delta = target * Quaternion.Inverse(current);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;

        rb.angularVelocity = Mathf.Abs(angle) > 0.001f
            ? axis * (angle * Mathf.Deg2Rad / dt)
            : Vector3.zero;
    }
}