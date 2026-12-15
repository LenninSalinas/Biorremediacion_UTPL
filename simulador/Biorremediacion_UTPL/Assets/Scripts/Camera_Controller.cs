using UnityEngine;

// Mira arriba/abajo. La sensibilidad se toma de Movement, para que exista un solo valor.
public class Camera_Controller : MonoBehaviour
{
    public Transform Player;
    [SerializeField] private float limiteVertical = 80f;

    private Movement movement;
    private float rotacionVertical = 0.0f;

    void Start()
    {
        if (Player != null) movement = Player.GetComponentInParent<Movement>();
        if (movement == null) movement = GetComponentInParent<Movement>();
        if (movement == null) movement = FindAnyObjectByType<Movement>();
        if (movement == null)
            Debug.LogWarning("Camera_Controller: no se encontró el componente Movement; la cámara no podrá mirar arriba ni abajo.", this);
    }

    void Update()
    {
        // Igual que en Movement: sin Time.deltaTime (no depende de los FPS) y sin girar con el juego en pausa.
        if (movement == null || Time.timeScale == 0f) return;

        float mouseY = Input.GetAxis("Mouse Y") * movement.MouseSensitivity;
        rotacionVertical -= mouseY;
        rotacionVertical = Mathf.Clamp(rotacionVertical, -limiteVertical, limiteVertical);
        transform.localRotation = Quaternion.Euler(rotacionVertical, 0f, 0f);
    }
}
