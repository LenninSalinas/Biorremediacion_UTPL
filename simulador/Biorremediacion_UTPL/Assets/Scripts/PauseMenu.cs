using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menú de pausa («Reanudar», «Controles», «Volver al menú») y aviso «Haz clic para continuar» del navegador.
// Lo crea GameState por código y se muestra u oculta según su estado.
public class PauseMenu : MonoBehaviour
{
    private const string MenuScene = "MenuPrincipal";

    private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.65f);
    private static readonly Color WindowColor = new Color(0.08f, 0.12f, 0.16f, 0.97f);
    private static readonly Color ButtonColor = new Color(0.2f, 0.55f, 0.35f, 1f);
    private static readonly Color SecondaryButtonColor = new Color(0.25f, 0.3f, 0.36f, 1f);
    private static readonly Color HoverButtonColor = new Color(0.3f, 0.75f, 0.45f, 1f);     // al pasar el ratón
    private static readonly Color PressedButtonColor = new Color(0.15f, 0.45f, 0.28f, 1f);  // al hacer clic

    private const string ControlsText =
        "<b>W</b>  Mover hacia adelante\n" +
        "<b>A</b>  Mover a la izquierda\n" +
        "<b>S</b>  Mover hacia atrás\n" +
        "<b>D</b>  Mover a la derecha\n" +
        "<b>Ratón</b>  Mirar alrededor\n" +
        "<b>Espacio</b>  Saltar / subir a un borde\n" +
        "<b>Clic izquierdo</b>  Agarrar / soltar\n" +
        "<b>Clic derecho</b>  (usar solo cuando usas el agarrador) Acoplar / soltar la sonda\n" +
        "<b>R</b>  Anotar en la libreta la lectura de la sonda\n" +
        "<b>E</b>  Etiquetar la botella que llevas / cambiar su zona\n" +
        "<b>I</b>  Información del objeto que se mira\n" +
        "<b>F</b>  Ficha de registro (dentro de una zona de muestreo)\n" +
        "<b>G</b>  Mapa grande\n" +
        "<b>L</b>  Ir al laboratorio / volver al muestreo\n" +
        "<b>+ / -</b> o <b>rueda</b>  Zoom del mapa\n" +
        "<b>Esc</b>  Cerrar la pantalla abierta / pausa";

    private GameState state;
    private Canvas canvas;
    private GameObject pauseWindow;
    private GameObject controlsWindow;
    private GameObject finishWindow;
    private TextMeshProUGUI finishText;
    private GameObject pointerLostNotice;
    private GameObject overlay;

    public void Init(GameState gameState)
    {
        state = gameState;
        state.ModeChanged += OnModeChanged;
        Build();
        OnModeChanged(state.Mode);
        ShowFinish(false);
    }

    private void OnDestroy()
    {
        if (state != null) state.ModeChanged -= OnModeChanged;
        if (canvas != null) Destroy(canvas.gameObject);
    }

    // Esc dentro de la pausa: si está abierto «Controles», vuelve a la pausa. Devuelve false si no había a dónde volver.
    public bool Back()
    {
        if (finishWindow != null && finishWindow.activeSelf)
        {
            ShowFinish(false);
            return true;
        }
        if (controlsWindow == null || !controlsWindow.activeSelf) return false;
        ShowControls(false);
        return true;
    }

    private void OnModeChanged(GameMode mode)
    {
        if (canvas == null) return;   // por si la interfaz se perdió al recompilar con el juego en marcha

        bool paused = mode == GameMode.Paused;
        bool pointerLost = mode == GameMode.PointerLost;

        canvas.enabled = paused || pointerLost;
        overlay.SetActive(paused || pointerLost);
        pointerLostNotice.SetActive(pointerLost);
        ShowControls(false);
        ShowFinish(false);
    }

    private void ShowControls(bool show)
    {
        controlsWindow.SetActive(show);
        pauseWindow.SetActive(!show && state.Mode == GameMode.Paused);
    }
    private void ShowFinish(bool show)
    {
        if (show)
        {
            finishText.text = $"Muestras en la hielera: {SampleStorage.Count} de {WaterZone.CountAll() * SampleStorage.SamplesPerZone}\n" +
                              "Si terminas, no podrás seguir esta partida.";
        }
        finishWindow.SetActive(show);
        pauseWindow.SetActive(!show && state.Mode == GameMode.Paused);
    }

    private static void FinishGame()
    {
        // Aquí irán después el resumen de muestras y el envío de la ficha a la web
        ReturnToMenu();
    }

    private static void ReturnToMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(MenuScene, LoadSceneMode.Single);
    }

    // ───────────────────────── Interfaz ─────────────────────────

    private void Build()
    {
        // Por encima del HUD y del mapa; por debajo de la pantalla de carga (100).
        canvas = MenuUI.CreateCanvas("MenuPausa", 50, receivesClicks: true);
        canvas.transform.SetParent(transform, false);
        Transform root = canvas.transform;

        Image dim = MenuUI.CreateImage("Fondo", root, OverlayColor, blocksClicks: true);
        MenuUI.Stretch(dim.rectTransform);
        overlay = dim.gameObject;

        BuildPauseWindow(root);
        BuildControlsWindow(root);
        BuildFinishWindow(root);
        BuildPointerLostNotice(root);
    }
    private void BuildFinishWindow(Transform root)
    {
        RectTransform window = CreateWindow("Terminar", root, new Vector2(800f, 490f));
        finishWindow = window.gameObject;

        TextMeshProUGUI title = MenuUI.CreateText("Titulo", window, "¿Terminar la partida?", 48f,
                                                   TextAlignmentOptions.Center, FontStyles.Bold);
        MenuUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(720f, 70f));

        finishText = MenuUI.CreateText("Resumen", window, "", 30f, TextAlignmentOptions.Center);
        MenuUI.Place(finishText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -115f), new Vector2(720f, 110f));

        AddButton(window, "Sí, terminar", ButtonColor, -250f, FinishGame);
        AddButton(window, "Cancelar", SecondaryButtonColor, -350f, () => ShowFinish(false));
        finishWindow.SetActive(false);
    }

    private void BuildPauseWindow(Transform root)
    {
        RectTransform window = CreateWindow("Pausa", root, new Vector2(560f, 630f));
        pauseWindow = window.gameObject;

        TextMeshProUGUI title = MenuUI.CreateText("Titulo", window, "Pausa", 56f,
                                                   TextAlignmentOptions.Center, FontStyles.Bold);
        MenuUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(480f, 80f));

        AddButton(window, "Reanudar", ButtonColor, -160f, () => state.Resume());
        AddButton(window, "Controles", SecondaryButtonColor, -270f, () => ShowControls(true));
        AddButton(window, "Terminar", SecondaryButtonColor, -380f, () => ShowFinish(true));
        AddButton(window, "Volver al menú", SecondaryButtonColor, -490f, ReturnToMenu);
    }

    private void BuildControlsWindow(Transform root)
    {
        RectTransform window = CreateWindow("Controles", root, new Vector2(900f, 930f));
        controlsWindow = window.gameObject;

        TextMeshProUGUI title = MenuUI.CreateText("Titulo", window, "Controles", 48f,
                                                   TextAlignmentOptions.Center, FontStyles.Bold);
        MenuUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(800f, 70f));

        TextMeshProUGUI list = MenuUI.CreateText("Lista", window, ControlsText, 30f, TextAlignmentOptions.TopLeft);
        list.lineSpacing = 18f;
        MenuUI.Place(list.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(780f, 680f));

        AddButton(window, "Volver", ButtonColor, -825f, () => ShowControls(false));
        controlsWindow.SetActive(false);
    }

    private void BuildPointerLostNotice(Transform root)
    {
        RectTransform notice = MenuUI.CreateRect("HazClic", root);
        MenuUI.Stretch(notice);
        pointerLostNotice = notice.gameObject;

        TextMeshProUGUI main = MenuUI.CreateText("Texto", notice, "Haz clic para continuar", 64f,
                                                  TextAlignmentOptions.Center, FontStyles.Bold);
        MenuUI.Place(main.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1400f, 100f));

        TextMeshProUGUI sub = MenuUI.CreateText("Pista", notice, "[Esc] Menú de pausa", 32f,
                                                 TextAlignmentOptions.Center);
        sub.color = new Color(1f, 1f, 1f, 0.75f);
        MenuUI.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(1400f, 60f));
    }

    private static RectTransform CreateWindow(string name, Transform root, Vector2 size)
    {
        Image window = MenuUI.CreateImage(name, root, WindowColor, blocksClicks: true);
        MenuUI.Place(window.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return window.rectTransform;
    }

    private static void AddButton(RectTransform window, string text, Color color, float y,
                                  UnityEngine.Events.UnityAction onClick)
    {
        Button button = MenuUI.CreateButton(text, window, text, color);
        MenuUI.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(400f, 80f));

        // El botón tiñe la imagen multiplicando su color, así que la imagen va en blanco y cada color
        // se define en el botón: el suyo normalmente y verde al pasar el ratón.
        button.targetGraphic.color = Color.white;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = HoverButtonColor;
        colors.pressedColor = PressedButtonColor;
        colors.selectedColor = color;   // que no se quede verde después del clic
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;     // los botones ignoran la pausa (timeScale = 0), así que el cambio se ve
        button.colors = colors;

        button.onClick.AddListener(onClick);
    }
}
