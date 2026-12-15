using System.Collections.Generic;
using UnityEngine;

// Marca un objeto en el minimapa y en el mapa grande. El minimapa añade uno automáticamente a cada
// WaterZone y a cada ToolZone; ponlo a mano en un objeto para cambiar su nombre o su color, o para marcar otros lugares.
[DisallowMultipleComponent]
public class MapMarker : MonoBehaviour
{
    public static readonly List<MapMarker> All = new List<MapMarker>();

    [Tooltip("Nombre que se muestra en el mapa. Si se deja vacío, se usa el nombre del objeto.")]
    [SerializeField] private string label;
    [SerializeField] private Color color = new Color(0.25f, 0.65f, 1f);
    [Tooltip("Mostrar el nombre también en el minimapa. En el mapa grande se muestra siempre.")]
    [SerializeField] private bool showLabelOnMinimap;

    public string Label => string.IsNullOrWhiteSpace(label) ? CleanName(gameObject.name) : label;
    public Color Color => color;
    public bool ShowLabelOnMinimap => showLabelOnMinimap;
    public Vector3 Position => transform.position;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    // Para los marcadores que crea el minimapa por código.
    public void Configure(string newLabel, Color newColor)
    {
        label = newLabel;
        color = newColor;
    }

    // "Lugar1_Lago" -> "Lago", "ToolsZone (2)" -> "ToolsZone".
    public static string CleanName(string objectName)
    {
        string name = objectName;

        if (name.StartsWith("Lugar"))
        {
            int underscore = name.IndexOf('_');
            if (underscore >= 0 && underscore < name.Length - 1) name = name.Substring(underscore + 1);
        }

        int copySuffix = name.IndexOf(" (");
        if (copySuffix > 0) name = name.Substring(0, copySuffix);

        return name.Replace('_', ' ').Trim();
    }
}
