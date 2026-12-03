using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// UI de estado del jugador. Muestra, según el caso:
///   - Aviso "Presiona R para regresar a la pista" cuando la carriola se sale de la pista.
///   - Cuenta atrás para recoger un bebé tras perder el último.
///   - Pantalla de derrota.
/// Solo enciende y apaga objetos de UI; el texto de cada aviso lo escribes tú en el Canvas.
/// Ponlo en el Canvas (o en cualquier objeto que siempre esté activo).
/// </summary>
public class PlayerStatusHUD : MonoBehaviour
{
    [Header("Fuentes")]
    [SerializeField] OffTrackDetector offTrack;
    [SerializeField] BabyRescueTimer rescueTimer;
    [SerializeField] GameOverManager gameOver;

    [Header("Fuera de la pista")]
    [Tooltip("Objeto con el texto 'Presiona R para regresar a la pista'.")]
    [SerializeField] GameObject offTrackPrompt;

    [Header("Rescate (recoger un bebé)")]
    [SerializeField] GameObject rescuePanel;
    [Tooltip("Texto que muestra el mensaje y los segundos restantes.")]
    [SerializeField] TMP_Text rescueText;
    [Tooltip("Cuando queden estos segundos o menos, el contador parpadea.")]
    [SerializeField] float warningSeconds = 3f;
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color warningColor = Color.red;

    [Header("Derrota")]
    [Tooltip("Panel con el texto de derrota y 'Presiona R para reintentar'.")]
    [SerializeField] GameObject gameOverPanel;

    void Start()
    {
        // Todo oculto al empezar.
        SetActive(offTrackPrompt, false);
        SetActive(rescuePanel, false);
        SetActive(gameOverPanel, false);
    }

    void Update()
    {
        bool defeated = gameOver != null && gameOver.IsDefeated;

        SetActive(gameOverPanel, defeated);
        SetActive(offTrackPrompt, !defeated && offTrack != null && offTrack.IsOffTrack);

        bool rescuing = !defeated && rescueTimer != null && rescueTimer.IsActive;
        SetActive(rescuePanel, rescuing);

        if (rescuing && rescueText != null)
        {
            float remaining = rescueTimer.Remaining;
            rescueText.text = string.Format(CultureInfo.InvariantCulture,
                "¡Recoge un bebé!\n{0:0.0} s", remaining);

            bool blink = remaining <= warningSeconds && Mathf.Repeat(Time.time, 0.6f) < 0.3f;
            rescueText.color = blink ? warningColor : normalColor;
        }
    }

    static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active) target.SetActive(active);
    }
}
