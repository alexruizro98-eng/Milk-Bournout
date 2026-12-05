using TMPro;
using UnityEngine;

/// <summary>
/// Marcador en pantalla del bebé recogible más cercano.
/// Si está a la vista, el icono flota sobre él; si no, se pega al borde y apunta hacia él.
/// En el rescate (cuenta de 10 s) se muestra siempre y más grande.
/// Ponlo en el Canvas. "marker" es un objeto UI (flecha/icono) con anchors y pivote al centro.
/// </summary>
public class BabyIndicator : MonoBehaviour
{
    [SerializeField] Transform stroller;
    [SerializeField] Camera cam;
    [SerializeField] BabyRescueTimer rescueTimer;
    [SerializeField] StrollerPassengers passengers;

    [Header("UI")]
    [SerializeField] RectTransform marker;
    [Tooltip("Parte del marcador que gira hacia el bebé cuando está fuera de pantalla (flecha). Opcional.")]
    [SerializeField] RectTransform arrow;
    [SerializeField] TMP_Text distanceText;

    [Header("Legibilidad del texto de distancia")]
    [Tooltip("Tamaño final del texto respecto a como lo diseñaste (no se encoge con el marcador).")]
    [SerializeField] float labelScale = 0.85f;
    [Tooltip("Fondo oscuro detrás del texto para que se lea sobre cualquier escenario.")]
    [SerializeField] Color labelBackground = new Color(0f, 0f, 0f, 0.7f);
    [SerializeField] Vector2 labelPadding = new Vector2(18f, 6f);
    [SerializeField] float edgePadding = 70f;
    [SerializeField] float worldHeightOffset = 1.6f;

    [Header("Discreción (para no tapar la vista)")]
    [Tooltip("Con el bebé a la vista, el marcador es pequeño y translúcido.")]
    [SerializeField, Range(0f, 1f)] float onScreenAlpha = 0.5f;
    [SerializeField] float onScreenScale = 0.45f;
    [Tooltip("Cuando el bebé está fuera de pantalla, la flecha del borde es algo más visible.")]
    [SerializeField, Range(0f, 1f)] float edgeAlpha = 0.85f;
    [SerializeField] float edgeScale = 0.6f;
    [Tooltip("Si el bebé está a la vista y más cerca que esto (m), se oculta: ya lo ves.")]
    [SerializeField] float hideWhenCloserThan = 14f;
    [Tooltip("Si el bebé está a la vista y más lejos que esto (m), se oculta el texto de distancia.")]
    [SerializeField] float showDistanceTextBelow = 60f;
    [SerializeField] float fadeSpeed = 8f;

    [Header("Cuándo se muestra")]
    [Tooltip("Solo si la carriola tiene sitio libre.")]
    [SerializeField] bool hideWhenFull = true;
    [Tooltip("Distancia máxima (m). 0 = sin límite.")]
    [SerializeField] float maxDistance = 0f;
    [Tooltip("Multiplicador de tamaño durante el rescate (10 s).")]
    [SerializeField] float rescueScale = 1.25f;

    Canvas canvas;
    CanvasGroup group;
    RectTransform labelBg;
    RectTransform canvasRect;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        canvasRect = canvas.GetComponent<RectTransform>();
        if (cam == null) cam = Camera.main;
        group = marker.GetComponent<CanvasGroup>();
        if (group == null) group = marker.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false; group.blocksRaycasts = false;
        group.alpha = 0f;
        SetupLabel();
    }

    void SetupLabel()
    {
        if (distanceText == null) return;

        distanceText.color = Color.white;
        distanceText.fontStyle = FontStyles.Bold;
        distanceText.outlineWidth = 0.35f;
        distanceText.outlineColor = new Color32(0, 0, 0, 255);
        distanceText.textWrappingMode = TextWrappingModes.NoWrap;
        distanceText.rectTransform.anchoredPosition = new Vector2(0f, -75f);
        distanceText.alignment = TextAlignmentOptions.Center;

        // Fondo oscuro justo detrás del texto.
        GameObject go = new GameObject("DistanceBackground", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        labelBg = go.GetComponent<RectTransform>();
        labelBg.SetParent(distanceText.transform.parent, false);
        labelBg.SetSiblingIndex(distanceText.transform.GetSiblingIndex());
        labelBg.anchorMin = labelBg.anchorMax = labelBg.pivot = new Vector2(0.5f, 0.5f);
        labelBg.anchoredPosition = distanceText.rectTransform.anchoredPosition;
        UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
        img.color = labelBackground;
        img.raycastTarget = false;
    }

    void LateUpdate()
    {
        Baby best = FindNearest();
        bool rescuing = rescueTimer != null && rescueTimer.IsActive;

        if (best == null)
        {
            FadeTo(0f);
            return;
        }

        float distance = Vector3.Distance(stroller.position, best.transform.position);
        Vector3 world = best.transform.position + Vector3.up * worldHeightOffset;
        Vector3 vp = cam.WorldToViewportPoint(world);
        bool behind = vp.z < 0f;
        if (behind) { vp.x = 1f - vp.x; vp.y = 1f - vp.y; } // espejo: indica el lado hacia el que girar

        Vector2 size = canvasRect.rect.size;
        Vector2 p = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y);
        bool onScreen = !behind && Mathf.Abs(p.x) < size.x * 0.5f - edgePadding && Mathf.Abs(p.y) < size.y * 0.5f - edgePadding;

        if (!onScreen)
        {
            Vector2 half = size * 0.5f - Vector2.one * edgePadding;
            float s = Mathf.Min(half.x / Mathf.Max(0.01f, Mathf.Abs(p.x)), half.y / Mathf.Max(0.01f, Mathf.Abs(p.y)));
            if (p.sqrMagnitude < 1f) p = Vector2.up; // justo detrás: manda la flecha hacia arriba
            else p *= s;
        }

        // A la vista y cerca: no hace falta señalarlo (salvo en el rescate, donde cada segundo cuenta).
        bool hide = onScreen && !rescuing && distance < hideWhenCloserThan;

        marker.anchoredPosition = p;
        if (arrow != null)
            arrow.localRotation = onScreen ? Quaternion.Euler(0, 0, 180f) // flecha hacia abajo, señala al bebé
                                           : Quaternion.Euler(0, 0, Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg - 90f);

        float baseScale = onScreen ? onScreenScale : edgeScale;
        float pulse = rescuing ? rescueScale * (1f + 0.06f * Mathf.Sin(Time.time * 10f)) : 1f;
        marker.localScale = Vector3.one * baseScale * pulse;

        if (distanceText != null)
        {
            bool showText = !onScreen || distance < showDistanceTextBelow;
            if (distanceText.gameObject.activeSelf != showText) distanceText.gameObject.SetActive(showText);
            if (labelBg != null && labelBg.gameObject.activeSelf != showText) labelBg.gameObject.SetActive(showText);
            distanceText.text = Mathf.RoundToInt(distance) + " m";

            // El texto conserva su tamaño aunque el marcador se encoja.
            float inv = labelScale / Mathf.Max(0.01f, marker.localScale.x);
            distanceText.rectTransform.localScale = Vector3.one * inv;
            if (labelBg != null)
            {
                distanceText.ForceMeshUpdate();
                labelBg.sizeDelta = distanceText.GetPreferredValues() + labelPadding;
                labelBg.localScale = Vector3.one * inv;
            }
        }

        float alpha = onScreen ? onScreenAlpha : edgeAlpha;
        if (rescuing) alpha = 1f;
        FadeTo(hide ? 0f : alpha);
    }

    void FadeTo(float target)
    {
        group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
    }

    Baby FindNearest()
    {
        bool rescuing = rescueTimer != null && rescueTimer.IsActive;
        if (hideWhenFull && !rescuing && passengers != null && passengers.Count >= passengers.Capacity) return null;

        Baby best = null;
        float bestSqr = maxDistance > 0f ? maxDistance * maxDistance : float.MaxValue;
        foreach (Baby b in Baby.All)
        {
            if (!b.CanBePickedUp) continue;
            float d = (b.transform.position - stroller.position).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = b; }
        }
        return best;
    }
}