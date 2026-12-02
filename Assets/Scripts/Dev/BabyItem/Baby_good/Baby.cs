using System.Collections;
using UnityEngine;


// Un bebé. Tiene tres estados:
// Waiting = esperando en la pista (solo se ve su zona de recogida).
// Riding  = a bordo de una carriola, sentado en un asiento y sin física.
// Ejected = expulsado: objeto con física que rueda y puede recogerse de nuevo.
// No decide cuándo se sube o se cae: eso lo hace StrollerPassengers.

[RequireComponent(typeof(Rigidbody))]
public class Baby : MonoBehaviour
{
    public enum State { Waiting, Riding, Ejected }

    [SerializeField] BabyDefinition definition;

    [Header("Colliders")]
    [Tooltip("Collider sólido (NO trigger). Hace que ruede por el suelo cuando sale expulsado.")]
    [SerializeField] Collider solidCollider;
    [Tooltip("Collider trigger, más grande. Es la zona donde la carriola lo recoge.")]
    [SerializeField] Collider pickupTrigger;

    [Header("Animación")]
    [Tooltip("Altura del saltito al subirse al asiento (m).")]
    [SerializeField] float boardHopHeight = 1f;
    [Tooltip("Cuánto gira (rad/s) al salir volando.")]
    [SerializeField] float ejectedSpin = 3f;

    Rigidbody rb;
    State state = State.Waiting;
    float pickupAllowedTime;
    float despawnTime;
    Vector3 baseWorldScale; // tamaño real del bebé, que debe conservar siempre

    public BabyDefinition Definition => definition;
    public State CurrentState => state;

    //true si una carriola puede recogerlo ahora mismo.
    public bool CanBePickedUp =>
        state == State.Waiting || (state == State.Ejected && Time.time >= pickupAllowedTime);

    // Al agregar el script en el editor, busca los colliders solo.
    void Reset()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger && pickupTrigger == null) pickupTrigger = c;
            else if (!c.isTrigger && solidCollider == null) solidCollider = c;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        baseWorldScale = transform.lossyScale;

        if (solidCollider == null || pickupTrigger == null)
            Debug.LogWarning($"{name}: asigna 'Solid Collider' y 'Pickup Trigger' en el componente Baby.", this);

        // Estado inicial: esperando en la pista.
        state = State.Waiting;
        rb.isKinematic = true;
        SetColliders(solid: false, trigger: true);
    }

    void Update()
    {
        // Un bebé expulsado que nadie recoge desaparece.
        if (state == State.Ejected && Time.time >= despawnTime)
            Destroy(gameObject);
    }

    //La carriola lo sube a un asiento (con un saltito).
    public void BoardSeat(Transform seat, float travelTime)
    {
        StopAllCoroutines();
        state = State.Riding;

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero; 
            rb.angularVelocity = Vector3.zero;
        }
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.None;
        SetColliders(solid: false, trigger: false);

        transform.SetParent(seat, true);
        transform.localScale = LocalScaleUnder(seat); // no confiar en el escalado automático de SetParent
        StartCoroutine(MoveToSeat(seat, travelTime));
    }

    //Sale expulsado con la velocidad dada. No colisiona con la carriola de la que salió.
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

        SetColliders(solid: true, trigger: true);
        if (solidCollider != null)
            foreach (Collider c in strollerColliders)
                Physics.IgnoreCollision(solidCollider, c, true);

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

    void SetColliders(bool solid, bool trigger)
    {
        if (solidCollider != null) solidCollider.enabled = solid;
        if (pickupTrigger != null) pickupTrigger.enabled = trigger;
    }
}