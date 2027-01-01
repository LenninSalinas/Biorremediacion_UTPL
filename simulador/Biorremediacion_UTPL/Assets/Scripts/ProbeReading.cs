using System;
using System.Globalization;

// Magnitudes que pueden medir las sondas.
public enum Measurement
{
    Ph,
    DissolvedOxygen,
    OxygenSaturation,
    WaterTemperature,
    Conductivity
}

// Una lectura de una sonda. Los valores ya están redondeados a los decimales que se ven en la pantalla,
// para que el promedio de la libreta coincida con lo que leyó el estudiante.
public readonly struct ProbeReading
{
    // La sonda de oxígeno también puede dar el % de saturación y la temperatura del agua, como pide la propuesta.
    // Por ahora la práctica usa solo pH, oxígeno y conductividad. Para activar las otras dos, poner true.
    public static readonly bool IncludesSaturationAndTemperature = false;

    private static readonly Measurement[] PhValues = { Measurement.Ph };
    private static readonly Measurement[] ConductivityValues = { Measurement.Conductivity };
    private static readonly Measurement[] OxygenValues = IncludesSaturationAndTemperature
        ? new[] { Measurement.DissolvedOxygen, Measurement.OxygenSaturation, Measurement.WaterTemperature }
        : new[] { Measurement.DissolvedOxygen };

    public readonly ProbeType Type;
    private readonly float mainValue;
    private readonly float saturation;
    private readonly float temperature;

    // saturation y temperature solo se usan con la sonda de oxígeno.
    public ProbeReading(ProbeType type, float mainValue, float saturation = 0f, float temperature = 0f)
    {
        Type = type;
        this.mainValue = Round(GetMeasurements(type)[0], mainValue);
        this.saturation = Round(Measurement.OxygenSaturation, saturation);
        this.temperature = Round(Measurement.WaterTemperature, temperature);
    }

    public float this[Measurement measurement] => measurement switch
    {
        Measurement.OxygenSaturation => saturation,
        Measurement.WaterTemperature => temperature,
        _ => mainValue
    };

    public static Measurement[] GetMeasurements(ProbeType type) => type switch
    {
        ProbeType.Ph => PhValues,
        ProbeType.DissolvedOxygen => OxygenValues,
        ProbeType.Conductivity => ConductivityValues,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de sonda desconocido.")
    };

    public static float Round(Measurement measurement, float value) =>
        (float)Math.Round(value, GetDecimals(measurement), MidpointRounding.AwayFromZero);

    // El número sin unidad, con punto decimal.
    public static string Format(Measurement measurement, float value) =>
        value.ToString("F" + GetDecimals(measurement), CultureInfo.InvariantCulture);

    public static string GetUnit(Measurement measurement) => measurement switch
    {
        Measurement.DissolvedOxygen => "mg/L",
        Measurement.OxygenSaturation => "%",
        Measurement.WaterTemperature => "°C",
        Measurement.Conductivity => "µS/cm",
        _ => string.Empty
    };

    private static int GetDecimals(Measurement measurement) => measurement switch
    {
        Measurement.Ph => 2,
        Measurement.DissolvedOxygen => 2,
        Measurement.OxygenSaturation => 1,
        Measurement.WaterTemperature => 1,
        _ => 0
    };
}
