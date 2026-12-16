using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Movement : MonoBehaviour
{
    // Solo cuenta como suelo una superficie bajo los pies; tocar una pared o el lado de una caja no permite saltar.
    private const float MinGroundNormalY = 0.7f;
    private const float Skin = 0.05f;
    // Distancias delante del jugador a las que se busca la parte superior de un borde, probadas en orden (m).
    private static readonly float[] LedgeProbeDistances = { 0.3f, 0.6f, 1.0f };

    public float speed = 10.0f;
    public float jump = 5.0f;

    // Único valor de sensibilidad del ratón: lo usan este script (giro a los lados)
    // y Camera_Controller (mirar arriba/abajo).
    [Tooltip("Grados que gira la cámara por cada unidad de movimiento del ratón. " +
             "No depende de los FPS: el mismo movimiento del ratón da el mismo giro a 30 y a 60 FPS.")]
    [SerializeField, Min(0.01f)] private float mouseSensitivity = 2f;

    public float MouseSensitivity => mouseSensitivity;

    [Header("Escalada")]
    [Tooltip("Borde más alto al que el jugador puede subir con [Espacio], medido desde los pies (m).")]
    [SerializeField, Min(0f)] private float maxClimbHeight = 3f;
    [Tooltip("Los bordes más bajos no se escalan: [Espacio] salta normalmente (m).")]
    [SerializeField, Min(0f)] private float minClimbHeight = 0.5f;
    [SerializeField, Min(0.05f)] private float climbDuration = 0.4f;
    [SerializeField] private LayerMask climbableLayers = ~0;

    private Rigidbody rb;
    private CapsuleCollider capsule;
    private bool isGrounded;
    private bool isClimbing;
    private int ledgeMask;
    private int roomMask;
    private PhysicsMaterial slideMaterial;
    private PhysicsMaterial gripMaterial;
    private readonly RaycastHit[] hits = new RaycastHit[8];
    private readonly Collider[] overlaps = new Collider[8];

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        // Evita hundirse en los colliders al caminar o saltar contra ellos.
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        capsule = GetComponent<CapsuleCollider>();
        // Dos materiales: sin fricción al moverse o en el aire, para que el jugador se deslice por las paredes
        // en vez de quedarse pegado; con fricción al estar quieto, para que no resbale por las pendientes.
        if (capsule != null && capsule.sharedMaterial == null)
        {
            slideMaterial = CreateMaterial("PlayerSlide", 0f, PhysicsMaterialCombine.Minimum);
            gripMaterial = CreateMaterial("PlayerGrip", 1f, PhysicsMaterialCombine.Maximum);
            capsule.sharedMaterial = gripMaterial;
        }

        roomMask = ~LayerMask.GetMask("Player", "Ignore Raycast", "Water");
        ledgeMask = climbableLayers & roomMask;
    }

    void OnDisable()
    {
        if (!isClimbing) return;
        StopAllCoroutines();
        rb.isKinematic = false;
        isClimbing = false;
    }

    void Update()
    {
        // Con el juego en pausa (formulario o panel de información abiertos) la cámara no gira ni se salta.
        if (Time.timeScale == 0f) return;

        // El movimiento del ratón ya viene medido por cuadro, por eso no se multiplica por Time.deltaTime
        // (hacerlo hacía que el giro cambiara con los FPS).
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        transform.Rotate(Vector3.up * mouseX);

        if (isClimbing || !Input.GetKeyDown(KeyCode.Space)) return;

        if (TryFindLedge(out Vector3 target))
        {
            StartCoroutine(Climb(target));
        }
        else if (isGrounded)
        {
            rb.AddForce(Vector3.up * jump, ForceMode.Impulse);
            isGrounded = false;
        }
    }

    void FixedUpdate()
    {
        if (isClimbing) return;

        float moveH = Input.GetAxis("Horizontal");
        float moveV = Input.GetAxis("Vertical");

        Vector3 move = transform.forward * moveV + transform.right * moveH;
        rb.linearVelocity = new Vector3(move.x * speed, rb.linearVelocity.y, move.z * speed);

        bool isIdle = Mathf.Abs(moveH) < 0.01f && Mathf.Abs(moveV) < 0.01f;
        SetGrip(isGrounded && isIdle);
    }

    private void SetGrip(bool grip)
    {
        if (gripMaterial == null) return;   // el collider ya tenía su propio material
        PhysicsMaterial material = grip ? gripMaterial : slideMaterial;
        if (capsule.sharedMaterial != material) capsule.sharedMaterial = material;
    }

    private static PhysicsMaterial CreateMaterial(string materialName, float friction, PhysicsMaterialCombine combine) =>
        new PhysicsMaterial(materialName)
        {
            dynamicFriction = friction,
            staticFriction = friction,
            frictionCombine = combine,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };

    void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y >= MinGroundNormalY)
            {
                isGrounded = true;
                return;
            }
        }
    }

    void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
    }

    // ───────────────────────── Escalada ─────────────────────────

    // Busca una superficie plana delante del jugador, entre minClimbHeight y maxClimbHeight sobre los pies,
    // con espacio libre suficiente para quedarse de pie. Devuelve la posición del Rigidbody que deja al jugador encima.
    private bool TryFindLedge(out Vector3 targetPosition)
    {
        targetPosition = default;
        if (capsule == null) return false;

        GetCapsule(out Vector3 center, out float radius, out float halfHeight);
        float feetY = center.y - halfHeight;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        float castDistance = maxClimbHeight - minClimbHeight + Skin;

        foreach (float distance in LedgeProbeDistances)
        {
            Vector3 origin = new Vector3(center.x, feetY + maxClimbHeight + Skin, center.z)
                           + forward * (radius + distance);
            if (!CastDown(origin, castDistance, out RaycastHit hit) || hit.normal.y < MinGroundNormalY) continue;

            Vector3 standCenter = hit.point + Vector3.up * (halfHeight + Skin);
            if (!HasRoom(standCenter, radius, halfHeight)) continue;

            targetPosition = rb.position + (standCenter - center);
            return true;
        }
        return false;
    }

    private IEnumerator Climb(Vector3 target)
    {
        isClimbing = true;
        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;

        // Primero hacia arriba y luego hacia delante, para que el jugador nunca atraviese el borde de la caja.
        Vector3 start = rb.position;
        Vector3 raised = new Vector3(start.x, target.y, start.z);
        yield return MoveTo(start, raised, climbDuration * 0.6f);
        yield return MoveTo(raised, target, climbDuration * 0.4f);

        rb.isKinematic = false;
        isClimbing = false;
    }

    private IEnumerator MoveTo(Vector3 from, Vector3 to, float duration)
    {
        for (float time = 0f; time < duration; time += Time.fixedDeltaTime)
        {
            rb.MovePosition(Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / duration)));
            yield return new WaitForFixedUpdate();
        }
        rb.MovePosition(to);
        yield return new WaitForFixedUpdate();
    }

    // Impacto más cercano bajo el origen, ignorando al propio jugador y a los objetos que se pueden agarrar.
    private bool CastDown(Vector3 origin, float distance, out RaycastHit nearest)
    {
        nearest = default;
        bool found = false;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, distance, ledgeMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (IsPartOfPlayer(hit.collider) || hit.collider.GetComponentInParent<Interactable>() != null) continue;
            if (!found || hit.distance < nearest.distance)
            {
                nearest = hit;
                found = true;
            }
        }
        return found;
    }

    private bool HasRoom(Vector3 center, float radius, float halfHeight)
    {
        Vector3 offset = Vector3.up * (halfHeight - radius);
        int count = Physics.OverlapCapsuleNonAlloc(center - offset, center + offset, radius * 0.95f,
                                                   overlaps, roomMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (!IsPartOfPlayer(overlaps[i])) return false;
        }
        return true;
    }

    // Las manos y las herramientas sostenidas son hijas del jugador.
    private bool IsPartOfPlayer(Collider col) => col.transform.IsChildOf(transform);

    private void GetCapsule(out Vector3 center, out float radius, out float halfHeight)
    {
        Vector3 scale = transform.lossyScale;
        radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        halfHeight = Mathf.Max(capsule.height * Mathf.Abs(scale.y) * 0.5f, radius);
        center = transform.TransformPoint(capsule.center);
    }
}
