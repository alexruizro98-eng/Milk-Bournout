using System;
using UnityEngine;

/// <summary>
/// Cuenta vueltas y obliga a pasar por todos los puntos de control EN ORDEN (no se puede cortar camino).
/// La lista "checkpoints" va en orden de recorrido: el elemento 0 es la LÍNEA DE META/SALIDA,
/// los demás son los puntos de control intermedios. Una vuelta cuenta solo al volver a cruzar la meta
/// después de haber pasado por todos. La carriola empieza justo ANTES de la meta.
/// </summary>
public class LapTracker : MonoBehaviour
{
    [Tooltip("En orden de recorrido. [0] = línea de meta/salida. Mínimo 2.")]
    [SerializeField] Checkpoint[] checkpoints;
    [SerializeField] int totalLaps = 3;
    [Tooltip("Escribe en la consola por qué se acepta o se ignora cada cruce. Útil mientras montas la pista.")]
    [SerializeField] bool logDebug = true;

    int next = 1;            // índice del siguiente punto que debe cruzar
    int lastPassed = -1;     // último punto válido cruzado
    bool racing;
    float lapTimer;

    public bool IsRacing => racing;
    public int TotalLaps => totalLaps;
    public int CurrentLap { get; private set; } = 1;
    public bool Finished { get; private set; }
    public float CurrentLapTime => lapTimer;
    public float BestLapTime { get; private set; } = -1f;
    public float LastLapTime { get; private set; } = -1f;
    /// <summary>Puntos de control intermedios ya cruzados en esta vuelta.</summary>
    public int PassedThisLap => next == 0 ? checkpoints.Length - 1 : next - 1;
    public int CheckpointsPerLap => checkpoints.Length - 1;
    public Checkpoint Next => checkpoints != null && checkpoints.Length > 0 ? checkpoints[next] : null;

    /// <summary>(índice del punto, cuántos intermedios van en esta vuelta). El índice 0 es la meta.</summary>
    public event Action<int, int> OnCheckpointReached;
    /// <summary>(vuelta completada, tiempo de esa vuelta).</summary>
    public event Action<int, float> OnLapCompleted;
    public event Action OnFinished;
    /// <summary>Se cruzó la meta de la última vuelta pero no se cumple la condición (p. ej. faltan bebés): hay que dar otra vuelta.</summary>
    public event Action OnFinishDenied;

    /// <summary>Condición extra para terminar la carrera. Si devuelve false al cruzar la meta final, no se gana todavía.</summary>
    public Func<bool> FinishCondition;
    /// <summary>Se cruzó un punto que no tocaba: te saltaste uno. Parámetro: el punto que faltaba.</summary>
    public event Action<Checkpoint> OnMissedCheckpoint;

    void Awake()
    {
        if (checkpoints == null || checkpoints.Length < 2)
        {
            Debug.LogError("LapTracker necesita al menos 2 checkpoints (la meta y uno intermedio).", this);
            enabled = false;
            return;
        }
        for (int i = 0; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] == null) { Debug.LogError($"LapTracker: el elemento {i} de 'Checkpoints' está vacío.", this); continue; }
            checkpoints[i].Init(this, i);
        }
    }

    void Update()
    {
        if (racing && !Finished) lapTimer += Time.deltaTime;
    }

    public void BeginRace()
    {
        racing = true;
        lapTimer = 0f;
    }

    /// <summary>Posición donde reaparecer: el último punto de control cruzado. false si aún no pasó por ninguno.</summary>
    public bool TryGetRespawnPose(out Vector3 position, out Quaternion rotation)
    {
        if (lastPassed >= 0)
        {
            Checkpoint cp = checkpoints[lastPassed];
            position = cp.RespawnPosition;
            rotation = cp.RespawnRotation;
            return true;
        }
        position = default; rotation = default;
        return false;
    }

    public void Reach(Checkpoint cp, StrollerController stroller)
    {
        if (Finished) return;
        if (!racing)
        {
            Log($"'{cp.name}' ignorado: la carrera aún no empezó (RaceManager.BeginRace no se ha llamado).");
            return;
        }
        if (!MovingForward(cp, stroller))
        {
            Log($"'{cp.name}' ignorado: cruzaste en sentido contrario. Revisa que la FLECHA AZUL (eje Z) de ese checkpoint apunte hacia donde corre la carrera.");
            return;
        }

        int i = cp.Index;

        if (i == next)
        {
            Log($"'{cp.name}' (índice {i}) correcto.");
            lastPassed = i;
            if (i == 0) CompleteLap();
            else
            {
                next = (i + 1) % checkpoints.Length;
                OnCheckpointReached?.Invoke(i, PassedThisLap);
            }
        }
        else if (i != lastPassed)
        {
            Log($"'{cp.name}' (índice {i}) fuera de orden: se esperaba el índice {next}.");
            OnMissedCheckpoint?.Invoke(checkpoints[next]);
        }
    }

    void CompleteLap()
    {
        LastLapTime = lapTimer;
        if (BestLapTime < 0f || lapTimer < BestLapTime) BestLapTime = lapTimer;
        int done = CurrentLap;

        OnCheckpointReached?.Invoke(0, CheckpointsPerLap);
        OnLapCompleted?.Invoke(done, lapTimer);

        if (done >= totalLaps)
        {
            if (FinishCondition == null || FinishCondition())
            {
                Finished = true;
                OnFinished?.Invoke();
                return;
            }

            // No se cumple la condición: la carrera sigue y hay que repetir la vuelta (la cuenta se queda en la última).
            Log("Meta final cruzada pero no se cumple la condición de victoria: otra vuelta.");
            next = 1;
            lapTimer = 0f;
            OnFinishDenied?.Invoke();
            return;
        }
        CurrentLap++;
        next = 1;
        lapTimer = 0f;
    }

    void Log(string message)
    {
        if (logDebug) Debug.Log("[Vueltas] " + message, this);
    }

    /// <summary>Resumen del estado para el panel de depuración.</summary>
    public string DebugSummary()
    {
        int ok = 0;
        foreach (Checkpoint c in checkpoints) if (c != null && c.IsInitialized) ok++;
        return $"racing={racing}  vuelta={CurrentLap}/{totalLaps}  siguiente={next}  ultimo={lastPassed}  checkpoints={checkpoints.Length} (conectados {ok})";
    }

    static bool MovingForward(Checkpoint cp, StrollerController stroller)
    {
        Rigidbody rb = stroller.GetComponent<Rigidbody>();
        Vector3 dir = rb != null && rb.linearVelocity.sqrMagnitude > 0.25f ? rb.linearVelocity : stroller.transform.forward; // Unity 2022: rb.velocity
        return Vector3.Dot(dir, cp.transform.forward) > 0f;
    }
}