using System;
using System.Collections.Generic;
using UnityEngine;

public enum NotebookResult
{
    Recorded,        // lectura anotada
    SameImmersion,   // esta inmersión ya se anotó: hay que sacar la sonda y volver a sumergirla
    Complete         // la zona ya tiene todas las lecturas de esta sonda
}

// Libreta de campo: lecturas de cada sonda en cada zona. La propuesta pide medir por duplicado.
// Son datos, no objetos de la escena, así que se conservan al ir al laboratorio.
public static class FieldNotebook
{
    public const int ReadingsPerProbe = 2;

    private static readonly Dictionary<(string zone, ProbeType type), List<ProbeReading>> readings =
        new Dictionary<(string, ProbeType), List<ProbeReading>>();

    public static event Action Changed;

    // Por si el editor tiene desactivada la recarga de dominio al entrar en Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Changed = null;
        Clear();
    }

    public static int CountReadings(string zone, ProbeType type) =>
        readings.TryGetValue((zone, type), out List<ProbeReading> list) ? list.Count : 0;

    public static bool IsComplete(string zone, ProbeType type) => CountReadings(zone, type) >= ReadingsPerProbe;

    // Anota lo que mide la sonda ahora mismo. Cada inmersión cuenta como una sola lectura.
    public static NotebookResult Record(WaterProbe probe)
    {
        string zone = probe.CurrentZone.DisplayName;
        if (IsComplete(zone, probe.Type)) return NotebookResult.Complete;
        if (probe.IsRecorded) return NotebookResult.SameImmersion;

        if (!readings.TryGetValue((zone, probe.Type), out List<ProbeReading> list))
            readings[(zone, probe.Type)] = list = new List<ProbeReading>();

        list.Add(probe.LastReading);
        probe.MarkRecorded();
        Changed?.Invoke();
        return NotebookResult.Recorded;
    }

    // index empieza en 0. Devuelve false si esa lectura todavía no se ha tomado.
    public static bool TryGetReading(string zone, ProbeType type, int index, out ProbeReading reading)
    {
        reading = default;
        if (index >= CountReadings(zone, type)) return false;

        reading = readings[(zone, type)][index];
        return true;
    }

    // El promedio solo existe cuando están todas las lecturas.
    public static bool TryGetAverage(string zone, ProbeType type, Measurement measurement, out float average)
    {
        average = 0f;
        if (!IsComplete(zone, type)) return false;

        foreach (ProbeReading reading in readings[(zone, type)]) average += reading[measurement];
        average = ProbeReading.Round(measurement, average / ReadingsPerProbe);
        return true;
    }

    // Al empezar una partida nueva.
    public static void Clear()
    {
        readings.Clear();
        Changed?.Invoke();
    }
}
