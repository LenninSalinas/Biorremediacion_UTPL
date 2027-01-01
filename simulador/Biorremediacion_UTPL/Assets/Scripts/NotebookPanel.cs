using UnityEngine;
using UnityEngine.UIElements;

// Hoja de la libreta de campo que se ve al lado de la ficha de registro. Solo muestra datos: se llenan
// con la tecla de anotar mientras la sonda está en el agua (PlayerInteractor).
public class NotebookPanel : VisualElement
{
    private const string EmptyValue = "—";

    private static readonly Color PaperColor = new Color(1f, 0.97f, 0.84f);
    private static readonly Color HeaderColor = new Color(0.93f, 0.86f, 0.62f);
    private static readonly Color AverageColor = new Color(0.82f, 0.93f, 0.78f);
    private static readonly Color LineColor = new Color(0.55f, 0.48f, 0.3f);

    private readonly Label title;
    private readonly VisualElement table;

    public NotebookPanel()
    {
        name = "libreta-campo";
        style.width = 268;
        style.flexShrink = 0;
        style.marginLeft = 8;
        style.paddingTop = style.paddingBottom = 10;
        style.paddingLeft = style.paddingRight = 8;
        style.backgroundColor = PaperColor;
        style.borderTopLeftRadius = style.borderTopRightRadius = 6;
        style.borderBottomLeftRadius = style.borderBottomRightRadius = 6;

        title = CreateLabel(string.Empty, 14, FontStyle.Bold);
        title.style.marginBottom = 6;
        Add(title);

        table = new VisualElement();
        Add(table);

        Label note = CreateLabel("Pasa el promedio a la sección C de la ficha.", 11, FontStyle.Italic);
        note.style.marginTop = 6;
        Add(note);
    }

    public void Show(string zone)
    {
        title.text = $"Libreta de campo: {zone}";
        table.Clear();
        AddRow(HeaderColor, FontStyle.Bold, "Parámetro", "1.ª", "2.ª", "Promedio");

        AddMeasurement(zone, ProbeType.Ph, Measurement.Ph, "pH");
        AddMeasurement(zone, ProbeType.DissolvedOxygen, Measurement.DissolvedOxygen, "Oxígeno");
        AddMeasurement(zone, ProbeType.Conductivity, Measurement.Conductivity, "Conductividad");
        if (!ProbeReading.IncludesSaturationAndTemperature) return;

        AddMeasurement(zone, ProbeType.DissolvedOxygen, Measurement.OxygenSaturation, "Saturación");
        AddMeasurement(zone, ProbeType.DissolvedOxygen, Measurement.WaterTemperature, "Temp. del agua");
    }

    private void AddMeasurement(string zone, ProbeType type, Measurement measurement, string label)
    {
        string unit = ProbeReading.GetUnit(measurement);
        if (unit.Length > 0) label += $" ({unit})";

        string average = FieldNotebook.TryGetAverage(zone, type, measurement, out float value)
            ? ProbeReading.Format(measurement, value)
            : EmptyValue;

        AddRow(PaperColor, FontStyle.Normal, label,
               GetValue(zone, type, measurement, 0), GetValue(zone, type, measurement, 1), average);
    }

    private static string GetValue(string zone, ProbeType type, Measurement measurement, int index) =>
        FieldNotebook.TryGetReading(zone, type, index, out ProbeReading reading)
            ? ProbeReading.Format(measurement, reading[measurement])
            : EmptyValue;

    private void AddRow(Color background, FontStyle font, string label, string first, string second, string average)
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.backgroundColor = background;
        row.style.borderBottomWidth = 1;
        row.style.borderBottomColor = LineColor;

        row.Add(CreateCell(label, 92, font, TextAnchor.MiddleLeft));
        row.Add(CreateCell(first, 48, font, TextAnchor.MiddleCenter));
        row.Add(CreateCell(second, 48, font, TextAnchor.MiddleCenter));

        Label averageCell = CreateCell(average, 64, FontStyle.Bold, TextAnchor.MiddleCenter);
        averageCell.style.backgroundColor = AverageColor;
        row.Add(averageCell);
        table.Add(row);
    }

    private static Label CreateCell(string text, float width, FontStyle font, TextAnchor alignment)
    {
        Label cell = CreateLabel(text, 11, font);
        cell.style.width = width;
        cell.style.minHeight = 30;
        cell.style.flexShrink = 0;
        cell.style.unityTextAlign = alignment;
        return cell;
    }

    private static Label CreateLabel(string text, int size, FontStyle font)
    {
        var label = new Label(text);
        label.style.fontSize = size;
        label.style.color = Color.black;
        label.style.unityFontStyleAndWeight = font;
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.marginLeft = label.style.marginRight = 0;
        label.style.paddingLeft = label.style.paddingRight = 2;
        return label;
    }
}
