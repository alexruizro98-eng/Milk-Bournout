using System.Collections;
using UnityEngine;

/// <summary>
/// Un bebé. Tiene tres estados:
///   Waiting = esperando en la pista (solo se ve su zona de recogida).
///   Riding  = a bordo de una carriola, sentado en un asiento y sin física.
///   Ejected = expulsado: objeto con física que rueda y puede recogerse de nuevo.
/// No decide cuándo se sube o se cae: eso lo hace StrollerPassengers.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Baby : MonoBehaviour
{
    public enum State { Waiting, Riding, Ejected }

    [SerializeField] BabyDefinition definition;

    [Header("Animación")]
    [Tooltip("Altura del saltito al subirse al asiento (m).")]
    [SerializeField] float boardHopHeight = 1f;
    [Tooltip("Cuánto gira (rad/s) al salir volando.")]
    [SerializeField] float ejectedSpin = 3f;

    [Header("Pérdida")]
    [Tooltip("Un bebé expulsado que nadie recoge (o que cae del mapa) vuelve a su lugar original en vez de desaparecer. " +
             "Imprescindible si la victoria exige llevar a TODOS los bebés.")]
    [SerializeField] bool respawnAtOrigin = true;
    [Tooltip("Metros por debajo de su origen a los que se considera caído del mapa.")]
    [SerializeField] float fallResetDistance = 40f;

    [Header("Squash & stretch")]
    [Tooltip("Hijo con el modelo del bebé (el que se deforma). Opcional: si lo dejas vacío se detecta solo y se envuelve en un pivote en los pies.")]
    [SerializeField] Transform visual;
    [Tooltip("Cuánto se estira al saltar al asiento (0.3 = +30 % de alto).")]
    [SerializeField] float boardStretch = 0.3f;
    [Tooltip("Cuánto se aplasta al caer en el asiento.")]
    [SerializeField] float boardLandSquash = 0.35f;
    [Tooltip("Cuánto se estira al salir expulsado.")]
    [SerializeField] float ejectStretch = 0.45f;
    [Tooltip("Aplastamiento máximo al rebotar contra el suelo.")]
    [SerializeField] float impactSquashMax = 0.4f;
    [Tooltip("Duración del rebote elástico (s).")]
    [SerializeField] float springTime = 0.55f;
    [Tooltip("Cuántas oscilaciones da el rebote.")]
    [SerializeField] float springBounces = 2.5f;

    [Header("Pose sentado (solo afecta al modelo, no al bebé)")]
    [Tooltip("Mueve el modelo, en metros del mundo, respecto al asiento. Y negativo lo hunde en la carriola. Empieza en 0.")]
    [SerializeField] Vector3 sitOffset = Vector3.zero;
    [Tooltip("Giro del modelo sobre el eje vertical (grados). 180 = mira hacia el otro lado.")]
    [SerializeField] float sitYaw = 0f;
    [Tooltip("Se recarga hacia atrás (grados).")]
    [SerializeField] float sitTiltBack = 0f;
    [Tooltip("Altura al sentarse (1 = normal, 0.85 = 15 % más bajo).")]
    [SerializeField][Range(0.5f, 1f)] float sitHeightScale = 1f;

    [Header("Estabilidad")]
    [Tooltip("A bordo, por debajo de esta fracción de estabilidad (0..1) el bebé empieza a tambalearse.")]
    [Range(0f, 1f)]
    [SerializeField] float wobbleStart = 0.55f;
    [Tooltip("Inclinación máxima del tambaleo (grados) cuando está a punto de caerse.")]
    [SerializeField] float wobbleMaxAngle = 22f;
    [Tooltip("Oscilaciones por segundo del tambaleo al empezar y al estar a punto de caer.")]
    [SerializeField] Vector2 wobbleFrequency = new Vector2(1.2f, 3.5f);

    Vector3 visualBase = Vector3.one;
    Vector3 activeBase = Vector3.one; // visualBase con la pose actual (sentado o de pie)
    Vector3 visualHome;               // posición local original del pivote del modelo
    Vector3 posePosition;             // posición local actual del pivote (sentado o de pie)
    Quaternion poseRotation = Quaternion.identity;
    Coroutine springRoutine;
    float stability;
    float wobblePhase;

    Rigidbody rb;
    Collider[] colliders; // TODOS los colliders del bebé y sus hijos: los sólidos y los triggers
    State state = State.Waiting;
    float pickupAllowedTime;
    float despawnTime;
    Transform originParent;
    Vector3 originPosition;
    Quaternion originRotation;
    Vector3 originLocalScale;
    Vector3 baseWorldScale; // tamaño real del bebé, que debe conservar siempre

    /// <summary>Todos los bebés activos de la escena (para indicadores de UI).</summary>
    public static readonly System.Collections.Generic.List<Baby> All = new System.Collections.Generic.List<Baby>();

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public BabyDefinition Definition => definition;
    public State CurrentState => state;

    /// <summary>Estabilidad máxima (de su BabyDefinition; 100 si no tiene).</summary>
    public float MaxStability => definition != null && definition.maxStability > 0f ? definition.maxStability : 100f;
    /// <summary>Estabilidad actual: baja con rampas, derrapes y patinazos; al llegar a 0 se cae de la carriola.</summary>
    public float Stability => stability;
    public float Stability01 => Mathf.Clamp01(stability / MaxStability);

    /// <summary>Resta estabilidad (solo importa a bordo). Devuelve la que queda.</summary>
    public float DrainStability(float amount)
    {
        stability = Mathf.Clamp(stability - amount, 0f, MaxStability);
        return stability;
    }

    /// <summary>Recupera estabilidad. Devuelve la que hay ahora.</summary>
    public float RestoreStability(float amount)
    {
        stability = Mathf.Clamp(stability + amount, 0f, MaxStability);
        return stability;
    }

    /// <summary>true si una carriola puede recogerlo ahora mismo.</summary>
    public bool CanBePickedUp =>
        state == State.Waiting || (state == State.Ejected && Time.time >= pickupAllowedTime);

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        baseWorldScale = transform.lossyScale;
        stability = MaxStability;
        colliders = GetComponentsInChildren<Collider>(true);

        SetupVisual();

        originParent = transform.parent;
        originPosition = transform.position;
        originRotation = transform.rotation;
        originLocalScale = transform.localScale;

        bool hasSolid = false, hasTrigger = false;
        foreach (Collider c in colliders)
        {
            if (c.isTrigger) hasTrigger = true;
            else hasSolid = true;
        }
        if (!hasSolid || !hasTrigger)
            Debug.LogWarning($"{name}: el bebé necesita un collider sólido (para rodar al caer) y un collider con 'Is Trigger' (zona de recogida).", this);

        // Estado inicial: esperando en la pista.
        state = State.Waiting;
        rb.isKinematic = true;
        rb.detectCollisions = true;
        SetColliders(solid: false, trigger: true);
    }

    void Update()
    {
        if (state == State.Riding) { UpdateWobble(); return; }

        // Un bebé expulsado que nadie recoge desaparece.
        if (state != State.Ejected) return;

        bool timedOut = Time.time >= despawnTime;
        bool fell = transform.position.y < originPosition.y - fallResetDistance;
        if (!timedOut && !fell) return;

        if (respawnAtOrigin) ResetToOrigin();
        else Destroy(gameObject);
    }

    /// <summary>La carriola lo sube a un asiento (con un saltito).</summary>
    public void BoardSeat(Transform seat, float travelTime)
    {
        StopAllCoroutines();
        springRoutine = null;
        SetPose(seated: true);
        ResetDeform();
        stability = MaxStability;
        wobblePhase = Random.value * 6.28f;
        state = State.Riding;

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero; // Unity 2022 o anterior: rb.velocity
            rb.angularVelocity = Vector3.zero;
        }
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.None;

        // A bordo no puede interactuar con NADA: sin colliders activos y sin detección de colisiones.
        // Si algún collider suyo siguiera activo dentro de la carriola, la empujaría hacia arriba (levitaría).
        SetColliders(solid: false, trigger: false);
        rb.detectCollisions = false;

        transform.SetParent(seat, true);
        transform.localScale = LocalScaleUnder(seat); // no confiar en el escalado automático de SetParent
        StartCoroutine(MoveToSeat(seat, travelTime));
    }

    /// <summary>Sale expulsado con la velocidad dada. No colisiona con la carriola de la que salió.</summary>
    public void Eject(Vector3 velocity, Collider[] strollerColliders, float pickupDelay, float lifetime)
    {
        StopAllCoroutines();
        springRoutine = null;
        SetPose(seated: false); // se levanta
        ResetDeform(); // quita el tambaleo
        state = State.Ejected;

        // Se suelta conservando posición y giro, y se le devuelve su tamaño original de forma explícita.
        Vector3 worldPosition = transform.position;
        Quaternion worldRotation = transform.rotation;
        transform.SetParent(null, false);
        transform.SetPositionAndRotation(worldPosition, worldRotation);
        transform.localScale = baseWorldScale;

        rb.detectCollisions = true;
        SetColliders(solid: true, trigger: true);

        // Ningún collider sólido del bebé choca con la carriola de la que salió
        // (así no puede quedar encima de él, ni empujarla ni sostenerla en el aire).
        foreach (Collider baby in colliders)
        {
            if (baby.isTrigger) continue;
            foreach (Collider stroller in strollerColliders)
                Physics.IgnoreCollision(baby, stroller, true);
        }

        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.insideUnitSphere * ejectedSpin;

        pickupAllowedTime = Time.time + pickupDelay;
        despawnTime = Time.time + lifetime;

        Squash(ejectStretch); // salta con un estirón y se asienta con rebote elástico
    }

    /// <summary>Vuelve a su sitio original, esperando en la pista como al empezar.</summary>
    public void ResetToOrigin()
    {
        StopAllCoroutines();
        springRoutine = null;
        SetPose(seated: false);
        ResetDeform();
        stability = MaxStability;

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero; // Unity 2022 o anterior: rb.velocity
            rb.angularVelocity = Vector3.zero;
        }
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.detectCollisions = true;

        state = State.Waiting;
        transform.SetParent(originParent, false);
        transform.SetPositionAndRotation(originPosition, originRotation);
        transform.localScale = originLocalScale;
        SetColliders(solid: false, trigger: true);
    }

    /// <summary>Deformación elástica: positivo = se estira (alto), negativo = se aplasta. Vuelve a la normalidad solo.</summary>
    public void Squash(float amount)
    {
        if (visual == null) return;
        if (springRoutine != null) StopCoroutine(springRoutine);
        springRoutine = StartCoroutine(Spring(amount));
    }

    // Envuelve el modelo en un pivote propio ("SquashPivot") colocado en sus pies.
    // Así la deformación no depende de dónde esté el pivote del modelo ni choca con su Animator.
    void SetupVisual()
    {
        Transform model = visual;
        if (model == null)
        {
            foreach (Transform child in transform)
                if (child.GetComponentInChildren<Renderer>(true) != null) { model = child; break; }
        }
        if (model == null)
        {
            Debug.LogWarning($"{name}: no encontré el modelo en un objeto hijo, así que no habrá squash & stretch. " +
                             "Mete el modelo dentro de un objeto hijo del bebé (o asígnalo en 'Visual').", this);
            return;
        }

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        Transform pivot = new GameObject("SquashPivot").transform;
        pivot.SetParent(transform, false);
        pivot.position = feet;
        model.SetParent(pivot, true); // conserva su posición y tamaño en el mundo

        visual = pivot;
        visualBase = pivot.localScale;
        activeBase = visualBase;
        visualHome = pivot.localPosition;
        posePosition = visualHome;
    }

    IEnumerator Spring(float amount)
    {
        for (float t = 0f; t < springTime; t += Time.deltaTime)
        {
            float k = t / springTime;
            // Oscilación amortiguada: arranca en 'amount' y se apaga.
            float d = amount * Mathf.Cos(k * springBounces * Mathf.PI * 2f) * Mathf.Pow(1f - k, 2f);
            SetDeform(d);
            yield return null;
        }
        ResetDeform();
        springRoutine = null;
    }

    // Conserva el volumen: si se estira en Y, se afina en X/Z (y al revés).
    void SetDeform(float d)
    {
        if (visual == null) return;
        d = Mathf.Clamp(d, -0.8f, 1.5f);
        float y = 1f + d;
        float xz = 1f / Mathf.Sqrt(y);
        visual.localScale = new Vector3(activeBase.x * xz, activeBase.y * y, activeBase.z * xz);
    }

    void ResetDeform()
    {
        if (visual == null) return;
        visual.localScale = activeBase;
        visual.localRotation = poseRotation;
        visual.localPosition = posePosition;
    }

    // Pose del modelo: sentado (con offset, giro, recargado y más bajo) o de pie. No toca el objeto raíz del bebé.
    void SetPose(bool seated)
    {
        if (!seated)
        {
            activeBase = visualBase;
            poseRotation = Quaternion.identity;
            posePosition = visualHome;
            return;
        }

        activeBase = new Vector3(visualBase.x, visualBase.y * sitHeightScale, visualBase.z);
        poseRotation = Quaternion.Euler(-sitTiltBack, sitYaw, 0f);

        // 'sitOffset' está en metros del mundo: se convierte a unidades locales del bebé.
        Vector3 scale = transform.lossyScale;
        Vector3 local = new Vector3(
            Mathf.Approximately(scale.x, 0f) ? 0f : sitOffset.x / scale.x,
            Mathf.Approximately(scale.y, 0f) ? 0f : sitOffset.y / scale.y,
            Mathf.Approximately(scale.z, 0f) ? 0f : sitOffset.z / scale.z);
        posePosition = visualHome + local;
    }

    // Tambaleo a bordo: más fuerte y rápido mientras menos estabilidad le queda.
    void UpdateWobble()
    {
        if (visual == null) return;

        float k = wobbleStart <= 0f ? 0f : Mathf.Clamp01(1f - Stability01 / wobbleStart);
        if (k <= 0f)
        {
            visual.localRotation = poseRotation;
            return;
        }

        wobblePhase += Time.deltaTime * Mathf.Lerp(wobbleFrequency.x, wobbleFrequency.y, k) * 6.2832f;
        float side = Mathf.Sin(wobblePhase) * wobbleMaxAngle * k;
        float fore = Mathf.Sin(wobblePhase * 0.73f + 1.3f) * wobbleMaxAngle * 0.5f * k;
        visual.localRotation = poseRotation * Quaternion.Euler(fore, 0f, side);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (state != State.Ejected) return;
        float speed = collision.relativeVelocity.magnitude;
        if (speed > 3f) Squash(-Mathf.Min(impactSquashMax, speed * 0.05f));
    }

    IEnumerator MoveToSeat(Transform seat, float travelTime)
    {
        Vector3 startPosition = transform.localPosition;
        Quaternion startRotation = transform.localRotation;

        for (float t = 0f; t < travelTime; t += Time.deltaTime)
        {
            float k = t / travelTime;
            Vector3 position = Vector3.Lerp(startPosition, Vector3.zero, k);
            position.y += Mathf.Sin(k * Mathf.PI) * boardHopHeight; // arco del salto
            transform.localPosition = position;
            transform.localRotation = Quaternion.Slerp(startRotation, Quaternion.identity, k);
            transform.localScale = LocalScaleUnder(seat);
            SetDeform(boardStretch * Mathf.Sin(k * Mathf.PI)); // se estira en el aire
            yield return null;
        }

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity; // sentado y derecho
        transform.localScale = LocalScaleUnder(seat);

        Squash(-boardLandSquash); // aterriza aplastado y rebota hasta quedar sentado
    }

    // Escala local que hace que el bebé mida lo mismo que siempre aunque el asiento (o la carriola) esté escalado.
    Vector3 LocalScaleUnder(Transform parent)
    {
        Vector3 p = parent.lossyScale;
        return new Vector3(
            Mathf.Approximately(p.x, 0f) ? baseWorldScale.x : baseWorldScale.x / p.x,
            Mathf.Approximately(p.y, 0f) ? baseWorldScale.y : baseWorldScale.y / p.y,
            Mathf.Approximately(p.z, 0f) ? baseWorldScale.z : baseWorldScale.z / p.z);
    }

    // Activa o desactiva TODOS los colliders del bebé: los triggers por un lado y los sólidos por otro.
    void SetColliders(bool solid, bool trigger)
    {
        foreach (Collider c in colliders)
            c.enabled = c.isTrigger ? trigger : solid;
    }
}