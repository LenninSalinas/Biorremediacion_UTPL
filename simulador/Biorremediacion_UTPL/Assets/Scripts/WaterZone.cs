using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

// Valores de referencia y su fuente: documentacion/valores-referencia-sondas.md
[DisallowMultipleComponent]
public class WaterZone : MonoBehaviour
{
    public static readonly List<WaterZone> All = new List<WaterZone>();

    // Metros sobre la superficie en los que la botella todavía toma agua: se lleva a la altura de las manos.
    private const float ReachAboveSurface = 1.3f;

    [Header("Niveles base de este cuerpo de agua")]
    [Tooltip("7 = neutro, menos de 7 = ácido, más de 7 = alcalino.")]
    [FormerlySerializedAs("basePH")]
    [SerializeField, Range(0f, 14f)] private float basePh = 7.5f;

    [Tooltip("Oxígeno disuelto en mg/L.")]
    [FormerlySerializedAs("baseO2")]
    [SerializeField, Min(0f)] private float baseDissolvedOxygen = 7.5f;

    [Tooltip("Conductividad eléctrica en µS/cm.")]
    [FormerlySerializedAs("baseConductividad")]
    [SerializeField, Min(0f)] private float baseConductivity = 250f;

    [Tooltip("Temperatura del agua en °C. La mide la sonda de oxígeno.")]
    [SerializeField, Range(0f, 40f)] private float baseTemperature = 15f;

    [Tooltip("Metros sobre el nivel del mar. Con la temperatura, determina el % de saturación de oxígeno.")]
    [SerializeField, Min(0f)] private float altitude = 2060f;

    [Header("Margen de variación de cada parámetro (±)")]
    [Tooltip("Variación máxima del pH por muestra (p. ej. 0.2 hace que un pH de 7.5 se lea entre 7.3 y 7.7).")]
    [FormerlySerializedAs("variationRange"), FormerlySerializedAs("rangoVariacion")]
    [SerializeField, Min(0f)] private float phVariation = 0.2f;

    [Tooltip("Variación máxima del oxígeno disuelto por muestra, en mg/L.")]
    [SerializeField, Min(0f)] private float dissolvedOxygenVariation = 0.3f;

    [Tooltip("Variación máxima de la conductividad por muestra, en µS/cm.")]
    [SerializeField, Min(0f)] private float conductivityVariation = 20f;

    [Tooltip("Variación máxima de la temperatura por muestra, en °C.")]
    [SerializeField, Min(0f)] private float temperatureVariation = 0.3f;

    // Mismo nombre que en el mapa: el del MapMarker si tiene uno, o el del objeto ("Lugar1_Lago" -> "Lago").
    public string DisplayName => TryGetComponent(out MapMarker marker) ? marker.Label : MapMarker.CleanName(name);

    // Tres primeras letras, para el código de la muestra: "Lago" -> "LAG".
    public string ShortCode
    {
        get
        {
            string zoneName = DisplayName.Replace(" ", "").ToUpperInvariant();
            return zoneName.Length > 3 ? zoneName.Substring(0, 3) : zoneName;
        }
    }

    // Cuenta también las desactivadas, porque el muestreo se oculta mientras se está en el laboratorio.
    public static int CountAll() =>
        FindObjectsByType<WaterZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

    public float SqrDistanceTo(Vector3 point) =>
        TryGetComponent(out Collider area) ? area.bounds.SqrDistance(point) : (transform.position - point).sqrMagnitude;

    private MeshFilter water;   // bloque de agua que se ve en la escena
    private int groundMask;

    private void Awake()
    {
        water = GetComponentInChildren<MeshFilter>();
        groundMask = ~LayerMask.GetMask("Player", "Ignore Raycast", "Water");
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    // true si el punto está dentro del agua que se ve, o justo encima de ella sin tierra ni una mesa en medio.
    public bool HasWaterAt(Vector3 point)
    {
        if (water == null) return false;

        Bounds block = water.sharedMesh.bounds;
        Transform blockTransform = water.transform;
        var top = new Vector3(block.center.x, block.max.y, block.center.z);
        var surface = new Plane(blockTransform.up, blockTransform.TransformPoint(top));
        surface.Raycast(new Ray(point, Vector3.down), out float height);   // negativo si está bajo la superficie

        Vector3 onSurface = blockTransform.InverseTransformPoint(point + Vector3.down * height);
        if (Mathf.Abs(onSurface.x - block.center.x) > block.extents.x) return false;
        if (Mathf.Abs(onSurface.z - block.center.z) > block.extents.z) return false;

        if (height <= 0f) return blockTransform.InverseTransformPoint(point).y >= block.min.y;
        return height <= ReachAboveSurface
            && !Physics.Raycast(point, Vector3.down, height, groundMask, QueryTriggerInteraction.Ignore);
    }

    public ProbeReading Sample(ProbeType type)
    {
        // Ninguna lectura puede ser negativa y el pH no sale de su escala.
        float value = Mathf.Max(0f, Vary(GetBaseValue(type), GetVariation(type)));
        if (type == ProbeType.Ph) value = Mathf.Min(value, 14f);
        if (type != ProbeType.DissolvedOxygen) return new ProbeReading(type, value);

        float temperature = Mathf.Max(0f, Vary(baseTemperature, temperatureVariation));
        return new ProbeReading(type, value, OxygenSolubility.GetPercent(value, temperature, altitude), temperature);
    }

    private static float Vary(float value, float variation) => value + Random.Range(-variation, variation);

    private float GetBaseValue(ProbeType type) => type switch
    {
        ProbeType.Ph => basePh,
        ProbeType.DissolvedOxygen => baseDissolvedOxygen,
        ProbeType.Conductivity => baseConductivity,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de sonda desconocido.")
    };

    private float GetVariation(ProbeType type) => type switch
    {
        ProbeType.Ph => phVariation,
        ProbeType.DissolvedOxygen => dissolvedOxygenVariation,
        ProbeType.Conductivity => conductivityVariation,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de sonda desconocido.")
    };
}
