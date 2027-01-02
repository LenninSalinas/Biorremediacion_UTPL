using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class SampleCooler : MonoBehaviour
{
    [Header("Pantalla (opcional)")]
    [Tooltip("Texto 3D (TextMeshPro) sobre el monitor de temperatura.")]
    [SerializeField] private TMP_Text screenText;

    [Header("Tapa (opcional)")]
    [Tooltip("Objeto vacío colocado en la bisagra, con la tapa como hija.")]
    [SerializeField] private Transform lidPivot;
    [Tooltip("Rotación local del pivote con la tapa abierta.")]
    [SerializeField] private Vector3 lidOpenRotation = Vector3.zero;
    [Tooltip("Rotación local del pivote con la tapa cerrada. Si gira al revés, cambia el signo.")]
    [SerializeField] private Vector3 lidClosedRotation = new Vector3(0f, 0f, -90f);
    [SerializeField, Min(0.01f)] private float lidDuration = 0.4f;
    [Tooltip("Segundos que la tapa queda abierta al guardar una muestra.")]
    [SerializeField, Min(0f)] private float lidOpenTime = 0.8f;

    [Header("En las manos")]
    [Tooltip("Posición respecto a la cámara, en metros: derecha, arriba, adelante.")]
    [SerializeField] private Vector3 carryOffset = new Vector3(0f, -0.95f, 1.2f);
    [Tooltip("Giro para que el frente mire al jugador, en las manos y sobre el mesón.")]
    [SerializeField] private Vector3 facingRotation = new Vector3(0f, 90f, 0f);
    [SerializeField] private WaterZone zone;
    private Vector3 worldScale;
    private Collider[] colliders;
    private int zoneCount;

    private void Awake()
    {
        worldScale = transform.lossyScale;
        colliders = GetComponentsInChildren<Collider>();
        zoneCount = WaterZone.CountAll();
        if (TryGetComponent(out Rigidbody body)) body.isKinematic = true;
    }
    private string GetCountText()
    {
        if (zone == null)
        {
            return $"{SampleStorage.Count}/{zoneCount * SampleStorage.SamplesPerZone}";
        }
        return $"{SampleStorage.CountFrom(zone.DisplayName)}/{SampleStorage.SamplesPerZone}";
    }
    private void OnEnable()
    {
        SampleStorage.Changed += RefreshScreen;
        if (lidPivot != null) lidPivot.localRotation = Quaternion.Euler(lidClosedRotation);
        RefreshScreen();
    }

    private void OnDisable() => SampleStorage.Changed -= RefreshScreen;

    // Copia independiente, con el mismo tamaño que se ve en la escena.
    public SampleCooler CreateCopy()
    {
        SampleCooler copy = Instantiate(this);
        copy.worldScale = transform.lossyScale;
        copy.transform.localScale = copy.worldScale;
        copy.zone = null;
        copy.RefreshScreen();
        return copy;
    }

    // ───────────────────────── Guardar muestras ─────────────────────────
    private bool IsFromMyZone(BottleFill bottle) => zone == null || bottle.Label.Record.Zone == zone.DisplayName;
    public bool CanStore(BottleFill bottle) =>
        bottle != null && bottle.isFilled && bottle.Label.HasLabel && IsFromMyZone(bottle)
        && !SampleStorage.IsZoneFull(bottle.Label.Record.Zone);

    // La botella ya debe estar suelta. Desaparece: a partir de aquí la muestra son sus datos.
    public void Store(BottleFill bottle)
    {
        if (!CanStore(bottle) || !SampleStorage.Add(bottle.Label.Record)) return;

        bottle.gameObject.SetActive(false);
        if (lidPivot != null)
        {
            StopAllCoroutines();
            StartCoroutine(OpenAndCloseLid());
        }
    }

    // Texto de ayuda al mirar la hielera. bottle es la botella que se lleva en la mano, o null.
    public string GetHint(BottleFill bottle)
    {
        string content = $"Hielera: {GetCountText()} muestras";
        if (bottle == null) return content;
        if (!bottle.Label.HasLabel) return $"{content}. Primero etiqueta la botella";
        if (!bottle.isFilled) return $"{content}. La botella está vacía";
        if (!IsFromMyZone(bottle)) return $"{content}. Esta hielera es de {zone.DisplayName}";
        if (!CanStore(bottle)) return $"{content}. Ya hay una muestra de {bottle.Label.Record.Zone}";
        return $"{content}. Clic izquierdo: guardar {bottle.Label.Record.Code}";
    }

    private void RefreshScreen()
    {
        if (screenText != null) screenText.text = $"4 °C\n{GetCountText()}";
    }

    private IEnumerator OpenAndCloseLid()
    {
        yield return RotateLid(Quaternion.Euler(lidOpenRotation));
        yield return new WaitForSeconds(lidOpenTime);
        yield return RotateLid(Quaternion.Euler(lidClosedRotation));
    }

    private IEnumerator RotateLid(Quaternion target)
    {
        Quaternion start = lidPivot.localRotation;
        for (float time = 0f; time < lidDuration; time += Time.deltaTime)
        {
            lidPivot.localRotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, time / lidDuration));
            yield return null;
        }
        lidPivot.localRotation = target;
    }

    // ───────────────────────── Llevar y entregar ─────────────────────────

    public void Carry(Transform view)
    {
        SetCollidersEnabled(false);
        transform.SetParent(null, true);
        transform.localScale = worldScale;
        transform.SetPositionAndRotation(view.position + view.rotation * carryOffset,
                                         view.rotation * Quaternion.Euler(facingRotation));
        transform.SetParent(view, true);
    }

    // La apoya en el punto indicado de un mesón, de frente a quien mira en la dirección viewYaw.
    public void PlaceOn(Vector3 surfacePoint, float viewYaw)
    {
        transform.SetParent(null, true);
        transform.localScale = worldScale;
        transform.SetPositionAndRotation(surfacePoint, Quaternion.Euler(0f, viewYaw, 0f) * Quaternion.Euler(facingRotation));

        // Se corrige con lo que se ve, por si el pivote del modelo no está en el centro de la base.
        Bounds bounds = GetVisibleBounds();
        transform.position += surfacePoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        SetCollidersEnabled(true);
    }

    private void SetCollidersEnabled(bool isEnabled)
    {
        foreach (Collider part in colliders) part.enabled = isEnabled;
    }

    private Bounds GetVisibleBounds()
    {
        Renderer[] parts = GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) return new Bounds(transform.position, Vector3.zero);

        Bounds bounds = parts[0].bounds;
        foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
        return bounds;
    }
}
