using UnityEngine;


//zDetecta choques fuertes de la carriola y expulsa bebés.
// Ignora el contacto con el suelo, las rampas y el loop (superficies sobre las que va montada),
// así los aterrizajes y el loop no cuentan como choque.

[RequireComponent(typeof(Rigidbody), typeof(StrollerPassengers))]
public class StrollerImpact : MonoBehaviour
{
    [Tooltip("Velocidad del golpe (m/s) por debajo de la cual no se pierde ningún bebé.")]
    [SerializeField] float minImpactSpeed = 6f;
    [Tooltip("Cada cuántos m/s por encima del mínimo se pierde un bebé más.")]
    [SerializeField] float speedPerExtraBaby = 6f;
    [Tooltip("Un contacto se considera 'suelo' si su normal está alineada con el eje arriba/abajo de la carriola más que este valor (0..1).")]
    [Range(0f, 1f)]
    [SerializeField] float surfaceContactDot = 0.6f;

    StrollerPassengers passengers;

    void Awake()
    {
        passengers = GetComponent<StrollerPassengers>();
    }

    void OnCollisionEnter(Collision collision)
    {
        ContactPoint contact = collision.GetContact(0);

        // Superficie sobre la que va montada (suelo, rampa, techo del loop): no es un choque.
        float alignment = Mathf.Abs(Vector3.Dot(contact.normal, transform.up));
        if (alignment > surfaceContactDot) return;

        // Solo cuenta la parte del golpe que va de frente contra la superficie (rozar una pared no).
        float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
        if (impactSpeed < minImpactSpeed) return;

        int babiesLost = 1 + Mathf.FloorToInt((impactSpeed - minImpactSpeed) / speedPerExtraBaby);
        passengers.Dislodge(babiesLost, transform.forward);
    }
}
