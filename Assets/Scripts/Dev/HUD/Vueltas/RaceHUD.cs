using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// UI de la carrera: reloj, vuelta actual, avisos ("+10 s", "te saltaste un punto") y pantalla de victoria.
/// </summary>
public class RaceHUD : MonoBehaviour
{
    [SerializeField] RaceManager race;
    [SerializeField] LapTracker laps;

    [Header("Textos")]
    [SerializeField] TMP_Text timerText;
    [SerializeField] TMP_Text lapText;
    [Tooltip("Aviso temporal en pantalla: '+10 s', '¡Vuelta 2!', 'Te saltaste un punto'.")]
    [SerializeField] TMP_Text messageText;

    [Header("Reloj")]
    [SerializeField] float warningSeconds = 30f;
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color warningColor = new Color(1f, 0.3f, 0.25f);
    [SerializeField] Color bonusColor = new Color(0.4f, 1f, 0.5f);

    [Header("Victoria")]
    [SerializeField] GameObject finishPanel;
    [Tooltip("OPCIONAL. Cinemática de victoria: se reproduce al cruzar la meta y después aparece el panel. Sin contenido, el panel sale directo.")]
    [SerializeField] CinematicSlot victoryCinematic;
    [Tooltip("Muestra tiempo total y mejor vuelta.")]
    [SerializeField] TMP_Text finishText;

    Coroutine messageRoutine;

    void OnEnable()
    {
        if (race != null) { race.OnTimeBonus += ShowBonus; race.OnFinished += ShowFinish; race.OnNeedBabies += ShowNeedBabies; }
        if (laps != null) { laps.OnLapCompleted += ShowLap; laps.OnMissedCheckpoint += ShowMissed; }
    }

    void OnDisable()
    {
        if (race != null) { race.OnTimeBonus -= ShowBonus; race.OnFinished -= ShowFinish; race.OnNeedBabies -= ShowNeedBabies; }
        if (laps != null) { laps.OnLapCompleted -= ShowLap; laps.OnMissedCheckpoint -= ShowMissed; }
    }

    void Start()
    {
       // if (race == null) Debug.LogWarning($"{name}: falta 'Race' (el RaceManager): el reloj no se actualizará.", this);
       // if (timerText == null) Debug.LogWarning($"{name}: falta 'Timer Text': arrastra aquí el texto del reloj.", this);
       // if (laps == null) Debug.LogWarning($"{name}: falta 'Laps' (el LapTracker): las vueltas no se actualizarán.", this);
       // if (lapText == null) Debug.LogWarning($"{name}: falta 'Lap Text': arrastra aquí el texto de vueltas.", this);
        if (finishPanel != null) finishPanel.SetActive(false);
        if (messageText != null) messageText.text = "";
    }

    void Update()
    {
        if (race != null && timerText != null)
        {
            timerText.text = Clock(race.Remaining);
            bool warn = race.Current == RaceManager.State.Racing && race.Remaining <= warningSeconds;
            bool blink = warn && Mathf.Repeat(Time.time, 0.6f) < 0.3f;
            timerText.color = blink ? warningColor : normalColor;
        }

        if (laps != null && lapText != null)
            lapText.text = string.Format(CultureInfo.InvariantCulture, "Vuelta {0}/{1}", Mathf.Min(laps.CurrentLap, laps.TotalLaps), laps.TotalLaps);
    }

    void ShowBonus(float seconds)
    {
        if (seconds >= 0f) Message("+" + Mathf.RoundToInt(seconds) + " s", bonusColor);
        else Message("-" + Mathf.RoundToInt(-seconds) + " s", warningColor); // penalización
    }

    void ShowLap(int lap, float time)
    {
        if (lap < laps.TotalLaps) Message("¡Vuelta " + lap + "!  " + Precise(time), Color.white);
    }

    void ShowNeedBabies(int missing)
    {
        Message("¡Faltan " + missing + (missing == 1 ? " bebé" : " bebés") + "! Da otra vuelta", warningColor);
    }

    void ShowMissed(Checkpoint expected) { Message("¡Te saltaste un punto de control!", warningColor); }

    void ShowFinish()
    {
        if (victoryCinematic != null && victoryCinematic.HasContent)
            victoryCinematic.Play(ShowFinishPanel);
        else
            ShowFinishPanel();
    }

    void ShowFinishPanel()
    {
        if (finishPanel != null) finishPanel.SetActive(true);
        if (finishText != null)
            finishText.text = "¡Llegaste con todos los bebés!\nTiempo: " + Precise(race.Elapsed) + "\nMejor vuelta: " + Precise(laps.BestLapTime) + "\n\nPresiona R para jugar de nuevo";
    }

    void Message(string text, Color color)
    {
        if (messageText == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(Flash(text, color));
    }

    IEnumerator Flash(string text, Color color)
    {
        messageText.text = text;
        for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
        {
            float a = t < 1.2f ? 1f : 1f - (t - 1.2f) / 0.6f;
            messageText.color = new Color(color.r, color.g, color.b, a);
            messageText.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Max(0f, 1f - t * 4f)); // pequeño "pop"
            yield return null;
        }
        messageText.text = "";
    }

    static string Clock(float seconds)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", s / 60, s % 60);
    }

    static string Precise(float seconds)
    {
        if (seconds < 0f) return "--:--.--";
        int m = (int)(seconds / 60f);
        return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00.00}", m, seconds - m * 60f);
    }
}