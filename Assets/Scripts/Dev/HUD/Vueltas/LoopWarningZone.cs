using UnityEngine;

/// <summary>
/// Zona de aviso antes del loop. Colócala en la recta de acceso, con la flecha azul (eje Z) apuntando HACIA el loop,
/// y arrastra "Loop Entry" (un objeto vacío justo en la entrada de la rampa).
/// Mientras la carriola está dentro, la HUD muestra "¡LOOP en N m!" y la barra de velocidad con el mínimo.
/// BoxCollider: Is Trigger, largo en Z ≈ 50–60 m, ancho = ancho de la pista.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class LoopWarningZone : MonoBehaviour
{
    [Tooltip("Objeto vacío en la entrada de la rampa del loop.")]
    [SerializeField] Transform loopEntry;
    [Tooltip("Velocidad (m/s) necesaria para completar el loop sin caerte. Mídela probando.")]
    [SerializeField] float requiredSpeed = 20f;

    int inside; // colliders de la carriola dentro (tiene varios)

    /// <summary>La zona en la que está ahora la carriola (null si en ninguna).</summary>
    public static LoopWarningZone Active { get; private set; }

    public float RequiredSpeed => requiredSpeed;

    /// <summary>Metros hasta la entrada del loop, medidos a lo largo de la zona (nunca negativo).</summary>
    public float DistanceTo(Vector3 position)
    {
        if (loopEntry == null) return 0f;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        return Mathf.Max(0f, Vector3.Dot(loopEntry.position - position, forward));
    }

    void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(12f, 6f, 55f);
        box.center = new Vector3(0f, 3f, 27.5f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<StrollerController>() == null) return;
        inside++;
        Active = this;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<StrollerController>() == null) return;
        inside = Mathf.Max(0, inside - 1);
        if (inside == 0 && Active == this) Active = null;
    }

    void OnDisable()
    {
        inside = 0;
        if (Active == this) Active = null;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.08f);
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.matrix = Matrix4x4.identity;
        if (loopEntry != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, loopEntry.position);
            Gizmos.DrawWireSphere(loopEntry.position, 1f);
        }
        UnityEditor.Handles.Label(transform.position + Vector3.up * 6.5f, "Aviso loop (" + requiredSpeed + " m/s)");
    }
#endif
}
