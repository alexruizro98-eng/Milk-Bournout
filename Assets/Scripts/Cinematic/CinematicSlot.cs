using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.InputSystem;

/// <summary>
/// Una "ranura" de cinemática. Mientras no le pongas contenido NO HACE NADA: Play() termina al instante
/// y el juego sigue como si no existiera. Cuando tengas la cinemática, solo asígnala aquí.
///
/// Contenido (usa UNO):
///   - Video por URL / StreamingAssets: pon el .mp4 en Assets/StreamingAssets y escribe su nombre en 'streamingAssetsFile'.
///     Es la opción que funciona en el build WEB (WebGL no soporta VideoClip).
///   - Video Clip: solo para builds de escritorio.
///   - Timeline (PlayableDirector): cinemática hecha dentro de Unity.
/// </summary>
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

    [Header("Seguridad")]
    [Tooltip("Si el video tarda más de esto en cargar, se salta (el juego nunca se queda trabado).")]
    [SerializeField] float prepareTimeout = 8f;

    //para conectar lo de la cinematica y detener el sonido del motor
    [Header("Audio")]
    [SerializeField] StrollerAudio strollerAudio;

    public bool IsPlaying { get; private set; }
    /// <summary>Se dispara al terminar o al saltarla.</summary>
    public event Action OnFinished;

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
        bool finished = false;
        bool skipped = false;

        // Detener el motor al comenzar la cinemática
        if (strollerAudio != null)
        {
             strollerAudio.DetenerMotor();
        }

        if (root != null) root.SetActive(true);
        if (skipHint != null) skipHint.SetActive(allowSkip);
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
