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

    Rigidbody rb;
    Collider[] colliders; // TODOS los colliders del bebé y sus hijos: los sólidos y los triggers
    State state = State.Waiting;
    float pickupAllowedTime;
    float despawnTime;
    Vector3 baseWorldScale; // tamaño real del bebé, que debe conservar siempre

    /// <summary>Todos los bebés activos de la escena (para indicadores de UI).</summary>
    public static readonly System.Collections.Generic.List<Baby> All = new System.Collections.Generic.List<Baby>();

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public BabyDefinition Definition => definition;
    public State CurrentState => state;

    /// <summary>true si una carriola puede recogerlo ahora mismo.</summary>
    public bool CanBePickedUp =>
        state == State.Waiting || (state == State.Ejected && Time.time >= pickupAllowedTime);

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        baseWorldScale = transform.lossyScale;
        colliders = GetComponentsInChildren<Collider>(true);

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
        // Un bebé expulsado que nadie recoge desaparece.
        if (state == State.Ejected && Time.time >= despawnTime)
            Destroy(gameObject);
    }

    /// <summary>La carriola lo sube a un asiento (con un saltito).</summary>
    public void BoardSeat(Transform seat, float travelTime)
    {
        StopAllCoroutines();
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
            yield return null;
        }

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity; // sentado y derecho
        transform.localScale = LocalScaleUnder(seat);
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