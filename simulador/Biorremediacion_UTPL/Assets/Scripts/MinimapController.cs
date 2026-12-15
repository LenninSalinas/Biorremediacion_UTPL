using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Minimapa al estilo JourneyMap. Al iniciar se "hornea" una sola vez una vista cenital de todo el terreno
// en una textura; el minimapa (esquina inferior derecha) y el mapa grande ([G]) muestran partes de esa textura.
// Como no se vuelve a renderizar cada frame, casi no cuesta rendimiento (importante en WebGL).
// Toda la interfaz se crea por código: basta con añadir este componente a un objeto de la escena.
[DisallowMultipleComponent]
public class MinimapController : MonoBehaviour
{
    private const float FrameBorder = 4f;
    private const float InfoHeight = 58f;
    private const float LegendWidth = 330f;
    private const float LegendGap = 24f;
    private const float NearbyDistance = 25f;
    private const float LegendRefreshInterval = 0.25f;
    private const float ZoomStep = 1.5f;

    public static MinimapController Instance { get; private set; }

    [Header("Área del mapa")]
    [Tooltip("Calcula el área del mapa con los Terrain cargados. Si no hay ninguno, usa el centro y el tamaño de abajo.")]
    [SerializeField] private bool useTerrainBounds = true;
    [SerializeField] private Vector3 worldCenter = Vector3.zero;
    [SerializeField] private Vector2 worldSize = new Vector2(500f, 500f);
    [Tooltip("Capas del escenario que se dibujan en el mapa. Los objetos (herramientas, sondas, equipos, animales) y las capas Player y UI nunca se dibujan.")]
    [SerializeField] private LayerMask mapLayers = ~0;
    [Tooltip("Resolución de la textura del mapa (px). 2048 es un buen equilibrio para WebGL.")]
    [SerializeField] private int bakeResolution = 2048;
    [SerializeField] private Color outsideWorldColor = new Color(0.07f, 0.07f, 0.08f);

    [Header("Minimapa (esquina inferior derecha)")]
    [Tooltip("Lado del minimapa en píxeles, para una pantalla de 1080 px de alto.")]
    [SerializeField, Min(100f)] private float minimapSize = 260f;
    [SerializeField, Min(0f)] private float screenMargin = 20f;
    [Tooltip("Metros de terreno que se ven de lado a lado en el minimapa.")]
    [SerializeField, Min(10f)] private float minimapMeters = 120f;
    [SerializeField, Min(10f)] private float minimapMinMeters = 40f;
    [SerializeField, Min(10f)] private float minimapMaxMeters = 400f;
    [SerializeField] private KeyCode zoomInKey = KeyCode.Plus;
    [SerializeField] private KeyCode zoomOutKey = KeyCode.Minus;

    [Header("Mapa grande")]
    [SerializeField] private KeyCode bigMapKey = KeyCode.G;
    [Tooltip("Lado del mapa grande en píxeles, para una pantalla de 1080 px de alto.")]
    [SerializeField, Min(200f)] private float bigMapSize = 880f;
    [Tooltip("Máximo acercamiento del mapa grande (metros que se ven de lado a lado).")]
    [SerializeField, Min(10f)] private float bigMapMinMeters = 50f;

    [Header("Marcadores automáticos")]
    [Tooltip("Añade un marcador a cada WaterZone (sitios de muestreo).")]
    [SerializeField] private bool markWaterZones = true;
    [SerializeField] private Color waterMarkerColor = new Color(0.25f, 0.65f, 1f);
    [Tooltip("Añade un marcador a cada ToolZone (cajas de herramientas).")]
    [SerializeField] private bool markToolZones = true;
    [SerializeField] private string toolMarkerLabel = "Herramientas";
    [SerializeField] private Color toolMarkerColor = new Color(1f, 0.6f, 0.15f);

    [Header("Estilo")]
    [SerializeField] private Color frameColor = new Color(0f, 0f, 0f, 0.75f);
    [SerializeField] private Color playerColor = Color.white;

    private sealed class MapView
    {
        public RectTransform Frame;
        public RectTransform Viewport;
        public RawImage Image;
        public RectTransform MarkerLayer;
        public RectTransform PlayerIcon;
        public float MarkerSize;
        public bool ShowAllLabels;
        public readonly List<MarkerIcon> Icons = new List<MarkerIcon>();
    }

    private sealed class MarkerIcon
    {
        public RectTransform Root;
        public Image Dot;
        public TextMeshProUGUI Label;
    }

    private struct LegendEntry
    {
        public string Label;
        public Color Color;
        public float Distance;
        public bool IsTarget;
    }

    public bool IsBigMapOpen { get; private set; }

    private Transform player;
    private RenderTexture mapTexture;
    private Vector2 worldMin;
    private float worldSpan = 1f;
    private bool isReady;

    private Canvas canvas;
    private GameObject minimapGroup;
    private GameObject bigMapGroup;
    private MapView minimap;
    private MapView bigMap;
    private TextMeshProUGUI infoText;
    private TextMeshProUGUI legendText;

    private float bigMapMeters;
    private float legendTimer;
    private Vector3Int shownCoords = new Vector3Int(int.MinValue, 0, 0);
    private string shownPlace;
    private readonly StringBuilder builder = new StringBuilder();
    private readonly Dictionary<string, LegendEntry> legendByLabel = new Dictionary<string, LegendEntry>();
    private readonly List<LegendEntry> legendEntries = new List<LegendEntry>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildInterface();
    }

    private IEnumerator Start()
    {
        if (Instance != this) yield break;

        // Esperar a que terminen de iniciarse las escenas cargadas de forma aditiva (terreno + jugador).
        yield return null;
        yield return null;

        FindPlayer();
        AddAutomaticMarkers();
        BakeMap();

        isReady = true;
        SetBigMapOpen(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (mapTexture != null)
        {
            mapTexture.Release();
            Destroy(mapTexture);
        }
    }

    private void Update()
    {
        // Si Unity recompila los scripts con el juego en marcha, la interfaz creada por código se pierde
        // (minimap queda en null): el mapa se queda quieto en vez de lanzar errores en cada cuadro.
        if (!isReady || minimap == null) return;
        if (player == null && !FindPlayer())
        {
            canvas.enabled = false;
            return;
        }

        // Con el formulario o el panel de información abiertos el juego está en pausa: el mapa se oculta.
        bool paused = Time.timeScale == 0f;
        canvas.enabled = !paused;
        if (paused) return;

        if (Input.GetKeyDown(bigMapKey)) SetBigMapOpen(!IsBigMapOpen);

        if (IsBigMapOpen)
        {
            HandleBigMapZoom();
            UpdateView(bigMap, bigMapMeters);
            UpdateLegend();
        }
        else
        {
            HandleMinimapZoom();
            UpdateView(minimap, minimapMeters);
            UpdateInfo();
        }
    }

    public void SetBigMapOpen(bool open)
    {
        IsBigMapOpen = open;
        bigMapGroup.SetActive(open);
        minimapGroup.SetActive(!open);

        if (open)
        {
            bigMapMeters = worldSpan;   // se abre mostrando todo el terreno
            legendTimer = 0f;
        }
    }

    // ───────────────────────── Zoom ─────────────────────────

    private void HandleMinimapZoom()
    {
        float zoom = Input.mouseScrollDelta.y;
        if (Input.GetKeyDown(zoomInKey) || Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Equals)) zoom += 1f;
        if (Input.GetKeyDown(zoomOutKey) || Input.GetKeyDown(KeyCode.KeypadMinus)) zoom -= 1f;
        if (zoom == 0f) return;

        minimapMeters = Mathf.Clamp(minimapMeters / Mathf.Pow(ZoomStep, zoom), minimapMinMeters, minimapMaxMeters);
    }

    private void HandleBigMapZoom()
    {
        float zoom = Input.mouseScrollDelta.y;
        if (zoom == 0f) return;

        float closest = Mathf.Min(bigMapMinMeters, worldSpan);
        bigMapMeters = Mathf.Clamp(bigMapMeters / Mathf.Pow(1.2f, zoom), closest, worldSpan);
    }

    // ───────────────────────── Dibujo de cada vista ─────────────────────────

    private void UpdateView(MapView view, float meters)
    {
        // Parte de la textura que se ve (en coordenadas UV 0..1), centrada en el jugador
        // pero sin salirse del terreno: cerca del borde el jugador deja de estar en el centro.
        float span = Mathf.Clamp(meters / worldSpan, 0.001f, 1f);
        float half = span * 0.5f;
        Vector2 center = WorldToUv(player.position);
        center.x = Mathf.Clamp(center.x, half, 1f - half);
        center.y = Mathf.Clamp(center.y, half, 1f - half);
        Rect visible = new Rect(center.x - half, center.y - half, span, span);
        view.Image.uvRect = visible;

        Vector2 size = view.Viewport.rect.size;
        view.PlayerIcon.anchoredPosition = UvToLocal(WorldToUv(player.position), visible, size);
        view.PlayerIcon.localEulerAngles = new Vector3(0f, 0f, -player.eulerAngles.y);

        UpdateMarkers(view, visible, size);
    }

    private void UpdateMarkers(MapView view, Rect visible, Vector2 size)
    {
        List<MapMarker> markers = MapMarker.All;
        while (view.Icons.Count < markers.Count) view.Icons.Add(CreateMarkerIcon(view));

        Transform guideTarget = GuideArrow.Instance != null ? GuideArrow.Instance.Target : null;
        float pulse = 1.3f + 0.3f * Mathf.Sin(Time.unscaledTime * 6f);
        Vector2 limit = size * 0.5f - Vector2.one * (view.MarkerSize * 0.5f);

        for (int i = 0; i < view.Icons.Count; i++)
        {
            MarkerIcon icon = view.Icons[i];
            MapMarker marker = i < markers.Count ? markers[i] : null;
            if (marker == null)
            {
                icon.Root.gameObject.SetActive(false);
                continue;
            }

            bool isTarget = guideTarget != null && marker.transform == guideTarget;
            Vector2 local = UvToLocal(WorldToUv(marker.Position), visible, size);
            bool isVisible = Mathf.Abs(local.x) <= limit.x && Mathf.Abs(local.y) <= limit.y;

            // Como en JourneyMap: el objetivo que queda fuera de la vista se pega al borde, en su dirección.
            if (!isVisible && !isTarget)
            {
                icon.Root.gameObject.SetActive(false);
                continue;
            }
            if (!isVisible) local = ClampToEdge(local, limit);

            icon.Root.gameObject.SetActive(true);
            icon.Root.anchoredPosition = local;
            icon.Dot.color = marker.Color;
            icon.Dot.rectTransform.localScale = Vector3.one * (isTarget ? pulse : 1f);

            bool showLabel = view.ShowAllLabels || marker.ShowLabelOnMinimap || isTarget;
            if (icon.Label.gameObject.activeSelf != showLabel) icon.Label.gameObject.SetActive(showLabel);
            if (showLabel && icon.Label.text != marker.Label) icon.Label.text = marker.Label;
        }
    }

    private static Vector2 ClampToEdge(Vector2 local, Vector2 limit)
    {
        float scale = Mathf.Max(Mathf.Abs(local.x) / limit.x, Mathf.Abs(local.y) / limit.y);
        return scale > 1f ? local / scale : local;
    }

    private Vector2 WorldToUv(Vector3 position) =>
        new Vector2((position.x - worldMin.x) / worldSpan, (position.z - worldMin.y) / worldSpan);

    private static Vector2 UvToLocal(Vector2 uv, Rect visible, Vector2 size) =>
        new Vector2(((uv.x - visible.x) / visible.width - 0.5f) * size.x,
                    ((uv.y - visible.y) / visible.height - 0.5f) * size.y);

    // ───────────────────────── Textos ─────────────────────────

    private void UpdateInfo()
    {
        Vector3Int coords = Vector3Int.RoundToInt(player.position);
        string place = NearestPlace();
        if (coords == shownCoords && place == shownPlace) return;

        shownCoords = coords;
        shownPlace = place;
        infoText.text = $"X {coords.x}   Y {coords.y}   Z {coords.z}\n"
                      + (place ?? $"<size=80%>[{bigMapKey}] Mapa   Rueda: zoom</size>");
    }

    private string NearestPlace()
    {
        string nearest = null;
        float best = NearbyDistance;
        foreach (MapMarker marker in MapMarker.All)
        {
            float distance = HorizontalDistance(player.position, marker.Position);
            if (distance >= best) continue;
            best = distance;
            nearest = marker.Label;
        }
        return nearest;
    }

    private void UpdateLegend()
    {
        legendTimer -= Time.unscaledDeltaTime;
        if (legendTimer > 0f) return;
        legendTimer = LegendRefreshInterval;

        // Un renglón por nombre (hay varias cajas "Herramientas"): se muestra la más cercana.
        Transform guideTarget = GuideArrow.Instance != null ? GuideArrow.Instance.Target : null;
        legendByLabel.Clear();
        foreach (MapMarker marker in MapMarker.All)
        {
            float distance = HorizontalDistance(player.position, marker.Position);
            bool isTarget = marker.transform == guideTarget;
            if (!isTarget
                && legendByLabel.TryGetValue(marker.Label, out LegendEntry known)
                && (known.IsTarget || known.Distance <= distance))
            {
                continue;
            }

            legendByLabel[marker.Label] = new LegendEntry
            {
                Label = marker.Label,
                Color = marker.Color,
                Distance = distance,
                IsTarget = isTarget
            };
        }

        legendEntries.Clear();
        legendEntries.AddRange(legendByLabel.Values);
        legendEntries.Sort((a, b) => a.Distance.CompareTo(b.Distance));

        Vector3Int coords = Vector3Int.RoundToInt(player.position);
        builder.Clear();
        builder.Append("<b>Tu posición</b>\n")
               .Append("X ").Append(coords.x).Append("   Y ").Append(coords.y).Append("   Z ").Append(coords.z)
               .Append("\n\n<b>Lugares</b>\n");

        foreach (LegendEntry entry in legendEntries)
        {
            builder.Append("<color=#").Append(MapUI.ToHex(entry.Color)).Append('>');
            if (entry.IsTarget) builder.Append("<b>");
            builder.Append(entry.Label);
            if (entry.IsTarget) builder.Append("</b>");
            builder.Append("</color>  <color=#BBBBBB>").Append(Mathf.RoundToInt(entry.Distance)).Append(" m");
            if (entry.IsTarget) builder.Append("  (objetivo)");
            builder.Append("</color>\n");
        }

        legendText.text = builder.ToString();
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // ───────────────────────── Horneado del mapa ─────────────────────────

    private void BakeMap()
    {
        Bounds world = ComputeWorldBounds();
        worldSpan = Mathf.Max(world.size.x, world.size.z, 1f);
        worldMin = new Vector2(world.center.x - worldSpan * 0.5f, world.center.z - worldSpan * 0.5f);

        mapTexture = new RenderTexture(bakeResolution, bakeResolution, 24, RenderTextureFormat.ARGB32)
        {
            name = "MinimapTexture",
            useMipMap = true,
            autoGenerateMips = false,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear
        };
        mapTexture.Create();

        // Cámara ortográfica mirando hacia abajo, con el norte (+Z) arriba de la textura.
        var cameraObject = new GameObject("MinimapBakeCamera");
        var bakeCamera = cameraObject.AddComponent<Camera>();
        bakeCamera.enabled = false;
        float top = world.max.y + 100f;
        cameraObject.transform.SetPositionAndRotation(new Vector3(world.center.x, top, world.center.z),
                                                      Quaternion.Euler(90f, 0f, 0f));
        bakeCamera.orthographic = true;
        bakeCamera.orthographicSize = worldSpan * 0.5f;
        bakeCamera.aspect = 1f;
        bakeCamera.nearClipPlane = 0.3f;
        bakeCamera.farClipPlane = top - world.min.y + 100f;
        bakeCamera.clearFlags = CameraClearFlags.SolidColor;
        bakeCamera.backgroundColor = outsideWorldColor;
        bakeCamera.cullingMask = mapLayers & ~LayerMask.GetMask("Player", "UI");
        bakeCamera.useOcclusionCulling = false;
        bakeCamera.targetTexture = mapTexture;

        // Ajustes solo durante el horneado: sin niebla, máximo detalle y sin objetos (solo el escenario).
        bool fog = RenderSettings.fog;
        float lodBias = QualitySettings.lodBias;
        List<Renderer> hiddenRenderers = HideObjectRenderers();
        TerrainSettings[] terrainSettings = MaximizeTerrainDetail();
        RenderSettings.fog = false;
        QualitySettings.lodBias = 100f;

        try
        {
            var request = new RenderPipeline.StandardRequest { destination = mapTexture };
            if (RenderPipeline.SupportsRenderRequest(bakeCamera, request))
                RenderPipeline.SubmitRenderRequest(bakeCamera, request);
            else
                bakeCamera.Render();
        }
        finally
        {
            RenderSettings.fog = fog;
            QualitySettings.lodBias = lodBias;
            foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
            RestoreTerrainDetail(terrainSettings);
            bakeCamera.targetTexture = null;
            Destroy(cameraObject);
        }

        mapTexture.GenerateMips();
        minimap.Image.texture = mapTexture;
        bigMap.Image.texture = mapTexture;
    }

    private Bounds ComputeWorldBounds()
    {
        Terrain[] terrains = Terrain.activeTerrains;
        if (useTerrainBounds && terrains.Length > 0)
        {
            Bounds bounds = TerrainBounds(terrains[0]);
            for (int i = 1; i < terrains.Length; i++) bounds.Encapsulate(TerrainBounds(terrains[i]));
            return bounds;
        }

        if (useTerrainBounds)
            Debug.LogWarning("MinimapController: no hay ningún Terrain cargado; se usa el área manual (World Center / World Size).", this);
        return new Bounds(worldCenter, new Vector3(worldSize.x, 400f, worldSize.y));
    }

    private static Bounds TerrainBounds(Terrain terrain)
    {
        Vector3 size = terrain.terrainData.size;
        return new Bounds(terrain.GetPosition() + size * 0.5f, size);
    }

    // El mapa solo muestra el escenario: el terreno (con sus árboles y hierba) y lo que está en la misma escena
    // que el Terrain (agua, rocas, casas). Se ocultan mientras se hornea el jugador, todo lo de la escena de juego
    // (herramientas, sondas, botellas, equipos), los objetos interactuables y lo que se mueve (animales).
    private List<Renderer> HideObjectRenderers()
    {
        var sceneryScenes = new HashSet<UnityEngine.SceneManagement.Scene>();
        foreach (Terrain t in Terrain.activeTerrains) sceneryScenes.Add(t.gameObject.scene);
        int interactableLayer = LayerMask.NameToLayer("Object_Interactable");

        var hidden = new List<Renderer>();
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled) continue;
            bool isScenery = sceneryScenes.Contains(r.gameObject.scene)
                             && !(r is SkinnedMeshRenderer)
                             && !(r is ParticleSystemRenderer)
                             && r.gameObject.layer != interactableLayer
                             && (player == null || !r.transform.IsChildOf(player));
            if (isScenery) continue;
            r.enabled = false;
            hidden.Add(r);
        }
        return hidden;
    }

    private struct TerrainSettings
    {
        public Terrain Terrain;
        public float TreeDistance;
        public float BillboardDistance;
        public float BasemapDistance;
    }

    // Los árboles lejanos del Terrain se dibujan como billboards, que vistos desde arriba casi no se ven.
    private static TerrainSettings[] MaximizeTerrainDetail()
    {
        Terrain[] terrains = Terrain.activeTerrains;
        var saved = new TerrainSettings[terrains.Length];
        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain t = terrains[i];
            saved[i] = new TerrainSettings
            {
                Terrain = t,
                TreeDistance = t.treeDistance,
                BillboardDistance = t.treeBillboardDistance,
                BasemapDistance = t.basemapDistance
            };
            t.treeDistance = 5000f;
            t.treeBillboardDistance = 5000f;
            t.basemapDistance = 5000f;
        }
        return saved;
    }

    private static void RestoreTerrainDetail(TerrainSettings[] saved)
    {
        foreach (TerrainSettings s in saved)
        {
            if (s.Terrain == null) continue;
            s.Terrain.treeDistance = s.TreeDistance;
            s.Terrain.treeBillboardDistance = s.BillboardDistance;
            s.Terrain.basemapDistance = s.BasemapDistance;
        }
    }

    // ───────────────────────── Escena ─────────────────────────

    private bool FindPlayer()
    {
        GameObject tagged = GameObject.FindWithTag("Player");
        if (tagged != null) player = tagged.transform;
        else
        {
            Movement movement = FindAnyObjectByType<Movement>();
            if (movement != null) player = movement.transform;
        }
        return player != null;
    }

    private void AddAutomaticMarkers()
    {
        if (markWaterZones)
        {
            foreach (WaterZone zone in FindObjectsByType<WaterZone>(FindObjectsSortMode.None))
                AddMarker(zone.gameObject, MapMarker.CleanName(zone.name), waterMarkerColor);
        }

        if (markToolZones)
        {
            foreach (ToolZone zone in FindObjectsByType<ToolZone>(FindObjectsSortMode.None))
                AddMarker(zone.gameObject, toolMarkerLabel, toolMarkerColor);
        }
    }

    // Si el objeto ya tiene un MapMarker puesto a mano, se respeta el suyo.
    private static void AddMarker(GameObject target, string label, Color color)
    {
        if (target.TryGetComponent(out MapMarker _)) return;
        target.AddComponent<MapMarker>().Configure(label, color);
    }

    // ───────────────────────── Construcción de la interfaz ─────────────────────────

    private void BuildInterface()
    {
        canvas = MapUI.CreateCanvas("MinimapCanvas", transform, 20);
        canvas.enabled = false;   // se muestra cuando el mapa ya está horneado

        BuildMinimap();
        BuildBigMap();
    }

    private void BuildMinimap()
    {
        RectTransform group = MapUI.CreateRect("Minimapa", canvas.transform);
        MapUI.Place(group, new Vector2(1f, 0f), new Vector2(-screenMargin, screenMargin),
                    new Vector2(minimapSize, minimapSize + InfoHeight));
        minimapGroup = group.gameObject;

        minimap = CreateMapView(group, minimapSize, 12f, 22f, false);
        MapUI.Place(minimap.Frame, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(minimapSize, minimapSize));
        AddCompassLetters(minimap.Frame, minimapSize);

        Image infoBackground = MapUI.CreateImage("Info", group, frameColor);
        MapUI.Place(infoBackground.rectTransform, new Vector2(0.5f, 0f), Vector2.zero,
                    new Vector2(minimapSize, InfoHeight - 6f));
        infoText = MapUI.CreateText("Texto", infoBackground.transform, 18f, TextAlignmentOptions.Center);
        MapUI.Stretch(infoText.rectTransform, 4f);
    }

    private void BuildBigMap()
    {
        Image overlay = MapUI.CreateImage("MapaGrande", canvas.transform, new Color(0f, 0f, 0f, 0.6f));
        MapUI.Stretch(overlay.rectTransform);
        bigMapGroup = overlay.gameObject;

        // El mapa se desplaza a la izquierda para dejar sitio a la leyenda.
        float mapX = -(LegendWidth + LegendGap) * 0.5f;
        bigMap = CreateMapView(overlay.transform, bigMapSize, 16f, 28f, true);
        MapUI.Place(bigMap.Frame, new Vector2(0.5f, 0.5f), new Vector2(mapX, 0f), new Vector2(bigMapSize, bigMapSize));
        AddCompassLetters(bigMap.Frame, bigMapSize);

        TextMeshProUGUI title = MapUI.CreateText("Titulo", overlay.transform, 34f, TextAlignmentOptions.Center);
        MapUI.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(mapX, bigMapSize * 0.5f + 30f),
                    new Vector2(bigMapSize, 50f));
        title.text = "<b>MAPA</b>";

        TextMeshProUGUI help = MapUI.CreateText("Ayuda", overlay.transform, 20f, TextAlignmentOptions.Center);
        MapUI.Place(help.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(mapX, -bigMapSize * 0.5f - 26f),
                    new Vector2(bigMapSize, 36f));
        help.text = $"[{bigMapKey}] Cerrar      Rueda del ratón: acercar / alejar";

        Image legendBackground = MapUI.CreateImage("Leyenda", overlay.transform, frameColor);
        float legendX = mapX + bigMapSize * 0.5f + LegendGap + LegendWidth * 0.5f;
        MapUI.Place(legendBackground.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(legendX, 0f),
                    new Vector2(LegendWidth, bigMapSize));
        legendText = MapUI.CreateText("Texto", legendBackground.transform, 20f, TextAlignmentOptions.TopLeft);
        legendText.textWrappingMode = TextWrappingModes.Normal;
        MapUI.Stretch(legendText.rectTransform, 16f);

        bigMapGroup.SetActive(false);
    }

    private MapView CreateMapView(Transform parent, float size, float markerSize, float playerSize, bool showAllLabels)
    {
        Image frame = MapUI.CreateImage("Mapa", parent, frameColor);
        frame.rectTransform.sizeDelta = new Vector2(size, size);

        RectTransform viewport = MapUI.CreateRect("Vista", frame.transform);
        MapUI.Stretch(viewport, FrameBorder);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform terrain = MapUI.CreateRect("Terreno", viewport);
        MapUI.Stretch(terrain);
        RawImage image = terrain.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;

        RectTransform markerLayer = MapUI.CreateRect("Marcadores", viewport);
        MapUI.Stretch(markerLayer);

        // El jugador se crea al final para que se dibuje encima de los marcadores.
        Image playerIcon = MapUI.CreateImage("Jugador", viewport, playerColor, MapUI.Arrow);
        playerIcon.rectTransform.sizeDelta = new Vector2(playerSize, playerSize);

        return new MapView
        {
            Frame = frame.rectTransform,
            Viewport = viewport,
            Image = image,
            MarkerLayer = markerLayer,
            PlayerIcon = playerIcon.rectTransform,
            MarkerSize = markerSize,
            ShowAllLabels = showAllLabels
        };
    }

    private static MarkerIcon CreateMarkerIcon(MapView view)
    {
        RectTransform root = MapUI.CreateRect("Marcador", view.MarkerLayer);
        root.sizeDelta = Vector2.zero;

        Image dot = MapUI.CreateImage("Punto", root, Color.white, MapUI.Circle);
        dot.rectTransform.sizeDelta = new Vector2(view.MarkerSize, view.MarkerSize);

        TextMeshProUGUI label = MapUI.CreateText("Nombre", root, view.MarkerSize + 4f, TextAlignmentOptions.Center);
        label.rectTransform.sizeDelta = new Vector2(260f, view.MarkerSize + 10f);
        label.rectTransform.anchoredPosition = new Vector2(0f, view.MarkerSize + 2f);
        label.gameObject.SetActive(false);

        return new MarkerIcon { Root = root, Dot = dot, Label = label };
    }

    private static void AddCompassLetters(RectTransform frame, float size)
    {
        float offset = size * 0.5f - 14f;
        AddCompassLetter(frame, "N", new Vector2(0f, offset));
        AddCompassLetter(frame, "S", new Vector2(0f, -offset));
        AddCompassLetter(frame, "E", new Vector2(offset, 0f));
        AddCompassLetter(frame, "O", new Vector2(-offset, 0f));
    }

    private static void AddCompassLetter(RectTransform frame, string letter, Vector2 position)
    {
        TextMeshProUGUI text = MapUI.CreateText(letter, frame, 18f, TextAlignmentOptions.Center);
        text.rectTransform.sizeDelta = new Vector2(24f, 24f);
        text.rectTransform.anchoredPosition = position;
        text.fontStyle = FontStyles.Bold;
        text.text = letter;
    }
}
