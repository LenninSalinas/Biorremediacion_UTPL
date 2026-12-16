using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(InteractableHighlight))]
public class Interactable : MonoBehaviour
{
    public enum ColliderMode { Disable, Trigger }

    private const string GripPointName = "grip_point";

    [SerializeField] private InteractableType type;
    [Tooltip("Desplazamiento local extra mientras se sostiene (p. ej. el antiguo 'Offset Oxigeno' de la sonda de O2).")]
    [SerializeField] private Vector3 holdOffset;

    public event Action<Interactable> Held;
    public event Action<Interactable> Released;

    public InteractableType Type => type;
    public bool IsHeld { get; private set; }
    public InteractableHighlight Highlight { get; private set; }
    public Vector3 OriginalLocalPosition => originalLocalPosition;
    public Quaternion OriginalLocalRotation => originalLocalRotation;

    // Se captura una sola vez y nunca se sobrescribe, así los ciclos repetidos no acumulan deformación.
    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;
    private Vector3 originalLocalScale;

    private Rigidbody body;
    private bool originalIsKinematic;
    private bool originalUseGravity;

    private Collider[] colliders;
    private bool[] originalColliderEnabled;
    private bool[] originalColliderIsTrigger;

    private Transform gripPoint;

    private void Awake()
    {
        Highlight = GetComponent<InteractableHighlight>();
        body = GetComponent<Rigidbody>();
        gripPoint = transform.Find(GripPointName);
        CaptureOriginalState();
    }

    public void Hold(Transform anchor, ColliderMode colliderMode, float scaleMultiplier = 1f)
    {
        if (IsHeld || anchor == null) return;

        FreezePhysics();
        ApplyColliderMode(colliderMode);

        Transform t = transform;
        t.SetParent(anchor, false);
        t.localScale = originalLocalScale * scaleMultiplier;
        // Misma fórmula que el código anterior, así los grip points ya ajustados siguen funcionando.
        t.localRotation = gripPoint != null ? Quaternion.Inverse(gripPoint.localRotation) : Quaternion.identity;
        t.localPosition = (gripPoint != null ? -gripPoint.localPosition : Vector3.zero) + holdOffset;

        IsHeld = true;
        Held?.Invoke(this);
    }

    public void Release()
    {
        if (!IsHeld) return;

        Transform t = transform;
        t.SetParent(originalParent, true);
        t.localScale = originalLocalScale;
        RestoreColliders();
        RestorePhysics();

        IsHeld = false;
        Released?.Invoke(this);
    }

    // True cuando nada lo mueve: sin Rigidbody, cinemático, dormido o prácticamente quieto.
    public bool IsSettled =>
        body == null
        || body.isKinematic
        || body.IsSleeping()
        || (body.linearVelocity.sqrMagnitude < 0.0004f && body.angularVelocity.sqrMagnitude < 0.01f);

    public void PrepareForReturn()
    {
        if (IsHeld) return;
        FreezePhysics();
        // Como trigger atraviesa las demás herramientas y al jugador sin empujarlos mientras regresa,
        // y WaterProbe sigue recibiendo OnTriggerExit al salir del agua.
        ApplyColliderMode(ColliderMode.Trigger);
    }

    public void ResetToOriginalPose()
    {
        if (IsHeld) return;

        FreezePhysics();
        Transform t = transform;
        t.SetParent(originalParent, false);
        t.localPosition = originalLocalPosition;
        t.localRotation = originalLocalRotation;
        t.localScale = originalLocalScale;
        RestoreColliders();
        RestorePhysics();
    }

    private void CaptureOriginalState()
    {
        Transform t = transform;
        originalParent = t.parent;
        originalLocalPosition = t.localPosition;
        originalLocalRotation = t.localRotation;
        originalLocalScale = t.localScale;

        colliders = GetComponentsInChildren<Collider>(true);
        originalColliderEnabled = new bool[colliders.Length];
        originalColliderIsTrigger = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
        {
            originalColliderEnabled[i] = colliders[i].enabled;
            originalColliderIsTrigger[i] = colliders[i].isTrigger;
        }

        if (body != null)
        {
            originalIsKinematic = body.isKinematic;
            originalUseGravity = body.useGravity;
        }
    }

    private void FreezePhysics()
    {
        if (body == null) return;
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void RestorePhysics()
    {
        if (body == null) return;
        body.isKinematic = originalIsKinematic;
        body.useGravity = originalUseGravity;
    }

    private void ApplyColliderMode(ColliderMode mode)
    {
        foreach (Collider col in colliders)
        {
            if (col == null) continue;
            if (mode == ColliderMode.Disable) col.enabled = false;
            else col.isTrigger = true;
        }
    }

    private void RestoreColliders()
    {
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null) continue;
            colliders[i].isTrigger = originalColliderIsTrigger[i];
            colliders[i].enabled = originalColliderEnabled[i];
        }
    }
}