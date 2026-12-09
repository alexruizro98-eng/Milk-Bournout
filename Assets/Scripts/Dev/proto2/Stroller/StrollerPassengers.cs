using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lleva la cuenta de los bebés a bordo de la carriola: los sube a los asientos
/// y los expulsa cuando algo (choque, loop...) llama a Dislodge().
/// Va en el objeto raíz de la carriola. No sabe nada de cómo se maneja.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class StrollerPassengers : MonoBehaviour
{
    [Header("Asientos")]
    [Tooltip("Un objeto vacío por asiento, hijo de la carriola. Su posición es donde se sienta el bebé.")]
    [SerializeField] Transform[] seats;
    [Tooltip("Segundos que tarda el bebé en saltar al asiento.")]
    [SerializeField] float boardTime = 0.35f;

    [Header("Expulsión")]
    [Tooltip("Cuánta de la velocidad de la carriola conserva el bebé al salir (0..1).")]
    [SerializeField] float inheritVelocity = 0.5f;
    [Tooltip("Velocidad hacia arriba al salir (m/s, respecto al 'arriba' de la carriola).")]
    [SerializeField] float ejectUpSpeed = 5f;
    [Tooltip("Velocidad lateral o en la dirección del golpe al salir (m/s).")]
    [SerializeField] float ejectPushSpeed = 3f;
    [Tooltip("Segundos tras salir en los que no se puede volver a recoger.")]
    [SerializeField] float pickupDelay = 1.5f;
    [Tooltip("Segundos hasta que un bebé expulsado desaparece si nadie lo recoge.")]
    [SerializeField] float ejectedLifetime = 10f;
    [Tooltip("Segundos tras perder un bebé en los que no se pierde otro (evita perderlos todos de un golpe).")]
    [SerializeField] float invulnerabilityTime = 1f;

    Rigidbody rb;
    Baby[] riders;
    Collider[] strollerColliders;
    float invulnerableUntil;

    /// <summary>Un bebé se subió a bordo.</summary>
    public event Action<Baby> OnBabyAdded;
    /// <summary>Un bebé salió expulsado.</summary>
    public event Action<Baby> OnBabyLost;
    /// <summary>Cambió la cantidad de bebés a bordo (parámetro: cuántos hay ahora).</summary>
    public event Action<int> OnCountChanged;

    public int Capacity => riders.Length;
    public int Count
    {
        get
        {
            int n = 0;
            foreach (Baby b in riders) if (b != null) n++;
            return n;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (seats == null) seats = new Transform[0];
        riders = new Baby[seats.Length];
        if (seats.Length == 0)
            Debug.LogWarning($"{name}: StrollerPassengers no tiene asientos. Agrégalos en la lista 'Seats'.", this);

        // Colliders de la carriola (sin triggers): los bebés expulsados los ignoran.
        List<Collider> colliders = new List<Collider>();
        foreach (Collider c in GetComponentsInChildren<Collider>())
            if (!c.isTrigger) colliders.Add(c);
        strollerColliders = colliders.ToArray();
    }

    /// <summary>Intenta subir un bebé a un asiento libre. Devuelve false si no se pudo.</summary>
    public bool TryBoard(Baby baby)
    {
        if (baby == null || !baby.CanBePickedUp) return false;

        int seat = FindFreeSeat();
        if (seat < 0) return false;

        riders[seat] = baby;
        baby.BoardSeat(seats[seat], boardTime);

        OnBabyAdded?.Invoke(baby);
        OnCountChanged?.Invoke(Count);
        return true;
    }

    /// <summary>
    /// Expulsa hasta 'count' bebés (el último en subir sale primero).
    /// 'direction' es hacia dónde salen disparados (ej. la dirección del golpe); si es cero, salen de lado al azar.
    /// Devuelve cuántos salieron. Tras perder alguno hay unos segundos de invulnerabilidad.
    /// </summary>
    public int Dislodge(int count, Vector3 direction)
    {
        if (count <= 0 || Time.time < invulnerableUntil) return 0;

        int lost = 0;
        for (int i = riders.Length - 1; i >= 0 && lost < count; i--)
        {
            if (riders[i] == null) continue;
            Eject(i, direction);
            lost++;
        }

        if (lost > 0)
        {
            invulnerableUntil = Time.time + invulnerabilityTime;
            OnCountChanged?.Invoke(Count);
        }
        return lost;
    }

    void Eject(int seat, Vector3 direction)
    {
        Baby baby = riders[seat];
        riders[seat] = null;

        Vector3 push = direction.sqrMagnitude > 0.01f
            ? direction.normalized
            : transform.right * UnityEngine.Random.Range(-1f, 1f);

        Vector3 velocity = rb.linearVelocity * inheritVelocity 
                         + transform.up * ejectUpSpeed
                         + push * ejectPushSpeed;

        baby.Eject(velocity, strollerColliders, pickupDelay, ejectedLifetime);
        OnBabyLost?.Invoke(baby);
    }

    int FindFreeSeat()
    {
        for (int i = 0; i < riders.Length; i++)
            if (riders[i] == null) return i;
        return -1;
    }
}