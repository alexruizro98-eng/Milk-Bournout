using UnityEngine;

// Valores de manejo de una carriola. 

[CreateAssetMenu(fileName = "StrollerStats", menuName = "Stroller/Stats")]
public class StrollerStats : ScriptableObject
{
    [Header("Velocidad (m/s)")]
    public float maxForwardSpeed = 18f;
    public float maxReverseSpeed = 6f;

    [Header("Aceleracion (m/s²)")]
    [Tooltip("Aceleracion base. Se multiplica por la curva de abajo.")]
    public float acceleration = 12f;

    [Tooltip("X = velocidad actual / velocidad maxima (0..1). Y = multiplicador de aceleracion. " +
             "Arranque fuerte y cada vez más suave al acercarse al maximo.")]
    public AnimationCurve accelerationCurve = new AnimationCurve(new Keyframe(0f, 1.6f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.25f));

    [Tooltip("Frenado al pedir el sentido contrario al que va.")]
    public float brakeDeceleration = 28f;

    [Tooltip("Frenado natural al soltar el acelerador.")]
    public float coastDeceleration = 6f;

    [Header("Giro")]
    [Tooltip("Grados por segundo con el volante a tope.")]
    public float turnSpeed = 110f;

    [Tooltip("Velocidad a partir de la cual el giro es completo. Por debajo gira menos (no gira parada).")]
    public float fullTurnSpeed = 6f;

    [Header("Agarre")]
    [Tooltip("Que tan rapido se anula el deslizamiento lateral. Bajo = derrapa, alto = sobre rieles.")]
    public float lateralGrip = 10f;

    [Header("Derrape")]
    [Tooltip("Velocidad minima para poder iniciar un derrape.")]
    public float minDriftSpeed = 8f;

    [Tooltip("Agarre lateral durante el derrape (bajo = desliza mucho).")]
    public float driftGrip = 1.5f;

    [Tooltip("Giro minimo durante el derrape, cuando el jugador gira CONTRA la curva (0..1).")]
    public float driftMinSteer = 0.5f;

    [Tooltip("Giro maximo durante el derrape, cuando el jugador gira A FAVOR de la curva.")]
    public float driftMaxSteer = 1.3f;

   // [Header("Salto")]
    //[Tooltip("Velocidad vertical inicial del salto (m/s).")]
   // public float jumpVelocity = 9f;

    [Tooltip("Gravedad extra en el aire (1 = normal). Mas alto = salto más seco y menos flotante.")]
    public float gravityMultiplier = 2f;

    [Header("Superficies (rampas y loops)")]
    [Tooltip("Fuerza (m/s2) que pega la carriola a la superficie sobre la que va, sea suelo, pared o techo. " +
             "Sustituye a la gravedad mientras toca superficie. Debe ser mayor que la gravedad (9.8).")]
    public float surfaceAdhesion = 25f;

    [Tooltip("Segundos que se sigue considerando 'en suelo' tras perder el contacto (cruces de curvas, baches, salto de coyote).")]
    public float groundGraceTime = 0.1f;

    [Tooltip("Que tan rapido se suaviza la inclinación del suelo detectada (evita temblor en mallas facetadas). Mas alto = mas fiel a la malla.")]
    public float normalSmoothing = 15f;
    [Tooltip("Que tan rápido se inclina la carriola para seguir la superficie. Subir si el loop es muy cerrado o vas muy rapido.")]
    public float groundAlignSpeed = 14f;

    [Tooltip("Que tan rapido se endereza en el aire.")]
    public float airAlignSpeed = 3f;
    [Tooltip("Una superficie cuenta como 'empinada' si la componente vertical de su normal es menor que esto " +
             "(1 = plano, 0.5 = 60° de inclinación, 0 = pared, negativo = techo).")]
    public float steepNormalY = 0.5f;

    [Tooltip("Velocidad mínima hacia adelante en superficies empinadas, aunque sueltes el acelerador. " +
             "Garantiza que no te quedes parado en la pared o el techo del loop.")]
    public float steepMinSpeed = 10f;

    [Header("Turbo (tecla Q)")]
    [Tooltip("Multiplica la velocidad máxima mientras dura el turbo.")]
    public float turboMultiplier = 1.5f;
    [Tooltip("Segundos que puedes usar la tecla Q después de recoger el item. Al acabar, el turbo se desactiva hasta recoger otro.")]
    public float turboAccessDuration = 10f;
    [Tooltip("Segundos que dura cada turbo.")]
    public float turboDuration = 1f;
    [Tooltip("Segundos de espera entre un turbo y el siguiente dentro del tiempo de uso (0 = sin espera).")]
    public float turboCooldown = 3f;
    [Tooltip("Aceleración mientras dura el turbo (más alta = patada más fuerte).")]
    public float turboAcceleration = 40f;
}