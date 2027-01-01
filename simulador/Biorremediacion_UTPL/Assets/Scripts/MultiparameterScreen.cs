using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public class MultiparameterScreen : MonoBehaviour
{
    private const string EmptyValue = "--";
    private const float LeftMargin = 70f;

    [Header("Interfaz")]
    [FormerlySerializedAs("textoPH")]
    [SerializeField] private TextMeshProUGUI phText;
    [FormerlySerializedAs("textoO2")]
    [SerializeField] private TextMeshProUGUI dissolvedOxygenText;
    [FormerlySerializedAs("textoCond")]
    [SerializeField] private TextMeshProUGUI conductivityText;

    [Tooltip("% de saturación de oxígeno. Si se deja vacío, se crea debajo de los demás.")]
    [SerializeField] private TextMeshProUGUI saturationText;
    [Tooltip("Temperatura del agua. Si se deja vacío, se crea debajo de los demás.")]
    [SerializeField] private TextMeshProUGUI temperatureText;

    private void Awake()
    {
        if (ProbeReading.IncludesSaturationAndTemperature)
        {
            if (saturationText == null) saturationText = CreateLine("Texto_Saturacion", 1);
            if (temperatureText == null) temperatureText = CreateLine("Texto_Temp", 2);
        }
        foreach (Measurement measurement in (Measurement[])Enum.GetValues(typeof(Measurement)))
            KeepInOneLine(GetLine(measurement));
        ClearAll();
    }

    public void ShowReading(ProbeReading reading)
    {
        foreach (Measurement measurement in ProbeReading.GetMeasurements(reading.Type))
            SetValue(measurement, GetText(measurement, reading[measurement]));
    }

    public void ClearReading(ProbeType type)
    {
        foreach (Measurement measurement in ProbeReading.GetMeasurements(type)) SetValue(measurement, EmptyValue);
    }

    public void ClearAll()
    {
        foreach (ProbeType type in (ProbeType[])Enum.GetValues(typeof(ProbeType)))
            ClearReading(type);
    }

    private void SetValue(Measurement measurement, string value)
    {
        TextMeshProUGUI target = GetLine(measurement);
        if (target != null) target.text = $"{GetLabel(measurement)}: {value}";
    }

    // Alineadas a la izquierda y sin partirse: a la derecha de la pantalla hay sitio para la unidad.
    private static void KeepInOneLine(TextMeshProUGUI line)
    {
        if (line == null) return;
        line.textWrappingMode = TextWrappingModes.NoWrap;
        line.alignment = TextAlignmentOptions.MidlineLeft;
        line.margin = new Vector4(LeftMargin, 0f, 0f, 0f);
    }

    // Copia la última línea y la coloca más abajo, con la misma separación que tienen las demás.
    private TextMeshProUGUI CreateLine(string lineName, int position)
    {
        if (dissolvedOxygenText == null || conductivityText == null) return null;

        TextMeshProUGUI line = Instantiate(conductivityText, conductivityText.transform.parent);
        line.name = lineName;
        Vector2 last = conductivityText.rectTransform.anchoredPosition;
        Vector2 step = last - dissolvedOxygenText.rectTransform.anchoredPosition;
        line.rectTransform.anchoredPosition = last + step * position;
        return line;
    }

    private TextMeshProUGUI GetLine(Measurement measurement) => measurement switch
    {
        Measurement.Ph => phText,
        Measurement.DissolvedOxygen => dissolvedOxygenText,
        Measurement.Conductivity => conductivityText,
        Measurement.OxygenSaturation => saturationText,
        Measurement.WaterTemperature => temperatureText,
        _ => null
    };

    private static string GetLabel(Measurement measurement) => measurement switch
    {
        Measurement.Ph => "pH",
        Measurement.DissolvedOxygen => "O2",
        Measurement.Conductivity => "Cond",
        Measurement.OxygenSaturation => "Sat",
        Measurement.WaterTemperature => "Temp",
        _ => measurement.ToString()
    };

    private static string GetText(Measurement measurement, float value) =>
        $"{ProbeReading.Format(measurement, value)} {ProbeReading.GetUnit(measurement)}".TrimEnd();
}
