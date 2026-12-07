using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Biberón de turbo: la leche es el tiempo que te queda para usar Q tras recoger el item.
///   - Sin item: biberón vacío y tecla apagada.
///   - Con item: biberón con leche, Q brillando (pulsa) y segundos restantes.
///   - Últimos segundos: la leche y el número parpadean en rojo.
/// Ponlo en el objeto raíz del biberón (con CanvasGroup).
/// </summary>
public class TurboHUD : MonoBehaviour
{
    [SerializeField] StrollerController controller;

    [Header("Biberón")]
    [Tooltip("Imagen de la leche: Image Type = Filled, Fill Method = Vertical, Origin = Bottom.")]
    [SerializeField] Image milkFill;
    [SerializeField] Color milkColor = new Color(1f, 0.98f, 0.9f);
    [SerializeField] Color warningColor = new Color(1f, 0.35f, 0.3f);
    [Tooltip("Cuando queden estos segundos o menos, parpadea.")]
    [SerializeField] float warningSeconds = 3f;
    [SerializeField] float fillSmoothing = 12f;

    [Header("Tecla")]
    [SerializeField] RectTransform keyBadge;
    [SerializeField] Image keyBackground;
    [SerializeField] Color keyReadyColor = new Color(1f, 0.8f, 0.16f);
    [SerializeField] Color keyBusyColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] Color keyOffColor = new Color(0.25f, 0.25f, 0.3f);
    [SerializeField] TMP_Text secondsText;

    [Header("Sin turbo")]
    [Range(0f, 1f)] [SerializeField] float dimmedAlpha = 0.4f;

    CanvasGroup group;
    float shownFill;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    void Update()
    {
        if (controller == null) return;

        bool access = controller.HasTurboAccess;
        float remaining = controller.TurboAccessRemaining;

        // Leche: baja suave con el tiempo de permiso.
        float target = controller.TurboAccessFraction;
        shownFill = Mathf.Lerp(shownFill, target, 1f - Mathf.Exp(-fillSmoothing * Time.deltaTime));
        if (milkFill != null) milkFill.fillAmount = shownFill;

        bool warning = access && remaining <= warningSeconds;
        bool blink = warning && Mathf.Repeat(Time.time, 0.5f) < 0.25f;
        if (milkFill != null) milkFill.color = blink ? warningColor : milkColor;

        // Todo el biberón se atenúa si no hay turbo.
        group.alpha = Mathf.MoveTowards(group.alpha, access ? 1f : dimmedAlpha, 6f * Time.deltaTime);

        // Tecla Q.
        bool ready = controller.CanUseTurbo;
        bool active = controller.IsTurboActive;
        if (keyBackground != null)
            keyBackground.color = active ? keyBusyColor : ready ? keyReadyColor : keyOffColor;
        if (keyBadge != null)
        {
            float pulse = ready ? 1f + 0.08f * Mathf.Sin(Time.time * 8f) : 1f;
            keyBadge.localScale = Vector3.one * pulse;
        }

        if (secondsText != null)
        {
            if (!access) secondsText.text = "";
            else secondsText.text = remaining.ToString("0.0", CultureInfo.InvariantCulture) + " s";
            secondsText.color = blink ? warningColor : Color.white;
        }
    }
}
