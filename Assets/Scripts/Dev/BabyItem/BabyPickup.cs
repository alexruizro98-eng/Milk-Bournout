using UnityEngine;

//Va en el mismo objeto que Baby. Cuando una carriola entra en su zona de recogida
//(el Pickup Trigger del Baby), intenta subirlo a un asiento.
//Usa OnTriggerStay para que un bebé expulsado, que no se puede recoger durante un instante, se recoja solo en cuanto termine la espera si la carriola sigue encima.

[RequireComponent(typeof(Baby))]
public class BabyPickup : MonoBehaviour
{
    Baby baby;

    void Awake()
    {
        baby = GetComponent<Baby>();
    }

    void OnTriggerStay(Collider other)
    {
        if (!baby.CanBePickedUp) return;

        StrollerPassengers passengers = other.GetComponentInParent<StrollerPassengers>();
        if (passengers != null) passengers.TryBoard(baby);
    }
}
