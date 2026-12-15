using UnityEngine;

public class Movement : MonoBehaviour
{
    public float speed = 10.0f;
    public float jump = 5.0f;

    // Único valor de sensibilidad del ratón: lo usan este script (giro a los lados)
    // y Camera_Controller (mirar arriba/abajo).
    [Tooltip("Grados que gira la cámara por cada unidad de movimiento del ratón. " +
             "No depende de los FPS: el mismo movimiento del ratón da el mismo giro a 30 y a 60 FPS.")]
    [SerializeField, Min(0.01f)] private float mouseSensitivity = 2f;

    public float MouseSensitivity => mouseSensitivity;

    private Rigidbody rb;
    private bool isGrounded = false;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
    }

    void Update()
    {
        // El movimiento del ratón ya viene medido por cuadro, por eso no se multiplica por Time.deltaTime
        // (hacerlo hacía que el giro cambiara con los FPS).
        // Con el juego en pausa (formulario o panel de información abiertos) la cámara no gira.
        if (Time.timeScale == 0f) return;
        if (Time.timeScale > 0f)
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            transform.Rotate(Vector3.up * mouseX);
        }

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.AddForce(Vector3.up * jump, ForceMode.Impulse);
            isGrounded = false;
        }
    }

    void FixedUpdate()
    {
        float moveH = Input.GetAxis("Horizontal");
        float moveV = Input.GetAxis("Vertical");

        Vector3 move = transform.forward * moveV + transform.right * moveH;
        rb.linearVelocity = new Vector3(move.x * speed, rb.linearVelocity.y, move.z * speed);
    }

    void OnCollisionStay(Collision collision)
    {
        isGrounded = true;
    }

    void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
    }
}
