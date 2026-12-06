using UnityEngine;

/// <summary>
/// Un punto de control (o la línea de meta/salida, que es el índice 0 en LapTracker).
/// Colócalo SOBRE la pista, con la flecha azul (eje Z) apuntando en el sentido de la carrera.
/// Necesita un BoxCollider con "Is Trigger" que ocupe todo el ancho de la pista:
///   Size ≈ (ancho de pista, 6, 1)   Center Y ≈ 3   (para que el objeto quede a nivel del suelo).
/// No decide nada: avisa al LapTracker cuando la carriola lo cruza.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Dónde reaparece la carriola si se atora o se cae después de pasar por aquí. Vacío = este mismo objeto.")]
    [SerializeField] Transform respawnPoint;
    [Tooltip("Metros sobre el punto de reaparición (para no nacer incrustada en el suelo).")]
    [SerializeField] float respawnHeight = 0.6f;

    LapTracker tracker;
    int index;

    public int Index => index;
    public bool IsInitialized => tracker != null;

    public Vector3 RespawnPosition => (respawnPoint != null ? respawnPoint : transform).position + Vector3.up * respawnHeight;

    public Quaternion RespawnRotation
    {
        get
        {
            Vector3 f = Vector3.ProjectOnPlane((respawnPoint != null ? respawnPoint : transform).forward, Vector3.up);
            return f.sqrMagnitude > 0.001f ? Quaternion.LookRotation(f.normalized, Vector3.up) : Quaternion.identity;
        }
    }

    public void Init(LapTracker owner, int i)
    {
        tracker = owner;
        index = i;
    }

    void Awake()
    {
        // Si el collider no era trigger, la carriola chocaría con la línea en lugar de cruzarla y nunca se avisaría.
        BoxCollider box = GetComponent<BoxCollider>();
        if (!box.isTrigger)
        {
            Debug.LogWarning($"{name}: su BoxCollider no era 'Is Trigger'. Lo activé automáticamente.", this);
            box.isTrigger = true;
        }
    }

    void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(12f, 6f, 1f);
        box.center = new Vector3(0f, 3f, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        StrollerController stroller = other.GetComponentInParent<StrollerController>();
        if (stroller == null) return;
        if (tracker == null)
        {
            Debug.LogWarning($"{name}: la carriola lo cruzó pero no está en la lista 'Checkpoints' de ningún LapTracker (o el LapTracker está desactivado).", this);
            return;
        }
        tracker.Reach(this, stroller);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;

        Color c = index == 0 && tracker != null ? Color.green : new Color(1f, 0.85f, 0.1f);
        Gizmos.color = new Color(c.r, c.g, c.b, 0.9f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
        Gizmos.color = new Color(c.r, c.g, c.b, 0.15f);
        Gizmos.DrawCube(box.center, box.size);

        // Flecha del sentido de la carrera.
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(Vector3.up * 0.2f, Vector3.up * 0.2f + Vector3.forward * 3f);
        Gizmos.DrawLine(Vector3.up * 0.2f + Vector3.forward * 3f, Vector3.up * 0.2f + Vector3.forward * 2.4f + Vector3.right * 0.5f);
        Gizmos.DrawLine(Vector3.up * 0.2f + Vector3.forward * 3f, Vector3.up * 0.2f + Vector3.forward * 2.4f - Vector3.right * 0.5f);
        Gizmos.matrix = Matrix4x4.identity;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 6.5f, name);
    }
#endif
}