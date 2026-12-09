using UnityEngine;

/// <summary>
/// Sonido y sacudida por eventos. Todo es opcional: los clips vacíos simplemente no suenan.
/// </summary>
public class StrollerAudio : MonoBehaviour
{
    [SerializeField] StrollerController controller;
    [SerializeField] StrollerPassengers passengers;
    [SerializeField] BabyRescueTimer rescueTimer;
    [SerializeField] FollowCamera followCamera;

    [Header("Motor / ruedas (loop)")]
    [SerializeField] AudioClip engineLoop;
    [SerializeField] float minPitch = 0.8f;
    [SerializeField] float maxPitch = 1.8f;
    [SerializeField] float fullSpeed = 18f;
    [SerializeField, Range(0f, 1f)] float engineVolume = 0.4f;

    [Header("Efectos")]
    [SerializeField] AudioClip babyPickup;
    [SerializeField] AudioClip babyLost;
    [SerializeField] AudioClip turbo;
    [SerializeField] AudioClip rescueTick;
    [Tooltip("Segundos entre tics cuando el rescate pasa de los 3 s; baja al acercarse el final.")]
    [SerializeField] float tickInterval = 1f;

    [Header("Silencio durante cinemáticas")]
    [Tooltip("Cinemáticas (inicio y victoria) durante las cuales la carriola no suena: motor, efectos y tics. " +
             "Se silencia al empezar cada una; al terminar vuelve a sonar, salvo que la partida ya haya acabado.")]
    [SerializeField] CinematicSlot[] muteDuring;
    [SerializeField] GameOverManager gameOver;

    [Header("Sacudida de cámara")]
    [SerializeField] float lostShake = 0.25f;

    AudioSource engine, sfx;
    bool prevTurbo;
    float nextTick;
    int activeCinematics;
    bool introPending;   // hay cinemática de inicio con video que aún no empezó: nada debe sonar todavía

   
    public bool Muted => activeCinematics > 0 || introPending;

    void Awake()
    {
        engine = gameObject.AddComponent<AudioSource>();
        engine.loop = true; engine.playOnAwake = false; engine.clip = engineLoop; engine.volume = 0f;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        if (engineLoop != null) engine.Play();

        // Este script controla estos audios; la cinemática no debe pausarlos ni reanudarlos por su cuenta.
        CinematicSlot.IgnoreAudio(engine);
        CinematicSlot.IgnoreAudio(sfx);

        if (gameOver == null) gameOver = FindFirstObjectByType<GameOverManager>();

        // Si hay cinemática de inicio con video, el motor no debe sonar ni un instante antes de ella.
        if (muteDuring != null)
            foreach (CinematicSlot slot in muteDuring)
                if (slot != null && slot.HasContent && IsIntro(slot)) { introPending = true; engine.volume = 0f; }
    }

    void OnDestroy()
    {
        CinematicSlot.StopIgnoringAudio(engine);
        CinematicSlot.StopIgnoringAudio(sfx);
    }

    // La cinemática de inicio es la que usa el CountdownManager.
    static bool IsIntro(CinematicSlot slot)
    {
        CountdownManager countdown = FindFirstObjectByType<CountdownManager>();
        return countdown != null && countdown.intro == slot;
    }

    void CinematicStarted()
    {
        introPending = false;
        activeCinematics++;
        engine.volume = 0f;
        sfx.Stop();
    }

    void CinematicFinished()
    {
        activeCinematics = Mathf.Max(0, activeCinematics - 1);
    }

    void OnEnable()
    {
        if (passengers != null) { passengers.OnBabyAdded += OnAdded; passengers.OnBabyLost += OnLost; }
        if (muteDuring != null)
            foreach (CinematicSlot slot in muteDuring)
                if (slot != null) { slot.OnStarted += CinematicStarted; slot.OnFinished += CinematicFinished; }
    }

    void OnDisable()
    {
        if (passengers != null) { passengers.OnBabyAdded -= OnAdded; passengers.OnBabyLost -= OnLost; }
        if (muteDuring != null)
            foreach (CinematicSlot slot in muteDuring)
                if (slot != null) { slot.OnStarted -= CinematicStarted; slot.OnFinished -= CinematicFinished; }
    }

    void OnAdded(Baby b) { Play(babyPickup); }

    void OnLost(Baby b)
    {
        Play(babyLost);
        if (followCamera != null) followCamera.AddShake(lostShake);
    }

    void Update()
    {
        // Silencio total durante la cinemática. Tras ganar el motor no vuelve a sonar (la carrera ya acabó).
        if (Muted || (gameOver != null && gameOver.IsFinished))
        {
            engine.volume = 0f;
            return;
        }

        if (engineLoop != null && controller != null)
        {
            float k = Mathf.Clamp01(Mathf.Abs(controller.ForwardSpeed) / fullSpeed);
            engine.pitch = Mathf.Lerp(minPitch, maxPitch, k);
            engine.volume = Mathf.Lerp(engine.volume, controller.IsGrounded ? engineVolume * (0.3f + 0.7f * k) : 0.1f, 8f * Time.deltaTime);
        }

        bool t = controller != null && controller.IsTurboActive;
        if (t && !prevTurbo) Play(turbo);
        prevTurbo = t;

        if (rescueTimer != null && rescueTimer.IsActive && Time.time >= nextTick)
        {
            Play(rescueTick);
            nextTick = Time.time + (rescueTimer.Remaining <= 3f ? tickInterval * 0.5f : tickInterval);
        }
    }

    void Play(AudioClip clip) { if (clip != null && !Muted) sfx.PlayOneShot(clip); }
}