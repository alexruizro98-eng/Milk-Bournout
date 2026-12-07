using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// El reloj de la carrera y su objetivo: completa las vueltas antes de que se acabe el tiempo.
/// Cada punto de control cruzado SUMA tiempo (como en los arcades de carreras), así el reloj no es una condena
/// sino un ritmo que hay que mantener. Si llega a cero: derrota. Si completas las vueltas: victoria.
/// Ponlo en un objeto vacío "RaceManager".
/// </summary>
public class RaceManager : MonoBehaviour
{
    public enum State { Waiting, Racing, Finished, TimeUp }

    [SerializeField] LapTracker laps;
    [SerializeField] GameOverManager gameOver;

    [Header("Tiempo")]
    [Tooltip("Tiempo inicial (s). 300 = 5:00.")]
    [SerializeField] float timeLimit = 300f;
    [Tooltip("Segundos que suma cada punto de control intermedio. 0 = desactivado.")]
    [SerializeField] float checkpointBonus = 10f;
    [Tooltip("Segundos extra al completar una vuelta (sin contar la última). 0 = desactivado.")]
    [SerializeField] float lapBonus = 15f;

    [Header("Victoria")]
    [Tooltip("Para ganar hay que cruzar la meta de la última vuelta con TODOS los bebés a bordo.")]
    [SerializeField] bool requireAllBabies = true;
    [SerializeField] StrollerPassengers passengers;
    [Tooltip("Bebés que hay que llevar. 0 = todos los bebés que hay en la escena al empezar.")]
    [SerializeField] int requiredBabies = 0;

    public enum StartMode { WhenCountdownEnds, Auto, WhenPlayerMoves, Manual }

    [Header("Inicio")]
    [Tooltip("WhenCountdownEnds: arranca cuando termina la cuenta 3-2-1 (CountdownManager).\n" +
             "Auto: arranca solo al empezar la escena.\n" +
             "WhenPlayerMoves: arranca cuando la carriola empieza a moverse (sirve con cualquier cuenta 3-2-1).\n" +
             "Manual: no arranca hasta que otro script llame a BeginRace().")]
    [SerializeField] StartMode startMode = StartMode.WhenCountdownEnds;
    [Tooltip("Para WhenCountdownEnds. Si lo dejas vacío se busca en la escena.")]
    [SerializeField] CountdownManager countdown;
    [SerializeField] float autoStartDelay = 0.5f;
    [Tooltip("Para WhenPlayerMoves. Si lo dejas vacío se busca la carriola en la escena.")]
    [SerializeField] StrollerController stroller;
    [Tooltip("Velocidad (m/s) a partir de la cual cuenta como 'se movió'.")]
    [SerializeField] float moveSpeed = 1f;

    [Header("Depuración")]
    [Tooltip("Panel en pantalla con el estado de la carrera y las vueltas. Desmárcalo cuando todo funcione.")]
    [SerializeField] bool showDebug = true;

    public State Current { get; private set; } = State.Waiting;

    /// <summary>Bebés que hay que llevar a bordo al cruzar la meta final.</summary>
    public int RequiredBabies { get; private set; }
    public int BabiesAboard => passengers != null ? passengers.Count : 0;
    public int MissingBabies => Mathf.Max(0, RequiredBabies - BabiesAboard);
    public bool HasAllBabies => !requireAllBabies || (passengers != null && BabiesAboard >= RequiredBabies);

    /// <summary>La meta final se cruzó sin todos los bebés. Parámetro: cuántos faltaban.</summary>
    public event Action<int> OnNeedBabies;
    /// <summary>Tiempo que queda.</summary>
    public float Remaining { get; private set; }
    /// <summary>Tiempo transcurrido desde que empezó la carrera.</summary>
    public float Elapsed { get; private set; }

    public event Action OnRaceStarted;
    /// <summary>Segundos añadidos al reloj.</summary>
    public event Action<float> OnTimeBonus;
    public event Action OnFinished;
    public event Action OnTimeUp;

    void Awake()
    {
        if (timeLimit <= 0f)
        {
            Debug.LogWarning($"{name}: 'Time Limit' valía {timeLimit}; lo puse en 300 s (5:00).", this);
            timeLimit = 300f;
        }
        Remaining = timeLimit;
        if (startMode == StartMode.WhenCountdownEnds && countdown == null)
            countdown = FindFirstObjectByType<CountdownManager>();
    }

    void OnEnable()
    {
        if (countdown != null) countdown.OnCountdownFinished += HandleCountdownFinished;
        if (laps == null) return;
        laps.OnCheckpointReached += HandleCheckpoint;
        laps.OnLapCompleted += HandleLap;
        laps.OnFinished += HandleFinished;
        laps.OnFinishDenied += HandleDenied;
        laps.FinishCondition = () => HasAllBabies;
    }

    void OnDisable()
    {
        if (countdown != null) countdown.OnCountdownFinished -= HandleCountdownFinished;
        if (laps == null) return;
        laps.OnCheckpointReached -= HandleCheckpoint;
        laps.OnLapCompleted -= HandleLap;
        laps.OnFinished -= HandleFinished;
        laps.OnFinishDenied -= HandleDenied;
        laps.FinishCondition = null;
    }

    void Start()
    {
        if (laps == null) Debug.LogWarning($"{name}: asigna el LapTracker en RaceManager.", this);
        if (gameOver == null) Debug.LogWarning($"{name}: asigna el GameOverManager en RaceManager (si no, no habrá derrota ni victoria).", this);

        SetupBabyGoal();

        switch (startMode)
        {
            case StartMode.WhenCountdownEnds:
                if (countdown == null)
                {
                    Debug.LogWarning($"{name}: no encontré el CountdownManager; arrancaré cuando la carriola se mueva.", this);
                    startMode = StartMode.WhenPlayerMoves;
                    goto case StartMode.WhenPlayerMoves;
                }
                if (!countdown.CountdownActivo) BeginRace(); // la cuenta ya había terminado
                break;
            case StartMode.Auto:
                StartCoroutine(AutoStart());
                break;
            case StartMode.WhenPlayerMoves:
                if (stroller == null) stroller = FindFirstObjectByType<StrollerController>();
                if (stroller == null) Debug.LogWarning($"{name}: modo WhenPlayerMoves pero no encontré la carriola. Arrástrala al campo 'Stroller'.", this);
                break;
            case StartMode.Manual:
                Debug.Log("[Carrera] Modo Manual: el reloj no corre hasta que algo llame a RaceManager.BeginRace().", this);
                break;
        }
    }

    void SetupBabyGoal()
    {
        if (!requireAllBabies) return;

        if (passengers == null) passengers = FindFirstObjectByType<StrollerPassengers>();
        if (passengers == null)
        {
            Debug.LogWarning($"{name}: 'Require All Babies' está activo pero no encontré el StrollerPassengers: no se podrá ganar. Arrástralo al campo 'Passengers'.", this);
            return;
        }

        RequiredBabies = requiredBabies > 0 ? requiredBabies : Baby.All.Count;
        if (RequiredBabies > passengers.Capacity)
        {
            Debug.LogWarning($"{name}: se exigen {RequiredBabies} bebés pero la carriola solo tiene {passengers.Capacity} asientos. Exigiré {passengers.Capacity}. Agrega asientos o baja 'Required Babies'.", this);
            RequiredBabies = passengers.Capacity;
        }
        if (RequiredBabies == 0)
            Debug.LogWarning($"{name}: no hay bebés en la escena, así que no se exige ninguno.", this);
        Debug.Log($"[Carrera] Para ganar: cruzar la meta final con {RequiredBabies} bebé(s) a bordo.", this);
    }

    void HandleDenied()
    {
        if (lapBonus > 0f) AddTime(lapBonus);
        OnNeedBabies?.Invoke(MissingBabies);
    }

    void HandleCountdownFinished()
    {
        if (startMode == StartMode.WhenCountdownEnds) BeginRace();
    }

    IEnumerator AutoStart()
    {
        // Tiempo real: así arranca aunque otro script haya dejado Time.timeScale en 0 (cuenta 3-2-1).
        yield return new WaitForSecondsRealtime(autoStartDelay);
        BeginRace();
    }

    public void BeginRace()
    {
        if (Current != State.Waiting) return;
        Current = State.Racing;
        Debug.Log($"[Carrera] ¡Empezó! Tiempo: {Remaining:0} s", this);
        if (laps != null) laps.BeginRace();
        OnRaceStarted?.Invoke();
    }

    void Update()
    {
        if (Current == State.Waiting && startMode == StartMode.WhenPlayerMoves && stroller != null
            && Mathf.Abs(stroller.ForwardSpeed) > moveSpeed)
        {
            BeginRace();
        }

        if (Current != State.Racing) return;

        Elapsed += Time.deltaTime;
        Remaining -= Time.deltaTime;

        if (Remaining <= 0f)
        {
            Remaining = 0f;
            Current = State.TimeUp;
            OnTimeUp?.Invoke();
            if (gameOver != null) gameOver.Defeat();
        }
    }

    void HandleCheckpoint(int index, int passed)
    {
        // La meta (0) cuenta como vuelta, no como punto intermedio.
        if (index != 0 && checkpointBonus > 0f) AddTime(checkpointBonus);
    }

    void HandleLap(int lap, float time)
    {
        if (lap < laps.TotalLaps && lapBonus > 0f) AddTime(lapBonus);
    }

    void HandleFinished()
    {
        if (Current != State.Racing) return;
        Current = State.Finished;
        OnFinished?.Invoke();
        if (gameOver != null) gameOver.Finish();
    }

    /// <summary>Suma segundos al reloj (solo mientras la carrera está en marcha).</summary>
    public void AddTime(float seconds)
    {
        if (Current != State.Racing || seconds <= 0f) return;
        Remaining += seconds;
        OnTimeBonus?.Invoke(seconds);
    }

    /// <summary>Resta segundos al reloj (penalización). Si llega a cero, derrota en el siguiente frame.</summary>
    public void RemoveTime(float seconds)
    {
        if (Current != State.Racing || seconds <= 0f) return;
        Remaining = Mathf.Max(0f, Remaining - seconds);
        OnTimeBonus?.Invoke(-seconds); // negativo = penalización
    }

    void OnGUI()
    {
        if (!showDebug) return;
        string cd = countdown == null ? "no encontrado" : (countdown.CountdownActivo ? "contando (3-2-1)" : "terminó");
        string text = $"CARRERA: {Current}   modo={startMode}   restante={Remaining:0.0}s   transcurrido={Elapsed:0.0}s   timeScale={Time.timeScale}\n" +
                      $"CUENTA 3-2-1: {cd}\n" +
                      (laps != null ? "VUELTAS: " + laps.DebugSummary() : "VUELTAS: (sin LapTracker asignado)");
        GUI.Box(new Rect(10, 10, 860, 68), text);
    }
}