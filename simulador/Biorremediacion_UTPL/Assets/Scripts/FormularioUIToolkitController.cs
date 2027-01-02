using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;

public class FormularioUIToolkitController : MonoBehaviour
{
    [Header("UI Toolkit Document")]
    [SerializeField] private UIDocument uiDocument;

    [Header("Configuración de Teclas")]
    [SerializeField] private KeyCode teclaAbrir = KeyCode.F;

    private const float AnchoFicha = 924f;   // 900 del documento más la barra de desplazamiento

    private VisualElement root;
    private ScrollView docScrollView;
    private TextField primerCampoInput;
    private Label promptFLabel;
    private Label promptEscLabel;
    private NotebookPanel libreta;
    private WaterZone zonaActual;
    private bool estaEnZona = false;
    private bool formularioAbierto = false;

    private void OnEnable()
    {
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();

        if (uiDocument == null) return;

        root = uiDocument.rootVisualElement;

        if (root != null)
        {
            docScrollView = root.Q<ScrollView>("doc-scrollview");
            primerCampoInput = root.Q<TextField>("proyecto-field");

            // La raíz ocupa toda la pantalla: que no capture los clics (p. ej. los del menú de pausa).
            // Los campos y botones de la ficha siguen recibiendo clics.
            root.pickingMode = PickingMode.Ignore;
            root.style.justifyContent = Justify.Center;
            root.style.alignItems = Align.Center;

            // La libreta va a la derecha de la ficha; las pistas [F] y [Esc] no ocupan sitio (posición absoluta).
            root.style.flexDirection = FlexDirection.Row;
            if (docScrollView != null)
            {
                docScrollView.style.alignSelf = Align.Stretch;
                docScrollView.style.width = AnchoFicha;
                docScrollView.style.flexGrow = 0;
                docScrollView.style.flexShrink = 1;   // en ventanas estrechas se encoge la ficha, no la libreta
            }
            libreta = root.Q<NotebookPanel>();
            if (libreta == null)
            {
                libreta = new NotebookPanel();
                root.Add(libreta);
            }

            if (!ProbeReading.IncludesSaturationAndTemperature)
            {
                MarcarNoMedido("param-temp-agua-field");
                MarcarNoMedido("param-saturacion-od-field");
            }

            promptFLabel = root.Q<Label>("prompt-f");
            if (promptFLabel == null)
            {
                promptFLabel = CrearEtiquetaPista("[F] Formulario", "prompt-f");
                root.Add(promptFLabel);
            }

            promptEscLabel = root.Q<Label>("prompt-esc");
            if (promptEscLabel == null)
            {
                promptEscLabel = CrearEtiquetaPista("[Esc] Salir", "prompt-esc");
                root.Add(promptEscLabel);
            }

            OcultarFormulario();
            if (promptFLabel != null) promptFLabel.style.display = DisplayStyle.None;
            if (promptEscLabel != null) promptEscLabel.style.display = DisplayStyle.None;
        }
    }

    private void Update()
    {
        if (root == null) return;

        FocusController focusCtrl = root.focusController;
        bool escribiendoEnInput = focusCtrl != null && focusCtrl.focusedElement is TextField;

        // Esc lo gestiona GameState: llama a CerrarFormulario.
        if (estaEnZona && Input.GetKeyDown(teclaAbrir) && !escribiendoEnInput)
        {
            if (!formularioAbierto) AbrirFormulario();
            else CerrarFormulario();
        }

        ActualizarPistaF();
    }

    // La pista [F] solo se ve explorando dentro de una zona (no sobre la pausa ni sobre el panel de información).
    private void ActualizarPistaF()
    {
        if (promptFLabel == null || formularioAbierto) return;

        GameState estado = GameState.Current;
        bool explorando = estado == null || estado.Mode == GameMode.Exploration;
        DisplayStyle mostrar = estaEnZona && explorando ? DisplayStyle.Flex : DisplayStyle.None;
        promptFLabel.style.display = mostrar;
        root.style.display = mostrar;
    }

    public void AbrirFormulario()
    {
        if (formularioAbierto || root == null) return;
        // Pausa el juego y libera el cursor; si el panel de información estaba abierto, lo cierra.
        if (!GameState.Instance.Open(GameMode.RecordForm, CerrarFormulario)) return;

        formularioAbierto = true;
        root.style.display = DisplayStyle.Flex;

        if (docScrollView != null)
        {
            docScrollView.style.display = DisplayStyle.Flex;
            docScrollView.scrollOffset = Vector2.zero;
        }

        if (libreta != null && zonaActual != null)
        {
            libreta.Show(zonaActual.DisplayName);
            libreta.style.display = DisplayStyle.Flex;
        }

        if (promptFLabel != null) promptFLabel.style.display = DisplayStyle.None;
        if (promptEscLabel != null) promptEscLabel.style.display = DisplayStyle.Flex;

        StartCoroutine(EnfocarPrimerCampo());
    }

    // Si la ficha no está abierta no hace nada (así salir de la zona con el panel abierto no reanuda el juego).
    public void CerrarFormulario()
    {
        if (!formularioAbierto) return;

        formularioAbierto = false;

        // Que ningún campo se quede con el foco: si no, la tecla F no volvería a abrir la ficha.
        Focusable enfocado = root.focusController?.focusedElement;
        if (enfocado != null) enfocado.Blur();

        OcultarFormulario();

        if (estaEnZona && promptFLabel != null)
        {
            root.style.display = DisplayStyle.Flex;
            promptFLabel.style.display = DisplayStyle.Flex;
        }

        GameState.Current?.Close(GameMode.RecordForm);
    }

    private void OcultarFormulario()
    {
        if (docScrollView != null) docScrollView.style.display = DisplayStyle.None;
        if (libreta != null) libreta.style.display = DisplayStyle.None;
        if (promptEscLabel != null) promptEscLabel.style.display = DisplayStyle.None;

        if (!estaEnZona)
        {
            if (root != null) root.style.display = DisplayStyle.None;
        }
    }

    // Casillas de la ficha oficial que esta práctica no usa. Turbiedad ya viene así en RegistroMuestra.uxml.
    private void MarcarNoMedido(string nombreCampo)
    {
        TextField campo = root.Q<TextField>(nombreCampo);
        if (campo == null) return;
        campo.SetValueWithoutNotify("No medida");
        campo.isReadOnly = true;
    }

    private Label CrearEtiquetaPista(string texto, string nombre)
    {
        Label label = new Label(texto);
        label.name = nombre;
        label.style.position = Position.Absolute;
        label.style.top = 25;
        label.style.right = 25;
        label.style.fontSize = 20;
        label.style.color = Color.white;
        label.style.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.75f);
        label.style.paddingTop = 8;
        label.style.paddingBottom = 8;
        label.style.paddingLeft = 14;
        label.style.paddingRight = 14;
        label.style.borderTopLeftRadius = 6;
        label.style.borderTopRightRadius = 6;
        label.style.borderBottomLeftRadius = 6;
        label.style.borderBottomRightRadius = 6;
        return label;
    }

    private void OnTriggerEnter(Collider other)
    {
        WaterZone zona = other.GetComponent<WaterZone>();
        if (zona != null)
        {
            estaEnZona = true;
            zonaActual = zona;

            if (promptFLabel != null && !formularioAbierto)
            {
                root.style.display = DisplayStyle.Flex;
                promptFLabel.style.display = DisplayStyle.Flex;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        WaterZone zona = other.GetComponent<WaterZone>();
        if (zona != null)
        {
            estaEnZona = false;
            zonaActual = null;

            if (promptFLabel != null) promptFLabel.style.display = DisplayStyle.None;
            if (formularioAbierto) CerrarFormulario();
            else OcultarFormulario();
        }
    }
    private IEnumerator EnfocarPrimerCampo()
    {
        yield return null;   // esperar al siguiente cuadro

        if (formularioAbierto && primerCampoInput != null)
            primerCampoInput.Focus();
    }
}