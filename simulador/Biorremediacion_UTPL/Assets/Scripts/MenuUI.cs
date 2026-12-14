using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Piezas de interfaz que se crean por código para el menú principal (pantalla de carga y créditos).
// Así no hace falta montar estos paneles a mano en la escena.
public static class MenuUI
{
    // Canvas propio en modo Overlay, escalado para una pantalla de referencia de 1920x1080.
    public static Canvas CreateCanvas(string name, int sortingOrder, bool receivesClicks)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        if (receivesClicks) go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static Image CreateImage(string name, Transform parent, Color color, bool blocksClicks = false)
    {
        var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = blocksClicks;
        return image;
    }

    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize,
                                             TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
    {
        var label = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    public static Button CreateButton(string name, Transform parent, string text, Color color)
    {
        Image background = CreateImage(name, parent, color, blocksClicks: true);
        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        TextMeshProUGUI label = CreateText("Texto", background.transform, text, 30f,
                                           TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(label.rectTransform);
        return button;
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

    // Coloca el rect con ancla y pivote en el mismo punto relativo del padre (p. ej. (0.5, 1) = arriba al centro).
    public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
