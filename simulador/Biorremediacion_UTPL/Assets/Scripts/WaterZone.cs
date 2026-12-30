using System;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

// Valores de referencia y su fuente: documentacion/valores-referencia-sondas.md
[DisallowMultipleComponent]
public class WaterZone : MonoBehaviour
{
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

    [Header("Margen de variación de cada parámetro (±)")]
    [Tooltip("Variación máxima del pH por muestra (p. ej. 0.2 hace que un pH de 7.5 se lea entre 7.3 y 7.7).")]
    [FormerlySerializedAs("variationRange"), FormerlySerializedAs("rangoVariacion")]
    [SerializeField, Min(0f)] private float phVariation = 0.2f;

    [Tooltip("Variación máxima del oxígeno disuelto por muestra, en mg/L.")]
    [SerializeField, Min(0f)] private float dissolvedOxygenVariation = 0.3f;

    [Tooltip("Variación máxima de la conductividad por muestra, en µS/cm.")]
    [SerializeField, Min(0f)] private float conductivityVariation = 20f;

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

    public float Sample(ProbeType type)
    {
        float value = GetBaseValue(type) + Random.Range(-GetVariation(type), GetVariation(type));
        // Ninguna lectura puede ser negativa y el pH no sale de su escala.
        return type == ProbeType.Ph ? Mathf.Clamp(value, 0f, 14f) : Mathf.Max(0f, value);
    }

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
