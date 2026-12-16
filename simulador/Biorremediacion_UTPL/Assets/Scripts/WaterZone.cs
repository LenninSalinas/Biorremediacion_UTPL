using System;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

[DisallowMultipleComponent]
public class WaterZone : MonoBehaviour
{
    [Header("Niveles base de este cuerpo de agua")]
    [Tooltip("7 = neutro, menos de 7 = ácido, más de 7 = alcalino.")]
    [FormerlySerializedAs("basePH")]
    [SerializeField] private float basePh = 7.5f;

    [Tooltip("Oxígeno disuelto en mg/L.")]
    [FormerlySerializedAs("baseO2")]
    [SerializeField, Min(0f)] private float baseDissolvedOxygen = 8.2f;

    [Tooltip("Conductividad eléctrica en µS/cm.")]
    [FormerlySerializedAs("baseConductividad")]
    [SerializeField, Min(0f)] private float baseConductivity = 300f;

    [Header("Realismo")]
    [Tooltip("Variación aleatoria máxima por muestra (p. ej. 0.1 hace que un pH de 7.5 se lea entre 7.4 y 7.6).")]
    [FormerlySerializedAs("rangoVariacion")]
    [SerializeField, Min(0f)] private float variationRange = 0.1f;

    public float Sample(ProbeType type) =>
        GetBaseValue(type) + Random.Range(-variationRange, variationRange);

    private float GetBaseValue(ProbeType type) => type switch
    {
        ProbeType.Ph => basePh,
        ProbeType.DissolvedOxygen => baseDissolvedOxygen,
        ProbeType.Conductivity => baseConductivity,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de sonda desconocido.")
    };
}