using System.Collections;
using UnityEngine;

/// <summary>
/// Congela el juego una fracción de segundo para dar peso a un golpe (hit-stop).
/// Uso desde cualquier script:  HitStop.Do(0.07f);
/// No necesitas ponerlo en la escena: crea su propio ayudante. Solo cuenta si el juego corre normal (no pausa ni derrota).
/// </summary>
public static class HitStop
{
    const float FrozenScale = 0.02f; // casi quieto (0 haría que la física y las coroutines se queden esperando)

    static Runner runner;
    static float endTimeRealtime;
    static bool active;

    public static void Do(float seconds)
    {
        if (seconds <= 0f) return;
        // Si el juego ya está pausado o congelado por otra cosa, no se mete.
        if (!active && Time.timeScale < 0.99f) return;

        if (runner == null)
        {
            GameObject go = new GameObject("HitStopRunner");
            Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<Runner>();
        }

        endTimeRealtime = Mathf.Max(endTimeRealtime, Time.unscaledTime + seconds);
        if (!active) runner.StartCoroutine(Freeze());
    }

    static IEnumerator Freeze()
    {
        active = true;
        Time.timeScale = FrozenScale;
        while (Time.unscaledTime < endTimeRealtime) yield return null;
        Time.timeScale = 1f;
        active = false;
    }

    /// <summary>Por si cambias de escena en pleno golpe.</summary>
    public static void Cancel()
    {
        if (active) { Time.timeScale = 1f; active = false; }
    }

    class Runner : MonoBehaviour
    {
        void OnDestroy() { Cancel(); }
    }
}
