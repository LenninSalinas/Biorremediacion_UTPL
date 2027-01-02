using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botón «Empezar» del menú principal: carga el terreno (DemoScene) y luego el jugador (SampleScene)
// una sola vez, mostrando una pantalla de carga con el progreso.
public class Change_Scenes : MonoBehaviour
{
    public const string TerrainScene = "DemoScene";
    public const string PlayerScene = "SampleScene";

    // Evita que varios clics seguidos inicien la carga más de una vez.
    private static bool isLoading;

    // Por si el editor tiene desactivada la recarga de dominio al entrar en Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => isLoading = false;

    public void IrAlJuego()
    {
        if (isLoading) return;
        isLoading = true;
        SampleStorage.Clear();   // partida nueva: hielera vacía
        FieldNotebook.Clear();   // y libreta en blanco

        foreach (Button button in GetComponentsInChildren<Button>(true)) button.interactable = false;

        // Este objeto (el Canvas del menú) debe sobrevivir al cambio de escena para que la corrutina no se corte.
        DontDestroyOnLoad(gameObject);
        StartCoroutine(LoadGame());
    }

    private IEnumerator LoadGame()
    {
        LoadingScreen loading = LoadingScreen.Show();
        if (TryGetComponent(out Canvas menuCanvas)) menuCanvas.enabled = false;

        // Un cuadro para que se dibuje la pantalla de carga antes de empezar.
        yield return null;

        // 1. El terreno en modo Single, que además descarga el menú.
        AsyncOperation terrain = SceneManager.LoadSceneAsync(TerrainScene, LoadSceneMode.Single);
        while (!terrain.isDone)
        {
            loading.SetProgress(Progress(terrain) * 0.5f);
            yield return null;
        }

        // 2. El jugador, de forma aditiva, sobre el terreno ya cargado.
        AsyncOperation player = SceneManager.LoadSceneAsync(PlayerScene, LoadSceneMode.Additive);
        while (!player.isDone)
        {
            loading.SetProgress(0.5f + Progress(player) * 0.5f);
            yield return null;
        }

        loading.SetProgress(1f);

        // Un cuadro más para que el jugador y la cámara terminen de iniciarse antes de mostrar el escenario.
        yield return null;

        loading.Close();
        isLoading = false;
        Destroy(gameObject);
    }

    // Unity informa el progreso de 0 a 0.9 mientras carga; se pasa a 0..1.
    private static float Progress(AsyncOperation operation) => Mathf.Clamp01(operation.progress / 0.9f);
}

// Botón de la esquina superior derecha para la tecla L para ir del lugar de muestreo al laboratorio y volver.
// Aparece solo al cargar el lugar de muestreo; no hay que colocar nada en las escenas.
// El jugador es el mismo en los dos lugares: se traslada al laboratorio y al volver regresa a donde estaba.
// El laboratorio se carga encima y el resto del muestreo queda desactivado, no descargado, para no perder el avance.
public class LabSwitcher : MonoBehaviour
{
    private const string LabScene = "Laboratory Scene";
    private const KeyCode SwitchKey = KeyCode.L;
    // Cuadros que se esperan para que el mapa y la flecha guía terminen de iniciarse antes de poder desactivarlos.
    private const int WarmUpFrames = 10;

    private const float FloorClearance = 0.05f;
    private const float LabFloorHeight = 0.07f;

    private static readonly Color ButtonColor = new Color(0.2f, 0.55f, 0.35f, 1f);

    // Puntos despejados del suelo del laboratorio donde puede aparecer el jugador, probados en orden.
    private static readonly Vector3[] LabSpawnPoints =
    {
        new Vector3(-4.42f, 0.07f, 0.7f),
        new Vector3(0.9f, 0.07f, 13.5f),
        new Vector3(0.9f, 0.07f, 6.5f),
        new Vector3(-2.5f, 0.07f, 10f),
        new Vector3(-7f, 0.07f, 9f)
    };

    private readonly List<GameObject> hiddenObjects = new List<GameObject>();
    private Movement player;
    private Vector3 samplingPosition;
    private Quaternion samplingRotation;
    private Scene samplingScene;
    private Canvas canvas;
    private Button button;
    private TMPro.TextMeshProUGUI label;
    private int readyFrame;
    private bool inLab;
    private bool isSwitching;
    private bool requiresSamples;   // solo si hay hieleras en el muestreo; sin ellas se puede ir siempre

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != Change_Scenes.PlayerScene) return;

        // En la escena del jugador y no en la activa: si la activa fuera el laboratorio, se borraría con él al volver.
        var switcher = new GameObject(nameof(LabSwitcher));
        SceneManager.MoveGameObjectToScene(switcher, scene);
        switcher.AddComponent<LabSwitcher>();
    }

    private void Awake()
    {
        readyFrame = Time.frameCount + WarmUpFrames;

        // Por encima del menú de pausa (50), para poder pulsarlo en pausa; por debajo de la pantalla de carga (100).
        canvas = MenuUI.CreateCanvas("CambioDeEscena", 60, receivesClicks: true);
        canvas.transform.SetParent(transform, false);

        button = MenuUI.CreateButton("BotonLaboratorio", canvas.transform, "", ButtonColor);
        // Debajo de la pista «[F] Formulario» y del texto del paso actual, que en ventanas pequeñas llega hasta esta esquina.
        MenuUI.Place((RectTransform)button.transform, Vector2.one, new Vector2(-25f, -155f), new Vector2(380f, 60f));
        button.navigation = new Navigation { mode = Navigation.Mode.None };   // que Espacio o Enter no lo pulsen
        button.onClick.AddListener(Switch);

        label = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        label.fontSize = 26f;

        requiresSamples = FindAnyObjectByType<SampleCooler>(FindObjectsInactive.Include) != null;
        SampleStorage.Changed += UpdateLabel;
        UpdateLabel();
    }

    // En el editor se puede pulsar Play con el laboratorio abierto junto al muestreo. Se descarga,
    // para empezar igual que en el juego: solo el muestreo, y el laboratorio cuando se pulse [L].
    private IEnumerator Start()
    {
        Scene lab = SceneManager.GetSceneByName(LabScene);
        if (!lab.isLoaded) yield break;

        isSwitching = true;
        if (SceneManager.GetActiveScene() == lab)
        {
            Scene terrain = SceneManager.GetSceneByName(Change_Scenes.TerrainScene);
            SceneManager.SetActiveScene(terrain.isLoaded ? terrain : gameObject.scene);
        }
        yield return SceneManager.UnloadSceneAsync(lab);
        isSwitching = false;
    }

    private void OnDestroy() => SampleStorage.Changed -= UpdateLabel;

    private bool CanSwitch => inLab || !requiresSamples || SampleStorage.Count > 0;

    private void Update()
    {
        GameState state = GameState.Instance;
        if (state == null || canvas == null) return;

        // Mientras se explora el ratón está bloqueado: se usa la tecla, o Esc y clic en el botón.
        bool ready = !isSwitching && Time.frameCount >= readyFrame;
        canvas.enabled = ready && (state.Mode == GameMode.Exploration || state.Mode == GameMode.Paused);

        if (ready && state.CanPlay && Input.GetKeyDown(SwitchKey)) Switch();
    }

    private void Switch()
    {
        if (isSwitching || !CanSwitch) return;
        if (player == null) player = FindAnyObjectByType<Movement>();
        if (player == null)
        {
            Debug.LogError("No se encontró al jugador (componente Movement): no se puede cambiar de escena.");
            return;
        }
        if (!inLab && !Application.CanStreamedLevelBeLoaded(LabScene))
        {
            Debug.LogError($"No se puede cargar «{LabScene}»: añádela en File > Build Profiles > Scene List.");
            return;
        }
        StartCoroutine(inLab ? ReturnToSampling() : GoToLab());
    }

    private IEnumerator GoToLab()
    {
        LoadingScreen loading = BeginSwitch();
        yield return null;

        AsyncOperation load = SceneManager.LoadSceneAsync(LabScene, LoadSceneMode.Additive);
        while (!load.isDone)
        {
            loading.SetProgress(load.progress / 0.9f);
            yield return null;
        }

        // Antes de ocultar el muestreo, porque la hielera se copia de una de las que hay allí.
        PlayerInteractor interactor = FindAnyObjectByType<PlayerInteractor>();
        SampleCooler cooler = CreateLabCooler();

        Scene lab = SceneManager.GetSceneByName(LabScene);
        if (cooler != null && SampleStorage.IsDelivered) SceneManager.MoveGameObjectToScene(cooler.gameObject, lab);
        // Suelta las herramientas antes de ocultar el muestreo, para que se queden allí.
        if (interactor != null) interactor.EnterLab(SampleStorage.IsDelivered ? null : cooler, LabFloorHeight);
        samplingScene = SceneManager.GetActiveScene();
        HideSampling(lab);
        SceneManager.SetActiveScene(lab);   // usa el cielo y la luz ambiental del laboratorio

        // Si el EventSystem estaba en el muestreo quedó desactivado, y sin él no funcionan los botones.
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        samplingPosition = player.transform.position;
        samplingRotation = player.transform.rotation;
        MovePlayer(FindLabPosition(), Quaternion.Euler(0f, 5.8f, 0f));
        SetSamplingTools(false);

        inLab = true;
        yield return null;
        EndSwitch(loading);
    }

    private IEnumerator ReturnToSampling()
    {
        LoadingScreen loading = BeginSwitch();
        yield return null;

        PlayerInteractor interactor = FindAnyObjectByType<PlayerInteractor>();
        if (interactor != null) interactor.LeaveLab();

        // Primero vuelve el muestreo con el jugador en su sitio y luego se descarga el laboratorio,
        // para que nunca se quede sin suelo debajo.
        SceneManager.SetActiveScene(samplingScene);
        foreach (GameObject hidden in hiddenObjects)
        {
            if (hidden != null) hidden.SetActive(true);
        }
        hiddenObjects.Clear();
        MovePlayer(samplingPosition, samplingRotation);
        SetSamplingTools(true);
        ReturnLooseTools();

        AsyncOperation unload = SceneManager.UnloadSceneAsync(LabScene);
        while (!unload.isDone)
        {
            loading.SetProgress(unload.progress / 0.9f);
            yield return null;
        }

        inLab = false;
        yield return null;
        EndSwitch(loading);
    }

    private LoadingScreen BeginSwitch()
    {
        isSwitching = true;
        canvas.enabled = false;
        return LoadingScreen.Show();
    }

    private void EndSwitch(LoadingScreen loading)
    {
        UpdateLabel();
        loading.Close();
        isSwitching = false;
        GameState.Instance.Resume();   // por si se pulsó el botón desde la pausa
    }

    // ───────────────────────── Jugador ─────────────────────────

    private void MovePlayer(Vector3 position, Quaternion rotation)
    {
        // Desactivar Movement un momento cancela una escalada a medias, que lo devolvería al lugar anterior.
        player.enabled = false;
        player.enabled = true;

        if (player.TryGetComponent(out Rigidbody body))
        {
            body.linearVelocity = Vector3.zero;
            body.position = position;
            body.rotation = rotation;
        }
        player.transform.SetPositionAndRotation(position, rotation);
        Physics.SyncTransforms();
    }

    // Primer punto libre del laboratorio, con los pies del jugador apoyados en el suelo.
    private Vector3 FindLabPosition()
    {
        if (!player.TryGetComponent(out CapsuleCollider capsule)) return LabSpawnPoints[0] + Vector3.up;

        Physics.SyncTransforms();
        Bounds bounds = capsule.bounds;
        float radius = Mathf.Min(bounds.extents.x, bounds.extents.y);
        Vector3 centerOffset = bounds.center - player.transform.position;
        Vector3 toSphere = Vector3.up * (bounds.extents.y - radius);

        foreach (Vector3 floor in LabSpawnPoints)
        {
            Vector3 center = floor + Vector3.up * (bounds.extents.y + FloorClearance);
            if (!Physics.CheckCapsule(center - toSphere, center + toSphere, radius, ~0, QueryTriggerInteraction.Ignore))
                return center - centerOffset;
        }
        return LabSpawnPoints[0] + Vector3.up * (bounds.extents.y + FloorClearance) - centerOffset;
    }

    // Hielera del laboratorio: una copia de la del muestreo, ya colocada en su mesón si se había entregado.
    // Devuelve null si no hay muestras o si el muestreo no tiene hieleras.
    private static SampleCooler CreateLabCooler()
    {
        if (SampleStorage.Count == 0) return null;
        SampleCooler source = FindAnyObjectByType<SampleCooler>();
        if (source == null) return null;

        SampleCooler cooler = source.CreateCopy();
        if (SampleStorage.IsDelivered)
            cooler.transform.SetPositionAndRotation(SampleStorage.DeliveredPosition, SampleStorage.DeliveredRotation);
        return cooler;
    }

    // Lo que el jugador lleva consigo pero solo sirve en el muestreo: la ficha [F].
    private void SetSamplingTools(bool isEnabled)
    {
        foreach (var form in FindObjectsByType<FormularioUIToolkitController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            form.enabled = isEnabled;
    }

    // Las herramientas sueltas vuelven a su sitio: el cambio de escena corta su regreso automático,
    // y las que se soltaron en el laboratorio quedarían fuera del terreno.
    private static void ReturnLooseTools()
    {
        foreach (ReturnToOrigin tool in FindObjectsByType<ReturnToOrigin>(FindObjectsSortMode.None))
        {
            if (tool.TryGetComponent(out Interactable interactable)) interactable.ResetToOriginalPose();   // no afecta a las sostenidas
        }
    }

    // ───────────────────────── Escenas ─────────────────────────

    // Desactiva los objetos raíz de las escenas del muestreo, salvo los que también hacen falta en el laboratorio.
    private void HideSampling(Scene lab)
    {
        hiddenObjects.Clear();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene == lab || !scene.isLoaded) continue;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.activeSelf || root == gameObject) continue;
                if (player.transform.IsChildOf(root.transform) || root.GetComponentInChildren<GameState>() != null) continue;

                // Un UIDocument desactivado pierde lo escrito en sus campos: la ficha solo se oculta.
                // Al volver, FormularioUIToolkitController la muestra de nuevo cuando corresponda.
                if (root.TryGetComponent(out UnityEngine.UIElements.UIDocument document))
                {
                    if (document.rootVisualElement != null)
                        document.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
                    continue;
                }

                root.SetActive(false);
                hiddenObjects.Add(root);
            }
        }
    }

    private void UpdateLabel()
    {
        button.interactable = CanSwitch;
        if (inLab) label.text = $"[{SwitchKey}] Volver al muestreo";
        else if (CanSwitch) label.text = $"[{SwitchKey}] Ir al laboratorio";
        else label.text = "Laboratorio: sin muestras";
    }
}
