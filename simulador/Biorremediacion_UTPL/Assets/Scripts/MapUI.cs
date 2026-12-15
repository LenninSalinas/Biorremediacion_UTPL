using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Piezas de interfaz compartidas por el minimapa y la flecha guía. Los sprites se generan por código,
// así no hace falta importar imágenes ni asignarlas en el Inspector.
public static class MapUI
{
    private const int SpriteSize = 64;
    private const float SpriteBorder = 5f;
    private static readonly Color OutlineColor = new Color(0.05f, 0.05f, 0.05f, 1f);

    private static Sprite circle;
    private static Sprite arrow;

    // Círculo blanco con borde oscuro; se tiñe con Image.color.
    public static Sprite Circle => circle != null ? circle : (circle = CreateCircle());

    // Punta de flecha que apunta hacia arriba (como el icono del jugador de JourneyMap); se tiñe con Image.color.
    public static Sprite Arrow => arrow != null ? arrow : (arrow = CreateArrow());

    // ───────────────────────── Creación de interfaz ─────────────────────────

    // Canvas propio en modo Overlay, escalado para una pantalla de referencia de 1920x1080.
    public static Canvas CreateCanvas(string name, Transform parent, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(parent, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;   // los tamaños se piensan para 1080 px de alto
        return canvas;
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static Image CreateImage(string name, Transform parent, Color color, Sprite sprite = null)
    {
        var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI CreateText(string name, Transform parent, float fontSize, TextAlignmentOptions alignment)
    {
        var text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.outlineWidth = 0.2f;
        text.outlineColor = Color.black;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    // Hace que el rect ocupe todo su padre, dejando un margen opcional.
    public static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    // Coloca el rect con ancla y pivote en el mismo punto relativo del padre (p. ej. (1, 0) = esquina inferior derecha).
    public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static string ToHex(Color color) => ColorUtility.ToHtmlStringRGB(color);

    // ───────────────────────── Sprites generados ─────────────────────────

    private static Sprite CreateCircle()
    {
        Vector2 center = new Vector2(SpriteSize * 0.5f, SpriteSize * 0.5f);
        float radius = SpriteSize * 0.5f - 1f;
        return CreateSprite("MapCircle", p => Shade(radius - Vector2.Distance(p, center)));
    }

    private static Sprite CreateArrow()
    {
        Vector2[] shape =
        {
            new Vector2(0.50f, 0.96f) * SpriteSize,   // punta
            new Vector2(0.90f, 0.06f) * SpriteSize,
            new Vector2(0.50f, 0.28f) * SpriteSize,   // muesca de la cola
            new Vector2(0.10f, 0.06f) * SpriteSize
        };
        return CreateSprite("MapArrow", p =>
        {
            float distance = DistanceToEdges(p, shape);
            return Shade(IsInside(p, shape) ? distance : -distance);
        });
    }

    // insideDistance: distancia al contorno, positiva dentro de la figura y negativa fuera.
    // Blanco en el interior, borde oscuro en el contorno y suavizado de 1 px hacia fuera.
    private static Color Shade(float insideDistance)
    {
        if (insideDistance <= -1f) return Color.clear;
        if (insideDistance < 0f)
        {
            Color edge = OutlineColor;
            edge.a = 1f + insideDistance;
            return edge;
        }
        return Color.Lerp(OutlineColor, Color.white, Mathf.Clamp01(insideDistance - SpriteBorder));
    }

    private static Sprite CreateSprite(string name, Func<Vector2, Color> colorAt)
    {
        var texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        var pixels = new Color[SpriteSize * SpriteSize];
        for (int y = 0; y < SpriteSize; y++)
        {
            for (int x = 0; x < SpriteSize; x++)
            {
                pixels[y * SpriteSize + x] = colorAt(new Vector2(x + 0.5f, y + 0.5f));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);

        return Sprite.Create(texture, new Rect(0f, 0f, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f), 100f);
    }

    private static bool IsInside(Vector2 point, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];
            if ((a.y > point.y) != (b.y > point.y)
                && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private static float DistanceToEdges(Vector2 point, Vector2[] polygon)
    {
        float best = float.MaxValue;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            Vector2 a = polygon[j];
            Vector2 ab = polygon[i] - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
            best = Mathf.Min(best, Vector2.Distance(point, a + ab * t));
        }
        return best;
    }
}
