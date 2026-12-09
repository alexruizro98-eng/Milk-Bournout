using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Música de fondo de la partida.
///   - Empieza justo cuando termina la cinemática de inicio (si no hay cinemática, al cargar la escena).
///   - Se corta (con fundido) cuando empieza la cinemática de victoria, o al ganar o perder si no hay cinemática.
/// Ponlo en un objeto de la escena de la carrera. Crea su propio AudioSource.
/// </summary>
[DisallowMultipleComponent]
public class GameMusic : MonoBehaviour
{
    [Header("Música")]
    [SerializeField] AudioClip clip;
    [SerializeField, Range(0f, 1f)] float volume = 0.6f;
    [SerializeField] bool loop = true;
    [Tooltip("Opcional: grupo del AudioMixer, para que el control de volumen de Música del menú también la afecte.")]
    [SerializeField] AudioMixerGroup mixerGroup;
    [SerializeField] float fadeIn = 0.8f;
    [SerializeField] float fadeOut = 0.6f;

    [Header("Cuándo suena")]
    [Tooltip("Cinemática de inicio: la música empieza cuando termina. Debe ser la MISMA que usa el CountdownManager. " +
             "Si está vacía o sin video, empieza al cargar la escena.")]
    [SerializeField] CinematicSlot introCinematic;
    [Tooltip("Cinemática de victoria: la música se corta cuando EMPIEZA, para que no se encime con su audio.")]
    [SerializeField] CinematicSlot victoryCinematic;
    [SerializeField] GameOverManager gameOver;
    [Tooltip("Corta la música al ganar (si no hay cinemática de victoria con contenido).")]
    [SerializeField] bool stopOnFinish = true;
    [Tooltip("Corta la música al perder.")]
    [SerializeField] bool stopOnDefeat = true;

    AudioSource source;
    Coroutine fadeRoutine;
    bool started;
    bool stopped;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.volume = 0f;
        if (mixerGroup != null) source.outputAudioMixerGroup = mixerGroup;

        // La cinemática pausa el audio de la escena; la música se maneja sola y no debe volver a sonar por culpa de ella.
        CinematicSlot.IgnoreAudio(source);

        if (gameOver == null) gameOver = FindFirstObjectByType<GameOverManager>();
    }

    void OnEnable()
    {
        if (introCinematic != null) introCinematic.OnFinished += StartMusic;
        if (victoryCinematic != null) victoryCinematic.OnStarted += StopMusic;
        if (gameOver != null)
        {
            gameOver.OnFinish += HandleFinish;
            gameOver.OnDefeat += HandleDefeat;
        }
    }

    void OnDisable()
    {
        if (introCinematic != null) introCinematic.OnFinished -= StartMusic;
        if (victoryCinematic != null) victoryCinematic.OnStarted -= StopMusic;
        if (gameOver != null)
        {
            gameOver.OnFinish -= HandleFinish;
            gameOver.OnDefeat -= HandleDefeat;
        }
    }

    void OnDestroy()
    {
        CinematicSlot.StopIgnoringAudio(source);
    }

    void Start()
    {
        if (clip == null)
        {
            Debug.LogWarning("[Música] Falta el clip de música en GameMusic.", this);
            return;
        }

        // Sin cinemática de inicio (o sin video todavía), la música arranca sola.
        if (introCinematic == null || !introCinematic.HasContent)
        {
            StartMusic();
            return;
        }

        CountdownManager countdown = FindFirstObjectByType<CountdownManager>();
        if (countdown != null && countdown.intro != introCinematic)
            Debug.LogWarning("[Música] La cinemática de inicio de GameMusic no es la que usa el CountdownManager: la música no empezará.", this);
    }

    void StartMusic()
    {
        if (started || stopped || clip == null) return;
        started = true;

        source.volume = 0f;
        source.Play();
        Fade(volume, fadeIn, stopAtEnd: false);
    }

    void StopMusic()
    {
        if (stopped) return;
        stopped = true;
        if (!started) return;

        Fade(0f, fadeOut, stopAtEnd: true);
    }

    void HandleFinish()
    {
        if (stopOnFinish) StopMusic();
    }

    void HandleDefeat()
    {
        if (stopOnDefeat) StopMusic();
    }

    void Fade(float target, float seconds, bool stopAtEnd)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(target, seconds, stopAtEnd));
    }

    // Tiempo sin escala: el fundido funciona aunque la partida esté en pausa o en hit-stop.
    IEnumerator FadeTo(float target, float seconds, bool stopAtEnd)
    {
        float from = source.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(from, target, t / seconds);
            yield return null;
        }

        source.volume = target;
        if (stopAtEnd) source.Stop();
        fadeRoutine = null;
    }
}
