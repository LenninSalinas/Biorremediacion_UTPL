using UnityEngine;

public class BottleFill : MonoBehaviour
{
    [Header("Configuración del Líquido")]
    [Tooltip("El objeto 3D del agua interna de la botella")]
    [SerializeField] private GameObject liquidMesh;

    [Header("Estado")]
    public bool isFilled = false;

    // La etiqueta se añade sola: no hace falta ponerla en los prefabs de las botellas.
    public SampleLabel Label { get; private set; }

    // Zona de agua que toca la botella cuando su etiqueta es de otra zona (por eso no se llena), o null.
    public WaterZone MismatchedZone { get; private set; }

    private void Awake()
    {
        Label = TryGetComponent(out SampleLabel label) ? label : gameObject.AddComponent<SampleLabel>();
    }

    private void Start()
    {
        if (liquidMesh != null)
        {
            liquidMesh.SetActive(isFilled);
        }
    }

    private void Update()
    {
        MismatchedZone = null;

        // Si ya está llena, no volvemos a evaluar. Sin etiqueta no se llena: se rotula antes del muestreo.
        if (isFilled || !Label.HasLabel) return;

        // El agua que se ve: el collider de la zona no llega a todas las orillas.
        Vector3 bottleCenter = transform.TransformPoint(Label.LocalCenter);
        foreach (WaterZone zona in WaterZone.All)
        {
            if (!zona.HasWaterAt(bottleCenter)) continue;
            TryFill(zona);
            return;
        }

        // Y el collider de la zona: en algunas, parte del agua es de otros objetos del escenario.
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, 0.1f);

        foreach (var col in hitColliders)
        {
            WaterZone zona = col.GetComponent<WaterZone>();
            if (zona != null)
            {
                TryFill(zona);
                break;
            }
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (isFilled) return;

        WaterZone zonaMuestreo = other.GetComponent<WaterZone>();
        if (zonaMuestreo != null)
        {
            TryFill(zonaMuestreo);
        }
    }

    // Solo se llena con el agua de la zona que dice la etiqueta.
    private void TryFill(WaterZone zona)
    {
        if (!Label.HasLabel) return;

        if (Label.Zone == zona) FillBottle();
        else MismatchedZone = zona;
    }

    public void FillBottle()
    {
        isFilled = true;

        if (liquidMesh != null)
        {
            liquidMesh.SetActive(true);
        }
    }
}