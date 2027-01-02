using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public class WaterProbe : MonoBehaviour
{
    [Header("Sonda")]
    [SerializeField] private ProbeType probeType;

    [Tooltip("Segundos entre lecturas mientras la sonda permanece en el agua.")]
    [SerializeField, Min(0.1f)] private float sampleInterval = 1f;

    [Header("Referencias")]
    [FormerlySerializedAs("pantallaMultiparametro")]
    [SerializeField] private MultiparameterScreen screen;

    // Todos los colliders de agua que toca la sonda: un conjunto, así una entrada repetida nunca cuenta dos veces.
    private readonly HashSet<Collider> waterColliders = new HashSet<Collider>();
    private readonly List<Collider> staleColliders = new List<Collider>();
    private WaterZone currentZone;
    private float timeUntilNextSample;

    public ProbeType Type => probeType;

    // Zona cuya agua toca ahora la sonda, o null si está fuera del agua.
    public WaterZone CurrentZone => currentZone;
    public ProbeReading LastReading { get; private set; }

    // true si la inmersión actual ya se anotó en la libreta. Sacar la sonda del agua lo pone en false.
    public bool IsRecorded { get; private set; }

    public void MarkRecorded() => IsRecorded = true;

    private void Awake()
    {
        if (screen == null)
            Debug.LogWarning($"{name}: no tiene asignada una MultiparameterScreen; sus lecturas no se mostrarán.", this);
    }

    private void OnDisable()
    {
        waterColliders.Clear();
        currentZone = null;
        ClearReading();
    }

    private void Update()
    {
        if (currentZone == null) return;

        RemoveStaleColliders();
        if (currentZone == null) return;

        // Time.deltaTime es 0 mientras el juego está en pausa (timeScale = 0), así que las lecturas también se pausan.
        timeUntilNextSample -= Time.deltaTime;
        if (timeUntilNextSample <= 0f) TakeSample();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out WaterZone zone)) return;

        waterColliders.Add(other);
        currentZone = zone;
        TakeSample();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!waterColliders.Remove(other)) return;
        RefreshCurrentZone();
    }

    private void TakeSample()
    {
        timeUntilNextSample = sampleInterval;
        LastReading = currentZone.Sample(probeType);
        if (screen != null) screen.ShowReading(LastReading);
    }

    private void ClearReading()
    {
        IsRecorded = false;
        if (screen != null) screen.ClearReading(probeType);
    }

    // Un collider que se destruye o desactiva con la sonda dentro nunca envía OnTriggerExit.
    private void RemoveStaleColliders()
    {
        staleColliders.Clear();
        foreach (Collider col in waterColliders)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
                staleColliders.Add(col);
        }
        if (staleColliders.Count == 0) return;

        foreach (Collider col in staleColliders) waterColliders.Remove(col);
        RefreshCurrentZone();
    }

    private void RefreshCurrentZone()
    {
        currentZone = null;
        foreach (Collider col in waterColliders)
        {
            if (col != null && col.TryGetComponent(out WaterZone zone))
            {
                currentZone = zone;
                break;
            }
        }

        if (currentZone == null) ClearReading();
    }
}
