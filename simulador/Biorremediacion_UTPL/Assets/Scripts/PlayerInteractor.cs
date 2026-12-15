using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class PlayerInteractor : MonoBehaviour
{
    private const int GrabButton = 0;    // clic izquierdo
    private const int ProbeButton = 1;   // clic derecho
    private static readonly Vector3 ScreenCenter = new Vector3(0.5f, 0.5f, 0f);
    private static readonly Color DefaultCrosshairColor = Color.white;
    private static readonly Color ActiveCrosshairColor = Color.green;

    [Header("Grabbing")]
    [FormerlySerializedAs("HandPointIzquierdo")]
    [SerializeField] private GameObject leftHandPoint;
    [FormerlySerializedAs("HandPointDerecho")]
    [SerializeField] private GameObject rightHandPoint;
    [SerializeField] private Image crosshair;
    [SerializeField, Min(0f)] private float grabDistance = 5f;
    [SerializeField] private Camera playerCamera;

    [Header("Gloves")]
    [SerializeField] private GameObject gloveVisualCamera;
    [SerializeField] private Renderer leftHandRenderer;
    [SerializeField] private Renderer rightHandRenderer;
    [FormerlySerializedAs("defaultHandMat")]
    [SerializeField] private Material defaultHandMaterial;
    [SerializeField] private Material gloveMaterial;

    [Header("Information")]
    [SerializeField] private KeyCode infoKey = KeyCode.I;

    private Interactable heldLeft;
    private Interactable heldRight;
    private TelescopicGrabber equippedGrabber;
    private Interactable currentTarget;
    private GameObject objectUnderCrosshair;
    private bool hasLeftGlove;
    private bool hasRightGlove;
    private int raycastMask;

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
    }

    private void Start()
    {
        if (gloveVisualCamera != null) gloveVisualCamera.SetActive(true);
        RemoveGloves();
        LockCursor();
    }

    private void OnDisable() => SetTarget(null);

    private void Update()
    {
        UpdateStepInstruction();
        if (HandleInfoPanel()) return;   // sin interacción mientras el panel está abierto

        UpdateTarget();
        if (Input.GetMouseButtonDown(GrabButton)) OnGrabPressed();
        if (Input.GetMouseButtonDown(ProbeButton)) OnProbePressed();
    }

    // ───────────────────────── Apuntado y resaltado ─────────────────────────

    private void UpdateTarget()
    {
        Interactable newTarget = null;
        objectUnderCrosshair = null;

        Ray ray = playerCamera.ViewportPointToRay(ScreenCenter);
        if (Physics.Raycast(ray, out RaycastHit hit, grabDistance, raycastMask, QueryTriggerInteraction.Ignore))
        {
            objectUnderCrosshair = hit.collider.gameObject;
            Interactable candidate = hit.collider.GetComponentInParent<Interactable>();
            if (candidate != null && IsInteractable(candidate, hit.distance))
                newTarget = candidate;
        }

        SetTarget(newTarget);
        UpdateHint();
    }

    private bool IsInteractable(Interactable candidate, float distance)
    {
        if (candidate.IsHeld) return false;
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

    // Devuelve true si el panel de información está abierto (o se acaba de abrir).
    private bool HandleInfoPanel()
    {
        HUDController hud = HUDController.Instance;
        if (hud == null) return false;

        if (hud.IsPanelOpen())
        {
            if (Input.GetKeyDown(infoKey) || Input.GetKeyDown(KeyCode.Escape))
            {
                hud.CloseInfoPanel();
                SetCrosshairVisible(true);
                StartCoroutine(LockCursorAtEndOfFrame());
            }
            return true;
        }

        if (Input.GetKeyDown(infoKey))
        {
            InformationObject info = GetInfoUnderCrosshair();
            if (info != null)
            {
                hud.OpenInfoPanel(info.displayName, info.size, info.specifications);
                SetCrosshairVisible(false);
                UnlockCursor();
                return true;
            }
        }
        return false;
    }

    private void UpdateStepInstruction()
    {
        HUDController hud = HUDController.Instance;
        if (hud == null) return;

        string instruction = GrabSequence.GetInstruction(CurrentStep, heldLeft != null);
        if (instruction == shownInstruction) return;

        shownInstruction = instruction;
        hud.ShowStep(instruction);
    }

    private void UpdateHint()
    {
        HUDController hud = HUDController.Instance;
        if (hud == null) return;

        if (GetInfoUnderCrosshair() != null) hud.UpdateHint($"[{infoKey}] Información");
        else hud.HideHint();
    }

    private InformationObject GetInfoUnderCrosshair() =>
        objectUnderCrosshair != null ? objectUnderCrosshair.GetComponentInParent<InformationObject>() : null;

    private void SetCrosshairVisible(bool isVisible)
    {
        if (crosshair != null) crosshair.gameObject.SetActive(isVisible);
    }

    // ───────────────────────── Cursor ─────────────────────────

    private static void LockCursor()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void UnlockCursor()
    {
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static IEnumerator LockCursorAtEndOfFrame()
    {
        yield return new WaitForEndOfFrame();
        LockCursor();
    }
}