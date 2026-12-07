using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// Contador de bebés a bordo: "BEBÉS 2/4". El segundo número es lo que exige la victoria (RaceManager).
/// Da un golpecito de escala al subir un bebé, parpadea en rojo al perder uno y se pone verde con todos a bordo.
/// </summary>
public class BabyCounterHUD : MonoBehaviour
{
    [SerializeField] StrollerPassengers passengers;
    [Tooltip("De aquí sale el total a llevar. Si se deja vacío, se muestra la capacidad de la carriola.")]
    [SerializeField] RaceManager race;
    [SerializeField] TMP_Text counterText;
    [SerializeField] string label = "BEBÉS";

    [Header("Colores")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color completeColor = new Color(0.4f, 1f, 0.5f);
    [SerializeField] Color lostColor = new Color(1f, 0.35f, 0.3f);

    [Header("Animación")]
    [SerializeField] float punchScale = 1.35f;
    [SerializeField] float punchDuration = 0.35f;

    float punchTimer;
    float lostTimer;
    int lastCount = -1;

    void OnEnable()
    {
        if (passengers != null) passengers.OnBabyLost += OnLost;
    }

    void OnDisable()
    {
        if (passengers != null) passengers.OnBabyLost -= OnLost;
    }

    void OnLost(Baby baby) { lostTimer = 0.5f; }

    void Update()
    {
        if (passengers == null || counterText == null) return;

        int count = passengers.Count;
        int total = race != null && race.RequiredBabies > 0 ? race.RequiredBabies : passengers.Capacity;

        if (count != lastCount)
        {
            if (lastCount >= 0 && count > lastCount) punchTimer = punchDuration;
            lastCount = count;
        }

        counterText.text = label + " " + count.ToString(CultureInfo.InvariantCulture) + "/" + total.ToString(CultureInfo.InvariantCulture);

        // Color: rojo un instante al perder, verde con todos a bordo.
        lostTimer -= Time.unscaledDeltaTime;
        bool complete = total > 0 && count >= total;
        counterText.color = lostTimer > 0f ? lostColor : complete ? completeColor : normalColor;

        // Golpecito de escala al subir un bebé.
        float scale = 1f;
        if (punchTimer > 0f)
        {
            punchTimer -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(punchTimer / punchDuration);
            scale = 1f + (punchScale - 1f) * Mathf.Sin(k * Mathf.PI);
        }
        counterText.rectTransform.localScale = Vector3.one * scale;
    }
}
