using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class PlayerInteractor : MonoBehaviour
{
    private const int GrabButton = 0;    // clic izquierdo
    private const int ProbeButton = 1;   // clic derecho
    private static readonly Vector3 ScreenCenter = new Vector3(0.5f, 0.5f, 0f);
    private static readonly Color DefaultCrosshairColor = Color.white;
    private static readonly Color ActiveCrosshairColor = Color.green;

    [Header("Agarrar")]
    [FormerlySerializedAs("HandPointIzquierdo")]
    [SerializeField] private GameObject leftHandPoint;
    [FormerlySerializedAs("HandPointDerecho")]
    [SerializeField] private GameObject rightHandPoint;
    [SerializeField] private Image crosshair;
    [SerializeField, Min(0f)] private float grabDistance = 5f;
    [SerializeField] private Camera playerCamera;

    [Header("Guantes")]
    [SerializeField] private GameObject gloveVisualCamera;
    [SerializeField] private Renderer leftHandRenderer;
    [SerializeField] private Renderer rightHandRenderer;
    [FormerlySerializedAs("defaultHandMat")]
    [SerializeField] private Material defaultHandMaterial;
    [SerializeField] private Material gloveMaterial;

    [Header("Información")]
    [SerializeField] private KeyCode infoKey = KeyCode.I;

    [Header("Muestras")]
    [SerializeField] private KeyCode labelKey = KeyCode.E;
    [Tooltip("Altura mínima sobre el suelo del laboratorio para que una superficie cuente como mesón.")]
    [SerializeField, Min(0f)] private float minBenchHeight = 0.3f;

    private Interactable heldLeft;
    private Interactable heldRight;
    private TelescopicGrabber equippedGrabber;
    private Interactable currentTarget;
    private GameObject objectUnderCrosshair;
    private bool hasLeftGlove;
    private bool hasRightGlove;
    private int raycastMask;

    private BottleFill heldBottle;
    private SampleCooler coolerUnderCrosshair;   // hielera del muestreo a la que se apunta
    private SampleCooler carriedCooler;          // hielera que se lleva en las manos en el laboratorio
    private bool inLab;
    private float labFloorHeight;
    private bool isAimingAtBench;
    private Vector3 benchPoint;

    private string shownInstruction;

    private bool HasBothGloves => hasLeftGlove && hasRightGlove;

    private ProcedureStep CurrentStep => GrabSequence.GetCurrentStep(
        HasBothGloves,
        TypeOf(heldLeft),
        TypeOf(heldRight),
        equippedGrabber != null && equippedGrabber.HasProbe);


    private void Awake()
    {
        raycastMask = ~LayerMask.GetMask("Water", "Ignore Raycast");
        if (playerCamera == null) playerCamera = Camera.main;
        _ = GameState.Instance;   // crea el componente que gestiona pausa, cursor y Esc
    }

    private void Start()
    {
        if (gloveVisualCamera != null) gloveVisualCamera.SetActive(true);
        RemoveGloves();
    }

    private void OnDisable() => SetTarget(null);

    private void Update()
    {
        UpdateStepInstruction();

        GameState state = GameState.Instance;
        if (state == null) return;

        if (state.Mode == GameMode.InfoPanel)
        {
            if (Input.GetKeyDown(infoKey)) CloseInfoPanel();   // Esc lo gestiona GameState
            return;
        }

        // Sin interacción con la pausa o una pantalla abiertas, ni con el clic o la tecla que acaba de cerrarlas.
        if (!state.CanPlay) return;

        if (Input.GetKeyDown(infoKey) && TryOpenInfoPanel()) return;

        UpdateTarget();
        if (Input.GetKeyDown(labelKey) && heldBottle != null && !heldBottle.isFilled) heldBottle.Label.LabelNextZone();
        if (Input.GetMouseButtonDown(GrabButton)) OnGrabPressed();
        if (Input.GetMouseButtonDown(ProbeButton)) OnProbePressed();
    }

    // ───────────────────────── Apuntado y resaltado ─────────────────────────

    private void UpdateTarget()
    {
        Interactable newTarget = null;
        objectUnderCrosshair = null;
        coolerUnderCrosshair = null;
        isAimingAtBench = false;

        Ray ray = playerCamera.ViewportPointToRay(ScreenCenter);
        if (Physics.Raycast(ray, out RaycastHit hit, grabDistance, raycastMask, QueryTriggerInteraction.Ignore))
        {
            objectUnderCrosshair = hit.collider.gameObject;
            Interactable candidate = hit.collider.GetComponentInParent<Interactable>();
            if (candidate != null && IsInteractable(candidate, hit.distance))
                newTarget = candidate;

            if (!inLab) coolerUnderCrosshair = hit.collider.GetComponentInParent<SampleCooler>();

            // Un mesón es cualquier superficie horizontal del laboratorio por encima del suelo.
            isAimingAtBench = carriedCooler != null && hit.normal.y > 0.7f
                && hit.point.y > labFloorHeight + minBenchHeight;
            benchPoint = hit.point;
        }

        SetTarget(newTarget);
        UpdateHint();
    }

    private bool IsInteractable(Interactable candidate, float distance)
    {
        if (candidate.IsHeld || carriedCooler != null) return false;
        if (!GrabSequence.Allows(CurrentStep, candidate.Type)) return false;
        if (candidate.Type.IsGlove()) return true;

        if (candidate.Type == InteractableType.Probe)
        {
            return equippedGrabber != null
                && distance <= equippedGrabber.ProbeReach
                && equippedGrabber.CanAttach(candidate);
        }

        return GrabRules.CanHold(candidate.Type, TypeOf(heldLeft), TypeOf(heldRight));
    }

    private void SetTarget(Interactable newTarget)
    {
        if (newTarget == currentTarget) return;

        if (currentTarget != null) currentTarget.Highlight.Hide();
        currentTarget = newTarget;
        if (currentTarget != null) currentTarget.Highlight.Show();

        if (crosshair != null)
            crosshair.color = currentTarget != null ? ActiveCrosshairColor : DefaultCrosshairColor;
    }

    private static InteractableType? TypeOf(Interactable interactable) =>
        interactable != null ? interactable.Type : (InteractableType?)null;

    // ───────────────────────── Clic izquierdo: agarrar / soltar ─────────────────────────

    private void OnGrabPressed()
    {
        if (carriedCooler != null)
        {
            if (isAimingAtBench) DeliverCooler();
            return;
        }

        // Mirando la hielera, el clic guarda la botella o no hace nada: así no se suelta por error.
        if (coolerUnderCrosshair != null && heldBottle != null)
        {
            if (SampleCooler.CanStore(heldBottle)) StoreBottle();
            return;
        }

        if (currentTarget == null)
        {
            ReleaseNext();
            return;
        }

        switch (currentTarget.Type)
        {
            case InteractableType.LeftGlove:
            case InteractableType.RightGlove:
                EquipGlove(currentTarget);
                break;
            case InteractableType.Probe:
                break;   // las sondas se acoplan con clic derecho; el clic izquierdo no debe soltar el agarrador
            default:
                HoldObject(currentTarget);
                break;
        }
    }

    private void HoldObject(Interactable interactable)
    {
        HandSide side = interactable.Type.GetHoldingHand();
        GameObject handPoint = side == HandSide.Left ? leftHandPoint
                             : side == HandSide.Right ? rightHandPoint
                             : null;
        if (handPoint == null) return;

        SetTarget(null);
        interactable.Hold(handPoint.transform, Interactable.ColliderMode.Disable);

        if (side == HandSide.Left)
        {
            heldLeft = interactable;
            heldBottle = interactable.GetComponent<BottleFill>();
        }
        else
        {
            heldRight = interactable;
            equippedGrabber = interactable.GetComponent<TelescopicGrabber>();
        }
    }

    private void ReleaseNext()
    {
        if (heldRight != null) ReleaseRight();
        else if (heldLeft != null) ReleaseLeft();
    }

    private void ReleaseRight()
    {
        if (equippedGrabber != null)
        {
            equippedGrabber.ReleaseProbe();   // la sonda nunca se queda pegada a un agarrador soltado
            equippedGrabber = null;
        }
        heldRight.Release();
        heldRight = null;
    }

    private void ReleaseLeft()
    {
        heldLeft.Release();
        heldLeft = null;
        heldBottle = null;
    }

    // ───────────────────────── Hielera y laboratorio ─────────────────────────

    private void StoreBottle()
    {
        BottleFill bottle = heldBottle;
        SampleCooler cooler = coolerUnderCrosshair;
        ReleaseLeft();
        cooler.Store(bottle);
    }

    // LabSwitcher llama a estos dos métodos al ir y volver. cooler es la hielera que se lleva en las manos, o null.
    public void EnterLab(SampleCooler cooler, float floorHeight)
    {
        SetTarget(null);
        if (heldRight != null) ReleaseRight();
        if (heldLeft != null) ReleaseLeft();

        inLab = true;
        labFloorHeight = floorHeight;
        carriedCooler = cooler;
        if (carriedCooler != null) carriedCooler.Carry(playerCamera.transform);
    }

    public void LeaveLab()
    {
        inLab = false;
        if (carriedCooler != null) Destroy(carriedCooler.gameObject);   // sin entregar: se vuelve a crear al regresar
        carriedCooler = null;
    }

    private void DeliverCooler()
    {
        carriedCooler.PlaceOn(benchPoint, playerCamera.transform.eulerAngles.y);
        // Pasa a la escena del laboratorio, para que desaparezca con ella al volver al muestreo.
        SceneManager.MoveGameObjectToScene(carriedCooler.gameObject, SceneManager.GetActiveScene());
        SampleStorage.MarkDelivered(carriedCooler.transform.position, carriedCooler.transform.rotation);
        carriedCooler = null;
    }

    // ───────────────────────── Clic derecho: sonda ─────────────────────────

    private void OnProbePressed()
    {
        if (equippedGrabber == null) return;

        if (equippedGrabber.HasProbe)
        {
            equippedGrabber.ReleaseProbe();
        }
        else if (currentTarget != null && currentTarget.Type == InteractableType.Probe)
        {
            Interactable probe = currentTarget;
            SetTarget(null);
            equippedGrabber.AttachProbe(probe);
        }
    }

    // ───────────────────────── Guantes ─────────────────────────

    private void EquipGlove(Interactable glove)
    {
        bool isLeft = glove.Type == InteractableType.LeftGlove;
        Renderer handRenderer = isLeft ? leftHandRenderer : rightHandRenderer;
        if (handRenderer != null && gloveMaterial != null) handRenderer.sharedMaterial = gloveMaterial;

        if (isLeft) hasLeftGlove = true;
        else hasRightGlove = true;

        SetTarget(null);
        Destroy(glove.gameObject);
    }

    public void RemoveGloves()
    {
        if (defaultHandMaterial != null)
        {
            if (leftHandRenderer != null) leftHandRenderer.sharedMaterial = defaultHandMaterial;
            if (rightHandRenderer != null) rightHandRenderer.sharedMaterial = defaultHandMaterial;
        }
        hasLeftGlove = false;
        hasRightGlove = false;
    }

    // ───────────────────────── Panel de información y pista ─────────────────────────

    // Abre el panel del objeto que se mira. Devuelve true si se abrió.
    private bool TryOpenInfoPanel()
    {
        HUDController hud = HUDController.Instance;
        InformationObject info = GetInfoUnderCrosshair();
        if (hud == null || info == null) return false;
        if (!GameState.Instance.Open(GameMode.InfoPanel, HideInfoPanel)) return false;

        SetTarget(null);
        hud.OpenInfoPanel(info.displayName, info.size, info.specifications);
        SetCrosshairVisible(false);
        return true;
    }

    private void CloseInfoPanel()
    {
        HideInfoPanel();
        GameState.Current?.Close(GameMode.InfoPanel);
    }

    // Solo oculta la interfaz. GameState la llama también al pulsar Esc o si la ficha reemplaza al panel.
    private void HideInfoPanel()
    {
        if (HUDController.Instance != null) HUDController.Instance.CloseInfoPanel();
        SetCrosshairVisible(true);
    }

    private void UpdateStepInstruction()
    {
        HUDController hud = HUDController.Instance;
        if (hud == null) return;

        string instruction = GetInstruction();
        if (instruction == shownInstruction) return;

        shownInstruction = instruction;
        hud.ShowStep(instruction);
    }

    private string GetInstruction()
    {
        if (carriedCooler != null) return "Deja la hielera sobre un mesón (clic izquierdo)";
        if (inLab) return SampleStorage.IsDelivered ? "Muestras entregadas en el laboratorio" : string.Empty;
        if (heldBottle != null) return GetBottleInstruction();
        return GrabSequence.GetInstruction(CurrentStep, heldLeft != null);
    }

    private string GetBottleInstruction()
    {
        SampleLabel label = heldBottle.Label;
        if (!label.HasLabel) return $"Etiqueta la botella antes de tomar la muestra: [{labelKey}]";
        if (heldBottle.isFilled) return $"Muestra {label.Record.Code} tomada: guárdala en la hielera (clic izquierdo)";
        if (heldBottle.MismatchedZone != null)
            return $"Esta agua es de {heldBottle.MismatchedZone.DisplayName}, pero la etiqueta dice {label.Record.Zone}: cámbiala con [{labelKey}]";
        return $"Etiqueta {label.Record.Code}: sumerge la botella en {label.Record.Zone} ([{labelKey}] cambiar zona)";
    }

    private void UpdateHint()
    {
        HUDController hud = HUDController.Instance;
        if (hud == null) return;

        if (coolerUnderCrosshair != null) hud.UpdateHint(coolerUnderCrosshair.GetHint(heldBottle));
        else if (GetInfoUnderCrosshair() != null) hud.UpdateHint($"[{infoKey}] Información");
        else hud.HideHint();
    }

    private InformationObject GetInfoUnderCrosshair() =>
        objectUnderCrosshair != null ? objectUnderCrosshair.GetComponentInParent<InformationObject>() : null;

    private void SetCrosshairVisible(bool isVisible)
    {
        if (crosshair != null) crosshair.gameObject.SetActive(isVisible);
    }
}