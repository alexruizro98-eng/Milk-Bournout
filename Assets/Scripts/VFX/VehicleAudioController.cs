using UnityEngine;
using UnityEngine.InputSystem;

public class VehicleAudioController : MonoBehaviour
{
    [Header("Audio Sources del Carrito")]
    public AudioSource motorSource;    // Audio Source 1 (Loop activado)
    public AudioSource idleSource;     // Audio Source 2 (Loop activado)
    public AudioSource oneShotSource;  // Audio Source 3 (Loop desactivado)

    [Header("Clips de Audio (Arrastra desde Sounds)")]
    public AudioClip idleClip;         // Cochecito en reposo
    public AudioClip accelClip;        // Cochecito acelerando
    public AudioClip reverseClip;      // Reversa (soon)
    public AudioClip jumpClip;         // Salto
    public AudioClip turboClip;        // Boost / Turbo
    public AudioClip crashClip;        // Colision cochecito

    void Start()
    {
        // Arranca el sonido de reposo suavemente al iniciar
        if (idleSource != null && idleClip != null)
        {
            idleSource.clip = idleClip;
            idleSource.Play();
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        bool isAccelerating = kb.wKey.isPressed || kb.upArrowKey.isPressed;
        bool isReversing = kb.sKey.isPressed || kb.downArrowKey.isPressed;

        // 1. Aceleracion y Reversa
        if (isAccelerating)
        {
            PlayLoop(motorSource, accelClip);
            motorSource.pitch = Mathf.Lerp(motorSource.pitch, 1.5f, Time.deltaTime * 3f);
            if (idleSource != null) idleSource.volume = 0.2f;
        }
        else if (isReversing && reverseClip != null)
        {
            PlayLoop(motorSource, reverseClip);
            motorSource.pitch = 1.0f;
            if (idleSource != null) idleSource.volume = 0.2f;
        }
        else
        {
            if (motorSource != null && motorSource.isPlaying) motorSource.Stop();
            if (motorSource != null) motorSource.pitch = 1.0f;
            if (idleSource != null) idleSource.volume = 0.4f;
        }

        // 2. Salto
        if (kb.spaceKey.wasPressedThisFrame)
        {
            PlayOneShot(jumpClip);
        }

        // 3. Turbo
        if (kb.eKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
        {
            PlayOneShot(turboClip);
        }
    }

    // 4. Colision automatica al chocar con paredes u otros carros
    void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > 2f)
        {
            PlayOneShot(crashClip);
        }
        // 5. Recoger biberon / activar boost al tocarlo
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Biberon") || other.name.Contains("Biberon"))
        {
            PlayOneShot(turboClip);
        }
    }
    }

    private void PlayLoop(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null) return;
        if (source.clip != clip) source.clip = clip;
        if (!source.isPlaying) source.Play();
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (clip != null && oneShotSource != null)
        {
            oneShotSource.PlayOneShot(clip);
        }
    }
}