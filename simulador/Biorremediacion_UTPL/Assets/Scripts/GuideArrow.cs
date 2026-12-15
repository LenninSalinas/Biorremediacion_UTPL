using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Flecha en la parte superior de la pantalla que señala hacia dónde ir, con el nombre y la distancia:
// a la caja de herramientas mientras el jugador se equipa, y al sitio de muestreo (WaterZone) más cercano
// cuando ya sostiene el agarrador con una sonda acoplada. Se oculta al llegar.
// El minimapa resalta este mismo objetivo y lo pega al borde si queda fuera de la vista.
[DisallowMultipleComponent]
public class GuideArrow : MonoBehaviour
{
    private const float RetargetInterval = 0.5f;

    public static GuideArrow Instance { get; private set; }

    [Tooltip("Distancia (m) a la que se considera que el jugador ya llegó y la flecha se oculta.")]
    [SerializeField, Min(0f)] private float arriveDistance = 4f;
    [Tooltip("Distancia (px) desde el borde superior de la pantalla, para una pantalla de 1080 px de alto.")]
    [SerializeField] private float topOffset = 125f;
    [SerializeField, Min(16f)] private float arrowSize = 56f;
    [SerializeField] private Color arrowColor = new Color(1f, 0.85f, 0.25f);
    [SerializeField] private string toolsLabel = "Caja de herramientas";
    [SerializeField] private string grabberLabel = "Agarrador telescópico";

    public Transform Target { get; private set; }

    private Transform player;
    private Collider targetCollider;
    private string targetLabel;

    private WaterZone[] waterZones = System.Array.Empty<WaterZone>();
    private ToolZone[] toolZones = System.Array.Empty<ToolZone>();
    private TelescopicGrabber[] grabbers = System.Array.Empty<TelescopicGrabber>();

    private Canvas canvas;
    private RectTransform arrow;
    private TextMeshProUGUI label;
    private float retargetTimer;
    private float currentAngle;
    private int shownDistance = -1;
    private string shownLabel;
    private bool isReady;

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
        FindSceneObjects();
        isReady = true;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!isReady) return;
        if (player == null && !FindPlayer())
        {
            canvas.enabled = false;
            return;
        }

        retargetTimer -= Time.unscaledDeltaTime;
        if (retargetTimer <= 0f)
        {
            retargetTimer = RetargetInterval;
            ChooseTarget();
        }

        // Oculta con el juego en pausa (formulario o panel de información) o con el mapa grande abierto.
        bool bigMapOpen = MinimapController.Instance != null && MinimapController.Instance.IsBigMapOpen;
        if (Time.timeScale == 0f || bigMapOpen || Target == null)
        {
            canvas.enabled = false;
            return;
        }

        Vector3 point = targetCollider != null ? targetCollider.bounds.ClosestPoint(player.position) : Target.position;
        Vector3 toTarget = point - player.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        if (distance <= arriveDistance)
        {
            canvas.enabled = false;
            return;
        }

        canvas.enabled = true;

        // Ángulo entre hacia dónde mira el jugador y hacia dónde está el objetivo; la flecha gira suave.
        float targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        float relative = Mathf.DeltaAngle(player.eulerAngles.y, targetYaw);
        currentAngle = Mathf.LerpAngle(currentAngle, -relative, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        arrow.localEulerAngles = new Vector3(0f, 0f, currentAngle);

        UpdateLabel(Mathf.RoundToInt(distance));
    }

    private void UpdateLabel(int distance)
    {
        if (distance == shownDistance && targetLabel == shownLabel) return;
        shownDistance = distance;
        shownLabel = targetLabel;
        label.text = $"{targetLabel}  <color=#DDDDDD>({distance} m)</color>";
    }

    // ───────────────────────── Elección del objetivo ─────────────────────────

    private void ChooseTarget()
    {
        if (waterZones.Length == 0 && toolZones.Length == 0 && grabbers.Length == 0) FindSceneObjects();

        Component best;
        string bestLabel;

        if (IsReadyToMeasure())
        {
            best = Nearest(waterZones);
            bestLabel = best != null ? LabelOf(best) : null;
        }
        else
        {
            best = Nearest(toolZones);
            bestLabel = toolsLabel;

            // Sin cajas de herramientas en la escena, se guía hacia el agarrador más cercano que esté libre.
            if (best == null)
            {
                best = NearestFreeGrabber();
                bestLabel = grabberLabel;
            }
        }

        Target = best != null ? best.transform : null;
        targetCollider = best != null ? best.GetComponent<Collider>() : null;
        targetLabel = bestLabel;
    }

    // Paso final del procedimiento: el jugador sostiene el agarrador y este tiene una sonda acoplada.
    private bool IsReadyToMeasure()
    {
        foreach (TelescopicGrabber grabber in grabbers)
        {
            if (grabber == null || !grabber.HasProbe) continue;
            if (grabber.TryGetComponent(out Interactable interactable) && interactable.IsHeld) return true;
        }
        return false;
    }

    private Component Nearest<T>(T[] candidates) where T : Component
    {
        Component best = null;
        float bestDistance = float.MaxValue;
        foreach (T candidate in candidates)
        {
            if (candidate == null || !candidate.gameObject.activeInHierarchy) continue;
            float distance = DistanceTo(candidate);
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = candidate;
        }
        return best;
    }

    private Component NearestFreeGrabber()
    {
        Component best = null;
        float bestDistance = float.MaxValue;
        foreach (TelescopicGrabber grabber in grabbers)
        {
            if (grabber == null || !grabber.gameObject.activeInHierarchy) continue;
            if (grabber.TryGetComponent(out Interactable interactable) && interactable.IsHeld) continue;
            float distance = DistanceTo(grabber);
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = grabber;
        }
        return best;
    }

    private float DistanceTo(Component target)
    {
        Vector3 point = target.TryGetComponent(out Collider col)
            ? col.bounds.ClosestPoint(player.position)
            : target.transform.position;
        return new Vector2(point.x - player.position.x, point.z - player.position.z).magnitude;
    }

    private static string LabelOf(Component target) =>
        target.TryGetComponent(out MapMarker marker) ? marker.Label : MapMarker.CleanName(target.name);

    // ───────────────────────── Escena ─────────────────────────

    private void FindSceneObjects()
    {
        FindPlayer();
        waterZones = FindObjectsByType<WaterZone>(FindObjectsSortMode.None);
        toolZones = FindObjectsByType<ToolZone>(FindObjectsSortMode.None);
        grabbers = FindObjectsByType<TelescopicGrabber>(FindObjectsSortMode.None);
    }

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

    // ───────────────────────── Interfaz ─────────────────────────

    private void BuildInterface()
    {
        canvas = MapUI.CreateCanvas("GuideArrowCanvas", transform, 21);
        canvas.enabled = false;

        RectTransform group = MapUI.CreateRect("FlechaGuia", canvas.transform);
        MapUI.Place(group, new Vector2(0.5f, 1f), new Vector2(0f, -topOffset), new Vector2(arrowSize, arrowSize));

        Image arrowImage = MapUI.CreateImage("Flecha", group, arrowColor, MapUI.Arrow);
        arrow = arrowImage.rectTransform;
        MapUI.Stretch(arrow);

        label = MapUI.CreateText("Destino", group, 22f, TextAlignmentOptions.Center);
        MapUI.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -34f), new Vector2(600f, 30f));
    }
}
