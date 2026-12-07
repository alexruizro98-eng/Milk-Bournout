using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Velocímetro de aguja. Siempre visible; dentro de una LoopWarningZone muestra además una cuña roja
/// con la velocidad mínima para el loop (parpadea si vas por debajo y estás cerca de la entrada).
/// La aguja se vuelve naranja al superar la velocidad máxima normal (zona de turbo) y verde al alcanzar el mínimo del loop.
/// Reemplaza a la barra de velocidad de LoopWarningHUD (puedes borrar esa barra).
/// Funciona con cualquier arte: calibra Zero Angle / Max Angle con la sección 'Calibración'.
/// </summary>
public class SpeedometerHUD : MonoBehaviour
{
    [SerializeField] StrollerController controller;

    [Header("Piezas (todas del mismo tamaño que el dial)")]
    [Tooltip("Imagen de la aguja apuntando hacia ARRIBA, pivote al centro.")]
    [SerializeField] RectTransform needle;
    [SerializeField] Image needleImage;
    [Tooltip("Cuña roja del mínimo del loop (apunta hacia arriba, pivote al centro).")]
    [SerializeField] RectTransform requiredTick;
    [SerializeField] Image requiredTickImage;
    [SerializeField] TMP_Text speedText;

    [Header("Ángulos (grados, rotación Z)")]
    [Tooltip("Rotación Z de la aguja cuando la velocidad es 0. Ajústala con la calibración hasta que apunte al 0 de tu dial.")]
    [SerializeField] float zeroAngle = 135f;
    [Tooltip("Rotación Z de la aguja en la velocidad máxima del dial (el último número). Si el dial gira hacia la derecha, es menor que Zero Angle.")]
    [SerializeField] float maxAngle = -135f;
    [SerializeField] float needleSmoothing = 14f;

    [Header("Marca del mínimo (si no asignas 'Required Tick', se crea sola)")]
    [Tooltip("Distancia (px) desde el borde del dial hacia adentro a la que se dibuja la marca roja autogenerada.")]
    [SerializeField] float tickInset = 6f;
    [SerializeField] Vector2 tickSize = new Vector2(14f, 36f);

    [Header("Calibración con tu arte (se ve en el editor, sin dar Play)")]
    [Tooltip("Activa para colocar la aguja con el slider de abajo.")]
    [SerializeField] bool usePreview;
    [Range(0f, 1f)]
    [Tooltip("0 = velocidad cero, 1 = velocidad máxima del dial.")]
    [SerializeField] float previewT;

    [Header("Número")]
    [Tooltip("Factor para mostrar la velocidad (3.6 convierte m/s a km/h).")]
    [SerializeField] float displayMultiplier = 3.6f;
    [SerializeField] string unit = "km/h";

    [Header("Colores de la aguja")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color turboZoneColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] Color okColor = new Color(0.4f, 1f, 0.5f);
    [SerializeField] Color requiredColor = new Color(1f, 0.48f, 0.5f);

    float shownT;

    void Awake()
    {
        EnsureTick();
    }

    // Crea una marca roja si el arte no trae una: un contenedor del tamaño del dial que gira, con un rectángulo arriba.
    void EnsureTick()
    {
        if (requiredTick != null || needle == null) return;

        GameObject holder = new GameObject("RequiredTick", typeof(RectTransform));
        RectTransform h = holder.GetComponent<RectTransform>();
        h.SetParent(needle.parent, false);
        h.SetSiblingIndex(needle.GetSiblingIndex()); // justo debajo de la aguja
        h.anchorMin = h.anchorMax = needle.anchorMin == needle.anchorMax ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.5f);
        h.pivot = new Vector2(0.5f, 0.5f);
        h.anchoredPosition = needle.anchoredPosition;
        h.sizeDelta = needle.parent is RectTransform p ? p.rect.size : needle.sizeDelta;

        GameObject mark = new GameObject("Mark", typeof(RectTransform), typeof(Image));
        RectTransform m = mark.GetComponent<RectTransform>();
        m.SetParent(h, false);
        m.anchorMin = m.anchorMax = new Vector2(0.5f, 1f);
        m.pivot = new Vector2(0.5f, 1f);
        m.sizeDelta = tickSize;
        m.anchoredPosition = new Vector2(0f, -tickInset);
        Image img = mark.GetComponent<Image>();
        img.color = requiredColor;
        img.raycastTarget = false;

        requiredTick = h;
        requiredTickImage = img;
        holder.SetActive(false);
    }

    void OnValidate()
    {
        // Calibración en el editor: coloca la aguja según el slider para ajustar Zero Angle y Max Angle.
        if (!Application.isPlaying && usePreview && needle != null)
            needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(zeroAngle, maxAngle, previewT));
    }

    void Update()
    {
        if (controller == null) return;

        float top = Mathf.Max(0.01f, controller.MaxTurboSpeed * 1.1f);
        float speed = Mathf.Abs(controller.ForwardSpeed);
        float target = Mathf.Clamp01(speed / top);
        shownT = Mathf.Lerp(shownT, target, 1f - Mathf.Exp(-needleSmoothing * Time.deltaTime));

        if (needle != null)
            needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(zeroAngle, maxAngle, shownT));

        LoopWarningZone zone = LoopWarningZone.Active;
        bool inZone = zone != null;
        bool enough = inZone && speed >= zone.RequiredSpeed;

        if (needleImage != null)
            needleImage.color = enough ? okColor : speed > controller.MaxSpeed * 1.02f ? turboZoneColor : normalColor;

        if (requiredTick != null)
        {
            if (requiredTick.gameObject.activeSelf != inZone) requiredTick.gameObject.SetActive(inZone);
            if (inZone)
            {
                float t = Mathf.Clamp01(zone.RequiredSpeed / top);
                requiredTick.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(zeroAngle, maxAngle, t));

                if (requiredTickImage != null)
                {
                    bool close = zone.DistanceTo(controller.transform.position) < 20f;
                    bool blink = !enough && close && Mathf.Repeat(Time.time, 0.5f) < 0.25f;
                    requiredTickImage.color = enough ? okColor : blink ? Color.white : requiredColor;
                }
            }
        }

        if (speedText != null)
            speedText.text = Mathf.RoundToInt(speed * displayMultiplier).ToString(CultureInfo.InvariantCulture) + "\n<size=60%>" + unit + "</size>";
    }
}
