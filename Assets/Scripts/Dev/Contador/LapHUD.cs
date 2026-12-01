using TMPro;
using UnityEngine;

public class LapHUD : MonoBehaviour
{
    [SerializeField] private LapManager lapManager;
    [SerializeField] private TextMeshProUGUI lapText;

    private void Start()
    {
        UpdateLap(
            lapManager.CurrentLap,
            lapManager.GetTotalLaps());

        lapManager.LapChanged += UpdateLap;
    }

    private void OnDestroy()
    {
        lapManager.LapChanged -= UpdateLap;
    }

    private void UpdateLap(int currentLap, int totalLaps)
    {
        lapText.text = $"VUELTA {currentLap}/{totalLaps}";
    }
}