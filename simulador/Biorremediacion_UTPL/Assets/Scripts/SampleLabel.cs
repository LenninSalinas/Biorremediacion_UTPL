using System;
using TMPro;
using UnityEngine;

// Etiqueta de una botella: código, zona, fecha y hora. BottleFill la añade sola a cada botella.
[DisallowMultipleComponent]
public class SampleLabel : MonoBehaviour
{
    // Tamaño de las letras y separación del texto flotante, respecto a la altura de la botella.
    private const float LetterSize = 0.12f;
    private const float Gap = 0.05f;

    [Tooltip("Opcional: texto 3D (TextMeshPro) pegado a la botella. Si se deja vacío, el texto flota encima de ella.")]
    [SerializeField] private TMP_Text labelText;

    private Renderer[] bottleRenderers;
    private bool isFloating;

    public WaterZone Zone { get; private set; }
    public SampleRecord Record { get; private set; }
    public bool HasLabel => Record != null;

    private void Awake() => bottleRenderers = GetComponentsInChildren<Renderer>();

    // La primera vez elige la zona más cercana; cada vez que se repite, pasa a la siguiente.
    public void LabelNextZone()
    {
        WaterZone[] zones = FindObjectsByType<WaterZone>(FindObjectsSortMode.None);
        if (zones.Length == 0) return;

        Vector3 position = transform.position;
        if (HasLabel)
        {
            // Orden fijo por nombre, para que al repetir se recorran todas.
            Array.Sort(zones, (a, b) => string.CompareOrdinal(a.name, b.name));
            Zone = zones[(Array.IndexOf(zones, Zone) + 1) % zones.Length];
        }
        else
        {
            Array.Sort(zones, (a, b) => a.SqrDistanceTo(position).CompareTo(b.SqrDistanceTo(position)));
            Zone = zones[0];
        }

        string code = $"{Zone.ShortCode}-{SampleStorage.Count + 1:00}";
        Record = new SampleRecord(code, Zone.DisplayName, DateTime.Now);
        ShowText();
    }

    private void ShowText()
    {
        if (labelText == null)
        {
            labelText = CreateFloatingText();
            isFloating = true;
        }
        labelText.text = $"<b>{Record.Code}</b>\n{Record.Zone}\n{Record.LabeledAt:dd/MM/yyyy HH:mm}";
    }

    private void LateUpdate()
    {
        if (!isFloating) return;

        Camera view = Camera.main;
        if (view == null) return;

        Bounds bounds = GetBottleBounds();
        labelText.transform.SetPositionAndRotation(
            bounds.center + Vector3.up * (bounds.extents.y + bounds.size.y * Gap),
            view.transform.rotation);
    }

    private TMP_Text CreateFloatingText()
    {
        var go = new GameObject("Etiqueta") { layer = gameObject.layer };
        var text = go.AddComponent<TextMeshPro>();
        text.fontSize = 1f;   // en un texto 3D, una letra de tamaño 1 mide 0,1 unidades
        text.alignment = TextAlignmentOptions.Bottom;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.outlineWidth = 0.2f;
        text.outlineColor = Color.black;
        text.rectTransform.pivot = new Vector2(0.5f, 0f);
        text.rectTransform.sizeDelta = new Vector2(2f, 0.5f);

        // Se escala antes de hacerlo hijo para que la escala de la botella no lo deforme.
        go.transform.localScale = Vector3.one * (GetBottleBounds().size.y * LetterSize * 10f);
        go.transform.SetParent(transform, true);
        return text;
    }

    private Bounds GetBottleBounds()
    {
        var bounds = new Bounds(transform.position, Vector3.zero);
        bool found = false;
        foreach (Renderer part in bottleRenderers)
        {
            if (part == null || !part.enabled || !part.gameObject.activeInHierarchy) continue;
            if (found) bounds.Encapsulate(part.bounds);
            else bounds = part.bounds;
            found = true;
        }
        return bounds;
    }
}
