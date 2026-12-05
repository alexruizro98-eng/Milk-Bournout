using UnityEngine;

/// <summary>
/// Sonido y sacudida por eventos. Todo es opcional: los clips vacíos simplemente no suenan.
/// Ponlo en la carriola. Necesita 2 AudioSource (se crean solos si faltan).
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

    [Header("Sacudida de cámara")]
    [SerializeField] float lostShake = 0.25f;

    AudioSource engine, sfx;
    bool prevTurbo;
    float nextTick;

    void Awake()
    {
        engine = gameObject.AddComponent<AudioSource>();
        engine.loop = true; engine.playOnAwake = false; engine.clip = engineLoop; engine.volume = 0f;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        if (engineLoop != null) engine.Play();
    }

    void OnEnable()
    {
        if (passengers != null) { passengers.OnBabyAdded += OnAdded; passengers.OnBabyLost += OnLost; }
    }

    void OnDisable()
    {
        if (passengers != null) { passengers.OnBabyAdded -= OnAdded; passengers.OnBabyLost -= OnLost; }
    }

    void OnAdded(Baby b) { Play(babyPickup); }

    void OnLost(Baby b)
    {
        Play(babyLost);
        if (followCamera != null) followCamera.AddShake(lostShake);
    }

    void Update()
    {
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

    void Play(AudioClip clip) { if (clip != null) sfx.PlayOneShot(clip); }
}