using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de carga que se muestra mientras «Empezar» carga el escenario.
// Se crea por código y sobrevive al cambio de escena hasta que se cierra.
public class LoadingScreen : MonoBehaviour
{
    private static readonly Color BackgroundColor = new Color(0.05f, 0.08f, 0.1f, 1f);
    private static readonly Color BarBackgroundColor = new Color(1f, 1f, 1f, 0.15f);
    private static readonly Color BarColor = new Color(0.3f, 0.8f, 0.45f, 1f);

    private RectTransform barFill;
    private TextMeshProUGUI percentText;

    public static LoadingScreen Show()
    {
        Canvas canvas = MenuUI.CreateCanvas("PantallaDeCarga", 100, receivesClicks: true);
        DontDestroyOnLoad(canvas.gameObject);

        var screen = canvas.gameObject.AddComponent<LoadingScreen>();
        screen.Build(canvas.transform);
        screen.SetProgress(0f);
        return screen;
    }

    // progress: de 0 a 1.
    public void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);
        barFill.anchorMax = new Vector2(progress, 1f);
        percentText.text = $"{Mathf.RoundToInt(progress * 100f)} %";
    }

    public void Close() => Destroy(gameObject);

    private void Build(Transform root)
    {
        // El fondo tapa todo y bloquea los clics, así no se puede volver a pulsar nada del menú.
        MenuUI.Stretch(MenuUI.CreateImage("Fondo", root, BackgroundColor, blocksClicks: true).rectTransform);

        TextMeshProUGUI title = MenuUI.CreateText("Titulo", root, "Cargando el escenario...", 48f,
                                                  TextAlignmentOptions.Center, FontStyles.Bold);
        MenuUI.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1200f, 70f));

        Image barBackground = MenuUI.CreateImage("Barra", root, BarBackgroundColor);
        MenuUI.Place(barBackground.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(800f, 20f));

        barFill = MenuUI.CreateImage("Progreso", barBackground.transform, BarColor).rectTransform;
        barFill.anchorMin = Vector2.zero;
        barFill.anchorMax = new Vector2(0f, 1f);
        barFill.pivot = new Vector2(0f, 0.5f);
        barFill.offsetMin = Vector2.zero;
        barFill.offsetMax = Vector2.zero;

        percentText = MenuUI.CreateText("Porcentaje", root, "0 %", 30f, TextAlignmentOptions.Center);
        MenuUI.Place(percentText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(400f, 40f));
    }
}
