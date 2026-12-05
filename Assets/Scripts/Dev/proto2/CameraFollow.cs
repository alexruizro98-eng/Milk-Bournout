using UnityEngine;

/// <summary>
/// Cámara que sigue a la carriola por detrás y se inclina con ella,
/// así en un loop la cámara también da la vuelta. Ponla en la Main Camera.
/// </summary>
public class FollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;

    [Header("Posición")]
    [Tooltip("Posición de la cámara relativa a la carriola (x derecha, y arriba, z adelante).")]
    [SerializeField] Vector3 offset = new Vector3(0f, 3.5f, -8f);
    [Tooltip("Altura sobre la carriola a la que mira la cámara.")]
    [SerializeField] float lookHeight = 1f;

    [Header("Suavizado (más alto = más pegada)")]
    [SerializeField] float positionSmoothing = 8f;
    [Tooltip("Qué tan rápido la cámara acompaña la inclinación de la carriola. Bajo = menos mareo en el loop.")]
    [SerializeField] float tiltSmoothing = 4f;
    [Tooltip("Qué tan rápido la cámara acompaña hacia dónde mira la carriola.")]
    [SerializeField] float headingSmoothing = 6f;

    [Header("Sensación de velocidad (opcional)")]
    [SerializeField] StrollerController controller;
    [Tooltip("FOV extra al ir a velocidad máxima.")]
    [SerializeField] float speedFovBoost = 8f;
    [Tooltip("FOV extra mientras el turbo está activo.")]
    [SerializeField] float turboFovBoost = 14f;
    [SerializeField] float fovSmoothing = 6f;
    [Tooltip("Velocidad a la que se alcanza el FOV de velocidad completa.")]
    [SerializeField] float fullSpeed = 18f;

    Camera cam;
    float baseFov;
    float shake;           // intensidad actual (m)
    float shakeDecay = 6f;

    /// <summary>Sacude la cámara (m). Llámalo al chocar o perder un bebé.</summary>
    public void AddShake(float amount) { shake = Mathf.Max(shake, amount); }

    Vector3 smoothedUp = Vector3.up;
    Vector3 smoothedForward = Vector3.forward;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null) baseFov = cam.fieldOfView;
    }

    void Start()
    {
        if (target == null) return;

        smoothedUp = target.up;
        smoothedForward = target.forward;
        Place(1f, 1f, 1f);
    }

    void LateUpdate()
    {
        if (target == null) return;

        float dt = Time.deltaTime;
        Place(1f - Mathf.Exp(-positionSmoothing * dt),
              1f - Mathf.Exp(-tiltSmoothing * dt),
              1f - Mathf.Exp(-headingSmoothing * dt));

        UpdateFov(dt);
        if (shake > 0.001f)
        {
            transform.position += Random.insideUnitSphere * shake;
            shake = Mathf.MoveTowards(shake, 0f, shake * shakeDecay * dt + 0.01f * dt);
        }
    }

    void UpdateFov(float dt)
    {
        if (cam == null || controller == null) return;
        float k = Mathf.Clamp01(Mathf.Abs(controller.ForwardSpeed) / fullSpeed);
        float target = baseFov + speedFovBoost * k * k + (controller.IsTurboActive ? turboFovBoost : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target, 1f - Mathf.Exp(-fovSmoothing * dt));
    }

    void Place(float positionT, float tiltT, float headingT)
    {
        smoothedUp = Vector3.Slerp(smoothedUp, target.up, tiltT).normalized;
        smoothedForward = Vector3.Slerp(smoothedForward, target.forward, headingT).normalized;

        Vector3 forward = Vector3.ProjectOnPlane(smoothedForward, smoothedUp);
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(target.forward, smoothedUp);
        if (forward.sqrMagnitude < 0.0001f) return;

        Quaternion rig = Quaternion.LookRotation(forward.normalized, smoothedUp);
        Vector3 desiredPosition = target.position + rig * offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, positionT);

        Vector3 lookPoint = target.position + smoothedUp * lookHeight;
        Vector3 toLook = lookPoint - transform.position;
        if (toLook.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toLook, smoothedUp);
    }
}