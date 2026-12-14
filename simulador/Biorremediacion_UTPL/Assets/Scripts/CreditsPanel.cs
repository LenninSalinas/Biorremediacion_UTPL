using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel de «Créditos» del menú principal: autores y licencias de los recursos de terceros.
// Va en el Canvas del menú; el botón «Créditos» llama a Show(). El panel se crea por código
// y el texto se puede editar desde el Inspector (campo Credits Text).
public class CreditsPanel : MonoBehaviour
{
    private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.8f);
    private static readonly Color WindowColor = new Color(0.08f, 0.12f, 0.16f, 0.97f);
    private static readonly Color ButtonColor = new Color(0.2f, 0.55f, 0.35f, 1f);

    [SerializeField, TextArea(10, 40)]
    private string creditsText =
        "<b><size=120%>Simulador de Biorremediación</size></b>\n" +
        "Universidad Técnica Particular de Loja (UTPL)\n" +
        "Dirección de Investigación e Innovación Tecnopedagógica · XR Lab\n" +
        "\n" +
        "<b>Desarrollo</b>\n" +
        "Lennin Stalin Salinas Quinche · simulador en Unity\n" +
        "Jefferson Patricio Sánchez Torres · web, datos y calidad\n" +
        "\n" +
        "<b>Tutor</b>\n" +
        "Mgtr. Daniel Roberto Granda Vélez\n" +
        "\n" +
        "<b>Recursos de terceros</b>\n" +
        "Paquetes de la Unity Asset Store, usados según la licencia estándar de la Asset Store " +
        "(Standard Unity Asset Store EULA):\n" +
        "- Lite Farm Pack · Gridness Studios\n" +
        "- Construction Vehicles 1.1\n" +
        "- Simple Houses Pack\n" +
        "- Low Poly Nature · BOKI (modelos y sonidos de agua)\n" +
        "- LOW POLY CUBIC · Goat and Sheep Pack · UrsaAnimation\n" +
        "- Simple Hands\n" +
        "- Pozo (Well)\n" +
        "\n" +
        "Fuente Liberation Sans · Red Hat, Inc. y Google · SIL Open Font License 1.1 (incluida con TextMesh Pro)\n" +
        "\n" +
        "Desarrollado con Unity 6 · Unity Technologies";

    private GameObject root;

    private void Awake() => Build();

    private void Update()
    {
        if (root != null && root.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Hide();
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root);
    }

    // Lo llama el botón «Créditos».
    public void Show()
    {
        if (root == null) Build();
        root.SetActive(true);
    }

    public void Hide()
    {
        if (root != null) root.SetActive(false);
    }

    private void Build()
    {
        if (root != null) return;

        Canvas canvas = MenuUI.CreateCanvas("CreditosCanvas", 50, receivesClicks: true);
        root = canvas.gameObject;

        // El fondo oscuro tapa el menú y bloquea sus botones mientras el panel está abierto.
        MenuUI.Stretch(MenuUI.CreateImage("Fondo", root.transform, OverlayColor, blocksClicks: true).rectTransform);

        Image window = MenuUI.CreateImage("Ventana", root.transform, WindowColor, blocksClicks: true);
        MenuUI.Place(window.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 860f));

        TextMeshProUGUI title = MenuUI.CreateText("Titulo", window.transform, "Créditos", 56f,
                                                  TextAlignmentOptions.Center, FontStyles.Bold);
        MenuUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 70f));

        BuildScrollableText(window.transform);

        Button back = MenuUI.CreateButton("Volver", window.transform, "Volver", ButtonColor);
        MenuUI.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(260f, 64f));
        back.onClick.AddListener(Hide);

        root.SetActive(false);
    }

    // Texto con barra de desplazamiento (rueda del ratón o arrastrar) por si no cabe en la ventana.
    private void BuildScrollableText(Transform window)
    {
        Image viewport = MenuUI.CreateImage("Area", window, Color.clear, blocksClicks: true);
        RectTransform viewportRect = viewport.rectTransform;
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(60f, 120f);
        viewportRect.offsetMax = new Vector2(-60f, -120f);
        viewport.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI body = MenuUI.CreateText("Texto", viewportRect, creditsText, 26f, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.lineSpacing = 8f;
        RectTransform content = body.rectTransform;
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
    }
}
