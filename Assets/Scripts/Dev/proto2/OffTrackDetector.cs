using System;
using UnityEngine;

/// <summary>
/// Detecta cuándo la carriola se sale de la pista: cuando lo que hay debajo de ella
/// no está en el Ground Mask de StrollerController (otra layer, o nada).
/// Va en la carriola. La UI (PlayerStatusHUD) usa IsOffTrack para avisar "Presiona R".
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(StrollerController))]
public class OffTrackDetector : MonoBehaviour
{
    [Tooltip("Distancia (m) bajo la carriola a la que se busca la pista. Si no hay nada más cerca, se considera fuera de la pista.")]
    [SerializeField] float checkDistance = 3f;
    [Tooltip("Segundos fuera de la pista antes de mostrar el aviso (evita parpadeos en saltos y baches).")]
    [SerializeField] float graceTime = 1f;

    readonly RaycastHit[] hits = new RaycastHit[8];
    Rigidbody rb;
    StrollerController controller;
    float offTrackTime;

    public bool IsOffTrack { get; private set; }

    /// <summary>Cambió el estado fuera/dentro de la pista (parámetro: true = fuera).</summary>
    public event Action<bool> OnOffTrackChanged;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        controller = GetComponent<StrollerController>();
    }

    void FixedUpdate()
    {
        offTrackTime = IsOverTrack() ? 0f : offTrackTime + Time.fixedDeltaTime;

        bool off = offTrackTime >= graceTime;
        if (off == IsOffTrack) return;

        IsOffTrack = off;
        OnOffTrackChanged?.Invoke(off);
    }

    // Mira qué hay justo debajo (según el "abajo" de la carriola, así también sirve en rampas y loops).
    bool IsOverTrack()
    {
        Vector3 down = rb.rotation * Vector3.down;
        int count = Physics.RaycastNonAlloc(rb.position, down, hits, checkDistance, ~0,
                                            QueryTriggerInteraction.Ignore);

        float closest = float.MaxValue;
        int layer = -1;
        for (int i = 0; i < count; i++)
        {
            Collider c = hits[i].collider;
            if (c.transform.IsChildOf(transform)) continue;       // la propia carriola
            if (c.GetComponentInParent<Baby>() != null) continue; // un bebé en el suelo no es "suelo"

            if (hits[i].distance < closest)
            {
                closest = hits[i].distance;
                layer = c.gameObject.layer;
            }
        }

        if (layer < 0) return false; // no hay nada debajo: se cayó o se salió
        return (controller.GroundMask.value & (1 << layer)) != 0;
    }
}
