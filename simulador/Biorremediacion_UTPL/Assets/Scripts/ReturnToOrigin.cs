using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Interactable))]
public class ReturnToOrigin : MonoBehaviour
{
    [Tooltip("Si se deja vacío, se comprueban automáticamente todas las ToolZone de la escena.")]
    [SerializeField] private ToolZone zone;
    [SerializeField, Min(0f)] private float delayInsideZone = 2f;
    [SerializeField, Min(0f)] private float delayOutsideZone = 30f;
    [Tooltip("Duración de la animación de regreso. 0 = instantáneo.")]
    [SerializeField, Min(0f)] private float returnDuration = 0.5f;

    [Header("Objeto empujado")]
    [Tooltip("Distancia (m) que debe moverse el objeto desde su lugar de reposo, sin que lo sostengan, para considerarse empujado.")]
    [SerializeField, Min(0.001f)] private float pushDistance = 0.05f;
    [Tooltip("Giro (grados) que debe tener el objeto respecto a su lugar de reposo para considerarse empujado (p. ej. derribado).")]
    [SerializeField, Min(0.1f)] private float pushAngle = 15f;
    [Tooltip("Segundos que el objeto debe estar quieto antes de registrar su lugar de reposo.")]
    [SerializeField, Min(0f)] private float settleTime = 0.5f;

    private Interactable interactable;
    private Coroutine returnRoutine;
    private Renderer[] renderers;
    private ToolZone[] zones = System.Array.Empty<ToolZone>();
    private bool zoneWasExplicitlyAssigned;

    // Dónde reposa realmente el objeto cuando la física lo asienta. Se compara contra esta pose
    // y no contra la original: si la pose original flota un poco, el objeto caería, contaría
    // como empujado y regresaría sin fin.
    private bool hasRestPose;
    private float settledFor;
    private Vector3 restLocalPosition;
    private Quaternion restLocalRotation;

    private void Awake()
    {
        interactable = GetComponent<Interactable>();
        renderers = GetComponentsInChildren<Renderer>(true);
        zoneWasExplicitlyAssigned = zone != null;

        if (!zoneWasExplicitlyAssigned)
        {
            zones = FindObjectsByType<ToolZone>(FindObjectsSortMode.None);
        }
    }

    private void OnEnable()
    {
        interactable.Held += HandleHeld;
        interactable.Released += HandleReleased;
        ForgetRestPose();
    }

    private void OnDisable()
    {
        interactable.Held -= HandleHeld;
        interactable.Released -= HandleReleased;
        CancelReturn();
    }

    private void Update()
    {
        if (interactable.IsHeld || returnRoutine != null) return;

        if (!hasRestPose)
        {
            TrackSettling();
        }
        else if (WasPushed())
        {
            StartReturn();
        }
    }

    private void HandleHeld(Interactable _)
    {
        CancelReturn();
        ForgetRestPose();
    }

    private void HandleReleased(Interactable _) => StartReturn();

    private void StartReturn()
    {
        CancelReturn();
        ForgetRestPose();
        returnRoutine = StartCoroutine(WaitAndReturn());
    }

    private void CancelReturn()
    {
        if (returnRoutine == null) return;
        StopCoroutine(returnRoutine);
        returnRoutine = null;
    }

    private IEnumerator WaitAndReturn()
    {
        // La espera depende de la zona en la que está el objeto ahora, pero se conserva el tiempo ya esperado:
        // un objeto que rueda por el borde de la zona ya no reinicia la cuenta atrás en cada frame.
        // Time.deltaTime es 0 mientras el panel de información está abierto (timeScale = 0), así que la cuenta se pausa.
        float elapsed = 0f;
        while (elapsed < GetDelay(IsInsideZone()))
        {
            yield return null;
            elapsed += Time.deltaTime;
        }

        interactable.PrepareForReturn();
        Transform t = transform;

        if (returnDuration > 0f)
        {
            Vector3 startPosition = t.localPosition;
            Quaternion startRotation = t.localRotation;

            for (float time = 0f; time < returnDuration; time += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, time / returnDuration);
                t.localPosition = Vector3.Lerp(startPosition, interactable.OriginalLocalPosition, progress);
                t.localRotation = Quaternion.Slerp(startRotation, interactable.OriginalLocalRotation, progress);
                yield return null;
            }
        }

        interactable.ResetToOriginalPose();
        returnRoutine = null;
        ForgetRestPose();   // dejar que se asiente de nuevo antes de vigilar empujones
    }

    private void TrackSettling()
    {
        if (!interactable.IsSettled)
        {
            settledFor = 0f;
            return;
        }

        settledFor += Time.deltaTime;
        if (settledFor < settleTime) return;

        restLocalPosition = transform.localPosition;
        restLocalRotation = transform.localRotation;
        hasRestPose = true;
    }

    private bool WasPushed()
    {
        Transform t = transform;
        Vector3 restPosition = t.parent != null ? t.parent.TransformPoint(restLocalPosition) : restLocalPosition;

        return (t.position - restPosition).sqrMagnitude > pushDistance * pushDistance
            || Quaternion.Angle(t.localRotation, restLocalRotation) > pushAngle;
    }

    private void ForgetRestPose()
    {
        hasRestPose = false;
        settledFor = 0f;
    }

    private float GetDelay(bool isInside) => isInside ? delayInsideZone : delayOutsideZone;

    private bool IsInsideZone()
    {
        Vector3 center = GetVisualCenter();

        if (zoneWasExplicitlyAssigned)
        {
            return zone != null && zone.Contains(center);
        }

        for (int i = 0; i < zones.Length; i++)
        {
            ToolZone z = zones[i];
            if (z != null && z.Contains(center))
            {
                return true;
            }
        }

        return false;
    }

    // El centro de lo que se ve, no el pivote: algunos modelos (p. ej. el multiparámetro) tienen el pivote
    // lejos de la malla, lo que los dejaba "fuera" de la zona aunque estuvieran apoyados en la caja.
    private Vector3 GetVisualCenter()
    {
        bool found = false;
        Bounds bounds = default;
        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (found) bounds.Encapsulate(r.bounds);
            else
            {
                bounds = r.bounds;
                found = true;
            }
        }
        return found ? bounds.center : transform.position;
    }
}
