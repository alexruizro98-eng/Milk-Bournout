using UnityEngine;

/// <summary>
/// Pausa breve (hit-stop) cuando la carriola pierde bebés. Si salen varios a la vez, dura un poco más.
/// Ponlo en la carriola y arrastra StrollerPassengers (si está en el mismo objeto se busca solo).
/// </summary>
public class HitStopOnBabyLost : MonoBehaviour
{
    [SerializeField] StrollerPassengers passengers;
    [Tooltip("Duración con un bebé (s, tiempo real). 0.05–0.08 es lo recomendado.")]
    [SerializeField] float baseDuration = 0.06f;
    [Tooltip("Segundos extra por cada bebé adicional en el mismo golpe.")]
    [SerializeField] float extraPerBaby = 0.01f;
    [SerializeField] float maxDuration = 0.1f;

    int lostThisFrame;

    void Awake()
    {
        if (passengers == null) passengers = GetComponent<StrollerPassengers>();
    }

    void OnEnable()  { if (passengers != null) passengers.OnBabyLost += OnLost; }
    void OnDisable() { if (passengers != null) passengers.OnBabyLost -= OnLost; }

    void OnLost(Baby baby) { lostThisFrame++; }

    // Un golpe puede soltar varios bebés en el mismo frame: se cuenta y se aplica una sola pausa.
    void LateUpdate()
    {
        if (lostThisFrame == 0) return;
        float d = Mathf.Min(maxDuration, baseDuration + extraPerBaby * (lostThisFrame - 1));
        lostThisFrame = 0;
        HitStop.Do(d);
    }
}
