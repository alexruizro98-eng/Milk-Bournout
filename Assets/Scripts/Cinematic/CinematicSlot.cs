using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.InputSystem;

public class CinematicSlot : MonoBehaviour
{
    [Header("Contenido (déjalo vacío = no hay cinemática todavía)")]
    [Tooltip("Nombre del archivo dentro de Assets/StreamingAssets, por ejemplo intro.mp4. Funciona en WebGL.")]
    [SerializeField] string streamingAssetsFile = "";
    [Tooltip("Video como asset de Unity. NO funciona en WebGL (usa el campo de arriba).")]
    [SerializeField] VideoClip videoClip;
    [Tooltip("Cinemática hecha con Timeline.")]
    [SerializeField] PlayableDirector timeline;

    [Header("Pantalla")]
    [Tooltip("Objeto que se enciende mientras se reproduce (panel negro con la imagen del video).")]
    [SerializeField] GameObject root;
    [Tooltip("Imagen donde se muestra el video.")]
    [SerializeField] RawImage screen;
    [SerializeField] VideoPlayer videoPlayer;
    [Tooltip("Opcional: para el fundido.")]
    [SerializeField] CanvasGroup fadeGroup;
    [SerializeField] float fadeTime = 0.4f;

    [Header("Saltar")]
    [SerializeField] bool allowSkip = true;
    [Tooltip("Segundos antes de poder saltarla (evita saltarla con el mismo clic que inició el juego).")]
    [SerializeField] float skipDelay = 0.6f;
    [Tooltip("Objeto con el texto 'Presiona ESPACIO para saltar'. Se muestra solo si se puede saltar.")]
    [SerializeField] GameObject skipHint;

    [Header("Música de fondo")]
    [Tooltip("Audio que se silencia mientras suena la cinemática (por ejemplo, la música del gameplay). " +
             "Si lo dejas vacío y 'Auto Pause Scene Audio' está activo, se pausa todo lo que esté sonando en la escena.")]
    [SerializeField] AudioSource[] muteWhilePlaying;
    [Tooltip("Sin lista, pausa cualquier AudioSource que esté sonando (también el que empiece a sonar durante la cinemática).")]
    [SerializeField] bool autoPauseSceneAudio = true;
    [Tooltip("Segundos que tarda en bajar y subir el volumen.")]
    [SerializeField] float musicFade = 0.4f;
    [Tooltip("Al terminar la cinemática, el audio pausado vuelve a sonar. Desactívalo si no quieres música después (por ejemplo, en la victoria).")]
    [SerializeField] bool resumeAfter = true;

    [Header("Seguridad")]
    [Tooltip("Si el video tarda más de esto en cargar, se salta (el juego nunca se queda trabado).")]
    [SerializeField] float prepareTimeout = 8f;

    public bool IsPlaying { get; private set; }
    /// <summary>Se dispara cuando la cinemática empieza a reproducirse (no si la ranura está vacía).</summary>
    public event Action OnStarted;
    /// <summary>Se dispara al terminar o al saltarla. Con la ranura vacía se dispara enseguida.</summary>
    public event Action OnFinished;

    // Audio que la cinemática nunca debe pausar (por ejemplo, la música del juego, que ya se encarga de sí misma).
    static readonly HashSet<AudioSource> ignoredAudio = new HashSet<AudioSource>();
    public static void IgnoreAudio(AudioSource source) { if (source != null) ignoredAudio.Add(source); }
    public static void StopIgnoringAudio(AudioSource source) { ignoredAudio.Remove(source); }

    // Audio pausado durante la cinemática y el volumen original de cada uno.
    readonly List<AudioSource> pausedAudio = new List<AudioSource>();
    readonly Dictionary<AudioSource, float> originalVolume = new Dictionary<AudioSource, float>();
    float sweepTimer;

    bool WebGL => Application.platform == RuntimePlatform.WebGLPlayer;

    /// <summary>true si hay algo que reproducir en esta plataforma.</summary>
    public bool HasContent
    {
        get
        {
            if (timeline != null) return true;
            if (!string.IsNullOrWhiteSpace(streamingAssetsFile)) return videoPlayer != null;
            return videoClip != null && !WebGL && videoPlayer != null;
        }
    }

    void Awake()
    {
        if (root != null) root.SetActive(false);
    }

    void Update()
    {
        // Si la música arranca tarde (otro script la inicia con retraso), también se pausa.
        if (!IsPlaying) return;
        sweepTimer -= Time.unscaledDeltaTime;
        if (sweepTimer > 0f) return;
        sweepTimer = 0.2f;
        CollectPlayingAudio(pauseImmediately: true);
    }

    /// <summary>Reproduce la cinemática y llama a 'onDone' al terminar. Sin contenido, llama a 'onDone' enseguida.</summary>
    public void Play(Action onDone = null)
    {
        if (IsPlaying) { if (onDone != null) OnFinished += onDone; return; }
        StartCoroutine(Run(onDone));
    }

    IEnumerator Run(Action onDone)
    {
        if (!HasContent)
        {
            if (videoClip != null && WebGL)
                Debug.LogWarning($"[Cinemática] {name}: WebGL no soporta VideoClip. Pon el .mp4 en StreamingAssets y usa 'Streaming Assets File'.", this);
            onDone?.Invoke();
            OnFinished?.Invoke();
            yield break;
        }

        IsPlaying = true;
        OnStarted?.Invoke();
        bool finished = false;
        bool skipped = false;

        if (root != null) root.SetActive(true);
        if (skipHint != null) skipHint.SetActive(allowSkip);

        CollectPlayingAudio(pauseImmediately: false);
        yield return FadeAudio(down: true);
        yield return Fade(0f, 1f);

        if (timeline != null)
        {
            void Stopped(PlayableDirector d) => finished = true;
            timeline.stopped += Stopped;
            timeline.Play();

            float t0 = Time.unscaledTime;
            while (!finished)
            {
                if (WantsSkip(t0)) { skipped = true; timeline.Stop(); }
                yield return null;
            }
            timeline.stopped -= Stopped;
        }
        else
        {
            PrepareVideo();
            videoPlayer.Prepare();

            float waited = 0f;
            while (!videoPlayer.isPrepared && waited < prepareTimeout)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!videoPlayer.isPrepared)
            {
                Debug.LogWarning($"[Cinemática] {name}: el video no cargó en {prepareTimeout} s. Lo salto.", this);
            }
            else
            {
                void Ended(VideoPlayer vp) => finished = true;
                videoPlayer.loopPointReached += Ended;
                videoPlayer.Play();

                float t0 = Time.unscaledTime;
                while (!finished)
                {
                    if (screen != null && videoPlayer.texture != null) screen.texture = videoPlayer.texture;
                    if (WantsSkip(t0)) { skipped = true; break; }
                    yield return null;
                }
                videoPlayer.loopPointReached -= Ended;
                videoPlayer.Stop();
            }
        }

        yield return Fade(1f, 0f);
        if (root != null) root.SetActive(false);
        IsPlaying = false;
        yield return ResumeAudio();

        if (skipped) Debug.Log($"[Cinemática] {name}: saltada.", this);
        onDone?.Invoke();
        OnFinished?.Invoke();
    }

    void PrepareVideo()
    {
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.renderMode = VideoRenderMode.APIOnly;
        videoPlayer.waitForFirstFrame = true;
#if !UNITY_WEBGL
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
#endif

        if (!string.IsNullOrWhiteSpace(streamingAssetsFile))
        {
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = System.IO.Path.Combine(Application.streamingAssetsPath, streamingAssetsFile);
        }
        else
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = videoClip;
        }
    }

    bool WantsSkip(float startedAt)
    {
        if (!allowSkip || Time.unscaledTime - startedAt < skipDelay) return false;
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
            || (m != null && m.leftButton.wasPressedThisFrame);
    }

    // ---- Música de fondo ----

    bool IsOwnAudio(AudioSource a) => a.transform == transform || a.transform.IsChildOf(transform);

    // Busca audio que esté sonando y lo apunta para pausarlo.
    void CollectPlayingAudio(bool pauseImmediately)
    {
        IEnumerable<AudioSource> candidates = null;
        if (muteWhilePlaying != null && muteWhilePlaying.Length > 0) candidates = muteWhilePlaying;
        else if (autoPauseSceneAudio) candidates = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        if (candidates == null) return;

        foreach (AudioSource a in candidates)
        {
            if (a == null || !a.isPlaying || IsOwnAudio(a) || ignoredAudio.Contains(a) || pausedAudio.Contains(a)) continue;
            pausedAudio.Add(a);
            originalVolume[a] = a.volume;
            if (pauseImmediately) { a.Pause(); a.volume = originalVolume[a]; }
        }
    }

    // Baja el volumen de lo que suena y lo pausa.
    IEnumerator FadeAudio(bool down)
    {
        if (pausedAudio.Count == 0) yield break;

        for (float t = 0f; t < musicFade; t += Time.unscaledDeltaTime)
        {
            float k = t / musicFade;
            foreach (AudioSource a in pausedAudio)
                if (a != null) a.volume = Mathf.Lerp(originalVolume[a], 0f, k);
            yield return null;
        }

        foreach (AudioSource a in pausedAudio)
        {
            if (a == null) continue;
            a.Pause();
            a.volume = originalVolume[a]; // pausado no suena; el volumen queda listo para volver
        }
    }

    // Devuelve el audio pausado, subiendo el volumen poco a poco.
    IEnumerator ResumeAudio()
    {
        if (resumeAfter)
        {
            foreach (AudioSource a in pausedAudio)
                if (a != null) { a.volume = 0f; a.UnPause(); }

            for (float t = 0f; t < musicFade; t += Time.unscaledDeltaTime)
            {
                float k = t / musicFade;
                foreach (AudioSource a in pausedAudio)
                    if (a != null) a.volume = Mathf.Lerp(0f, originalVolume[a], k);
                yield return null;
            }

            foreach (AudioSource a in pausedAudio)
                if (a != null) a.volume = originalVolume[a];
        }

        pausedAudio.Clear();
        originalVolume.Clear();
    }

    IEnumerator Fade(float from, float to)
    {
        if (fadeGroup == null || fadeTime <= 0f) yield break;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            fadeGroup.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        fadeGroup.alpha = to;
    }
}