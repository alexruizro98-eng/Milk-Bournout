using UnityEngine;

/// <summary>
/// Efectos visuales de la carriola, creados por código (no necesitas partículas hechas a mano):
///   - Polvo en las ruedas traseras: más cuanto más rápido, solo en el suelo.
///   - Chispas al derrapar.
///   - Estela en las ruedas traseras al derrapar y con turbo.
/// Ponlo en la carriola. Arrastra el controller y, si quieres, los puntos de las ruedas traseras
/// (si los dejas vacíos usa dos puntos detrás de la carriola).
/// </summary>
public class StrollerEffects : MonoBehaviour
{
    [SerializeField] StrollerController controller;

    [Header("Puntos de emisión (opcional)")]
    [Tooltip("Ruedas traseras. Si faltan, se crean puntos a los lados y detrás de la carriola.")]
    [SerializeField] Transform[] emitPoints;
    [SerializeField] Vector3 fallbackOffset = new Vector3(0.4f, 0.1f, -0.6f); // x se refleja a ambos lados

    [Header("Material (opcional)")]
    [Tooltip("Material para las partículas. Si lo dejas vacío usa Sprites/Default. En URP puedes poner uno 'Particles/Unlit'.")]
    [SerializeField] Material particleMaterial;

    [Header("Polvo")]
    [SerializeField] Color dustColor = new Color(0.85f, 0.8f, 0.7f, 0.6f);
    [Tooltip("Por debajo de esta velocidad no sale polvo.")]
    [SerializeField] float dustMinSpeed = 3f;
    [Tooltip("Partículas por segundo a velocidad máxima (por rueda).")]
    [SerializeField] float dustMaxRate = 28f;
    [SerializeField] float fullSpeed = 18f;
    [Tooltip("Multiplicador de polvo mientras se derrapa.")]
    [SerializeField] float dustDriftBoost = 2f;

    [Header("Chispas de derrape")]
    [SerializeField] Color sparkColorA = new Color(1f, 0.95f, 0.5f, 1f);
    [SerializeField] Color sparkColorB = new Color(1f, 0.45f, 0.1f, 1f);
    [SerializeField] float sparkRate = 70f;

    [Header("Estela")]
    [SerializeField] bool useTrails = true;
    [SerializeField] Color trailColor = new Color(1f, 1f, 1f, 0.5f);
    [SerializeField] Color turboTrailColor = new Color(1f, 0.6f, 0.15f, 0.8f);
    [SerializeField] float trailTime = 0.35f;
    [SerializeField] float trailWidth = 0.18f;

    ParticleSystem[] dust, sparks;
    TrailRenderer[] trails;
    Material runtimeMaterial;

    void Awake()
    {
        if (controller == null) controller = GetComponent<StrollerController>();
        if (controller == null) { Debug.LogWarning("StrollerEffects necesita el StrollerController.", this); enabled = false; return; }

        Transform[] points = emitPoints;
        if (points == null || points.Length == 0)
        {
            points = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                Transform t = new GameObject(i == 0 ? "EmitLeft" : "EmitRight").transform;
                t.SetParent(transform, false);
                t.localPosition = new Vector3(i == 0 ? -fallbackOffset.x : fallbackOffset.x, fallbackOffset.y, fallbackOffset.z);
                points[i] = t;
            }
        }

        Material mat = particleMaterial;
        if (mat == null)
        {
            runtimeMaterial = new Material(Shader.Find("Sprites/Default"));
            mat = runtimeMaterial;
        }

        dust = new ParticleSystem[points.Length];
        sparks = new ParticleSystem[points.Length];
        trails = new TrailRenderer[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            dust[i] = MakeDust(points[i], mat);
            sparks[i] = MakeSparks(points[i], mat);
            if (useTrails) trails[i] = MakeTrail(points[i], mat);
        }
    }

    void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
    }

    void Update()
    {
        float speed = Mathf.Abs(controller.ForwardSpeed);
        bool grounded = controller.IsGrounded;
        bool drifting = controller.IsDrifting;
        bool turbo = controller.IsTurboActive;

        float k = Mathf.Clamp01(speed / fullSpeed);
        float dustRate = (grounded && speed > dustMinSpeed) ? dustMaxRate * k * (drifting ? dustDriftBoost : 1f) : 0f;

        for (int i = 0; i < dust.Length; i++)
        {
            var d = dust[i].emission; d.rateOverTime = dustRate;
            var s = sparks[i].emission; s.rateOverTime = (drifting && grounded) ? sparkRate : 0f;

            if (trails[i] != null)
            {
                bool on = grounded && (drifting || turbo);
                trails[i].emitting = on;
                Color c = turbo ? turboTrailColor : trailColor;
                trails[i].startColor = c;
                trails[i].endColor = new Color(c.r, c.g, c.b, 0f);
            }
        }
    }

    // ---------- creación ----------

    ParticleSystem MakeDust(Transform parent, Material mat)
    {
        ParticleSystem ps = NewSystem("Dust", parent, mat, Quaternion.identity);

        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = dustColor;
        main.gravityModifier = -0.05f; // flota un poco hacia arriba
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;

        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.1f;

        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));

        var col = ps.colorOverLifetime; col.enabled = true;
        col.color = FadeOut();

        ps.Play();
        return ps;
    }

    ParticleSystem MakeSparks(Transform parent, Material mat)
    {
        // Salen hacia atrás y arriba.
        ParticleSystem ps = NewSystem("Sparks", parent, mat, Quaternion.LookRotation(new Vector3(0f, 1f, -1f)));

        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(sparkColorA, sparkColorB);
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 25f; shape.radius = 0.03f;

        var col = ps.colorOverLifetime; col.enabled = true;
        col.color = FadeOut();

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch; // chispas alargadas por la velocidad
        r.lengthScale = 2f;

        ps.Play();
        return ps;
    }

    TrailRenderer MakeTrail(Transform parent, Material mat)
    {
        GameObject go = new GameObject("Trail");
        go.transform.SetParent(parent, false);
        TrailRenderer tr = go.AddComponent<TrailRenderer>();
        tr.material = mat;
        tr.time = trailTime;
        tr.minVertexDistance = 0.1f;
        tr.widthCurve = AnimationCurve.Linear(0f, trailWidth, 1f, 0f);
        tr.alignment = LineAlignment.View;
        tr.emitting = false;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return tr;
    }

    ParticleSystem NewSystem(string name, Transform parent, Material mat, Quaternion localRotation)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = localRotation;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // se configura detenido

        var emission = ps.emission; emission.rateOverTime = 0f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.material = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    static ParticleSystem.MinMaxGradient FadeOut()
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        return new ParticleSystem.MinMaxGradient(g);
    }
}
