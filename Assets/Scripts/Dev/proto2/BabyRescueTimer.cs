using System;
using UnityEngine;

/// <summary>
/// Cuenta atrás de rescate: en cuanto la carriola pierde su ÚLTIMO bebé a bordo,
/// empieza una cuenta (10 s por defecto) para recoger otro. Si lo logra, la cuenta se cancela;
/// si llega a cero, se acaba el tiempo (OnExpired) y GameOverManager decide la derrota.
/// La carrera empieza sin bebés, así que la cuenta no corre hasta que se haya llevado al menos uno.
/// </summary>
public class BabyRescueTimer : MonoBehaviour
{
    [SerializeField] StrollerPassengers passengers;
    [Tooltip("Segundos para recoger otro bebé tras perder el último.")]
    [SerializeField] float rescueSeconds = 10f;

    bool hasCarriedBabies;

    public bool IsActive { get; private set; }
    /// <summary>Segundos que quedan para recoger un bebé.</summary>
    public float Remaining { get; private set; }
    public float RescueSeconds => rescueSeconds;

    public event Action OnStarted;
    public event Action OnCancelled;
    public event Action OnExpired;

    void OnEnable()
    {
        if (passengers != null) passengers.OnCountChanged += HandleCountChanged;
    }

    void OnDisable()
    {
        if (passengers != null) passengers.OnCountChanged -= HandleCountChanged;
    }

    void Start()
    {
        if (passengers == null)
            Debug.LogWarning($"{name}: asigna el StrollerPassengers de la carriola en BabyRescueTimer.", this);
    }

    void HandleCountChanged(int count)
    {
        if (count > 0)
        {
            hasCarriedBabies = true;
            if (IsActive) Cancel();
        }
        else if (hasCarriedBabies && !IsActive)
        {
            Begin();
        }
    }

    void Begin()
    {
        IsActive = true;
        Remaining = rescueSeconds;
        OnStarted?.Invoke();
    }

    void Cancel()
    {
        IsActive = false;
        OnCancelled?.Invoke();
    }

    void Update()
    {
        if (!IsActive) return;

        Remaining -= Time.deltaTime;
        if (Remaining > 0f) return;

        Remaining = 0f;
        IsActive = false;
        OnExpired?.Invoke();
    }
}
