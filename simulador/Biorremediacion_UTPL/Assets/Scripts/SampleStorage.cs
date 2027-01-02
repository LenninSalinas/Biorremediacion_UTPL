using System;
using System.Collections.Generic;
using UnityEngine;


// Datos de una muestra: lo que se escribió en la etiqueta de la botella.
public class SampleRecord
{

    public readonly string Code;
    public readonly string Zone;
    public readonly DateTime LabeledAt;

    public SampleRecord(string code, string zone, DateTime labeledAt)
    {
        Code = code;
        Zone = zone;
        LabeledAt = labeledAt;
    }
}

// Muestras guardadas en la hielera. Son datos, no objetos de la escena: así no se pierden al cambiar de
// escena y todas las hieleras del muestreo comparten el mismo contenido.
public static class SampleStorage
{
    public const int SamplesPerZone = 2;
    private static readonly List<SampleRecord> samples = new List<SampleRecord>();

    public static event Action Changed;

    public static IReadOnlyList<SampleRecord> Samples => samples;
    public static int Count => samples.Count;

    // La hielera ya se dejó sobre un mesón del laboratorio, en esta posición.
    public static bool IsDelivered { get; private set; }
    public static Vector3 DeliveredPosition { get; private set; }
    public static Quaternion DeliveredRotation { get; private set; }

    // Por si el editor tiene desactivada la recarga de dominio al entrar en Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Changed = null;
        Clear();
    }

    public static int CountFrom(string zone) => samples.FindAll(sample => sample.Zone == zone).Count;
    public static bool IsZoneFull(string zone) => CountFrom(zone) >= SamplesPerZone;

    // Una muestra por zona. Devuelve false si ya había una de esa zona.
    public static bool Add(SampleRecord sample)
    {
        if (sample == null || IsZoneFull(sample.Zone)) return false;

        samples.Add(sample);
        IsDelivered = false;   // hay una muestra nueva que llevar al laboratorio
        Changed?.Invoke();
        return true;
    }

    public static void MarkDelivered(Vector3 position, Quaternion rotation)
    {
        DeliveredPosition = position;
        DeliveredRotation = rotation;
        IsDelivered = true;
        Changed?.Invoke();
    }

    // Al empezar una partida nueva.
    public static void Clear()
    {
        samples.Clear();
        IsDelivered = false;
        Changed?.Invoke();
    }
}
