using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Aviso de loop en pantalla: banner "¡LOOP en N m!" con una pista de qué hacer y una barra de velocidad
/// con una raya roja en la velocidad mínima. Solo se ve dentro de una LoopWarningZone.
/// Ponlo en un objeto del Canvas con CanvasGroup que contenga el banner y la barra.
/// </summary>
public class LoopWarningHUD : MonoBehaviour
{
    [SerializeField] StrollerController controller;

    [Header("Banner")]
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text hintText;

    [Header("Barra de velocidad")]
    [Tooltip("Rect que crece de abajo hacia arriba: anchors Min (0,0) y Max (1,0). El script mueve Max Y.")]
    [SerializeField] RectTransform speedFill;
    [SerializeField] Image speedFillImage;
    [Tooltip("Raya de velocidad mínima: anchors Min.Y = Max.Y. El script mueve ambos.")]
    [SerializeField] RectTransform requiredMark;
    [SerializeField] Image requiredMarkImage;
    [SerializeField] Color belowColor = new Color(1f, 0.93f, 0.7f);
    [SerializeField] Color okColor = new Color(0.4f, 1f, 0.5f);
    [SerializeField] Color markColor = new Color(1f, 0.48f, 0.5f);

    CanvasGroup group;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    void Update()
    {
        LoopWarningZone zone = LoopWarningZone.Active;
        bool show = zone != null && controller != null;
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, 6f * Time.deltaTime);
        if (!show) return;

        float distance = zone.DistanceTo(controller.transform.position);
        float speed = Mathf.Abs(controller.ForwardSpeed);
        float required = zone.RequiredSpeed;
        bool enough = speed >= required;

        if (titleText != null)
            titleText.text = "¡LOOP en " + Mathf.RoundToInt(distance).ToString(CultureInfo.InvariantCulture) + " m!";

        if (hintText != null)
        {
            if (enough) hintText.text = "¡Así! Mantén la velocidad";
            else if (controller.IsTurboActive) hintText.text = "¡Turbo!";
            else if (controller.CanUseTurbo) hintText.text = "¡Pulsa Q!";
            else if (controller.HasTurboAccess) hintText.text = "Espera el turbo...";
            else hintText.text = "Busca la leche";
        }

        // Barra: llega hasta la velocidad máxima con turbo.
        float top = Mathf.Max(0.01f, controller.MaxTurboSpeed * 1.05f);
        float fill = Mathf.Clamp01(speed / top);
        float mark = Mathf.Clamp01(required / top);

        if (speedFill != null)
        {
            Vector2 max = speedFill.anchorMax; max.y = fill; speedFill.anchorMax = max;
        }
        if (speedFillImage != null) speedFillImage.color = enough ? okColor : belowColor;

        if (requiredMark != null)
        {
            Vector2 a = requiredMark.anchorMin; a.y = mark; requiredMark.anchorMin = a;
            Vector2 b = requiredMark.anchorMax; b.y = mark; requiredMark.anchorMax = b;
        }
        if (requiredMarkImage != null)
        {
            // Parpadea si aún no llegas y estás cerca de la entrada.
            bool blink = !enough && distance < 20f && Mathf.Repeat(Time.time, 0.5f) < 0.25f;
            requiredMarkImage.color = enough ? okColor : blink ? Color.white : markColor;
        }
    }
}
