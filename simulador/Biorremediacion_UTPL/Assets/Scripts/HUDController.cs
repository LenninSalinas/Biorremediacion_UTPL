using UnityEngine;
using TMPro;

public class HUDController : MonoBehaviour
{
    public static HUDController Instance;

    [Header("Componentes de la interfaz")]
    [SerializeField] private TextMeshProUGUI hintText;
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private TextMeshProUGUI infoDetailsText;
    [Tooltip("Texto del paso actual del procedimiento. Si se deja vacío, se crea uno arriba de la pantalla.")]
    [SerializeField] private TextMeshProUGUI stepText;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (hintText == null)
        {
            Debug.LogWarning("HUDController: el campo 'hintText' NO está asignado en el Inspector.");
        }
        else
        {
            if (hintText.transform.localScale == Vector3.zero)
            {
                hintText.transform.localScale = Vector3.one;
            }
        }

        HideHint();
        CloseInfoPanel();
    }

    public void UpdateHint(string text)
    {
        if (hintText == null) return;
        hintText.text = text;
    }

    public void HideHint()
    {
        if (hintText == null) return;
        hintText.text = "";
    }

    public void ShowStep(string text)
    {
        if (stepText == null) stepText = CreateStepText();
        if (stepText == null) return;
        stepText.text = text;
    }

    private TextMeshProUGUI CreateStepText()
    {
        Canvas canvas = hintText != null ? hintText.canvas : GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("HUDController: no Canvas found to show the procedure steps.");
            return null;
        }

        var go = new GameObject("StepText", typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(canvas.rootCanvas.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -30f);
        rect.sizeDelta = new Vector2(1200f, 60f);

        var text = go.AddComponent<TextMeshProUGUI>();
        if (hintText != null) text.font = hintText.font;
        text.fontSize = 28f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.outlineWidth = 0.2f;
        text.outlineColor = Color.black;
        text.raycastTarget = false;
        return text;
    }

    public void OpenInfoPanel(string name, string size, string specifications)
    {
        if (infoPanel != null && infoDetailsText != null)
        {
            infoPanel.SetActive(true);
            string sizeLine = string.IsNullOrWhiteSpace(size) ? "" : $"\nTamaño: {size}";
            infoDetailsText.text = $"<b>{name}</b>{sizeLine}\n\n{specifications}";
            UpdateHint("[Esc] Salir");
        }
    }

    public void CloseInfoPanel()
    {
        if (infoPanel != null)
        {
            infoPanel.SetActive(false);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public bool IsPanelOpen() => infoPanel != null && infoPanel.activeSelf;
}