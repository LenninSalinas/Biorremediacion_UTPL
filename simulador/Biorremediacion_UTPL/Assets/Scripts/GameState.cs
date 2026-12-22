using System;
using UnityEngine;
using UnityEngine.EventSystems;

public enum GameMode
{
    Exploration,    // el jugador camina, mira y agarra
    InfoPanel,      // panel de información [I]
    RecordForm,     // ficha de registro [F]
    SampleSummary,  // resumen de muestras
    Paused,         // menú de pausa
    PointerLost     // solo navegador: Esc liberó el puntero; se espera un clic
}

// Único responsable de cuándo se pausa el juego, cuándo se ve el cursor y qué hace la tecla Esc.
// Los demás scripts no tocan Time.timeScale ni Cursor: abren y cierran sus pantallas con Open/Close.
// Diagrama de estados: documentacion/estados-del-simulador.md
[DefaultExecutionOrder(-100)]
public class GameState : MonoBehaviour
{
    // En el navegador, el puntero puede tardar unos cuadros en bloquearse después de pedirlo.
    private const float PointerLostDelay = 0.3f;

    private static GameState instance;
    private static bool isQuitting;

    private Action closeScreen;
    private int modeChangedFrame = -1;
    private float unlockedSince = -1f;
    private PauseMenu pauseMenu;

    public event Action<GameMode> ModeChanged;

    // Crea el componente si aún no existe. Usarlo para abrir pantallas o consultar el estado.
    public static GameState Instance
    {
        get
        {
            if (instance == null && !isQuitting)
            {
                instance = FindAnyObjectByType<GameState>();
                if (instance == null) new GameObject(nameof(GameState)).AddComponent<GameState>();
            }
            return instance;
        }
    }

    // No lo crea: usarlo para cerrar pantallas (puede llamarse mientras se descarga la escena).
    public static GameState Current => instance;

    public GameMode Mode { get; private set; } = GameMode.Exploration;

    // true si se puede jugar en este cuadro: exploración, y no se acaba de cerrar nada con este mismo clic o tecla.
    public bool CanPlay => Mode == GameMode.Exploration && Time.frameCount != modeChangedFrame;

    private static bool IsBrowser => Application.platform == RuntimePlatform.WebGLPlayer;

    private static bool IsScreen(GameMode mode) =>
        mode == GameMode.InfoPanel || mode == GameMode.RecordForm || mode == GameMode.SampleSummary;

    // Por si el editor tiene desactivada la recarga de dominio al entrar en Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        isQuitting = false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;

        // El menú de pausa usa botones de uGUI, que necesitan un EventSystem en la escena.
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        pauseMenu = gameObject.AddComponent<PauseMenu>();
        pauseMenu.Init(this);
        ApplyMode();
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        if (!isQuitting) Time.timeScale = 1f;   // que el menú y la siguiente partida no empiecen congelados
    }

    private void OnApplicationQuit() => isQuitting = true;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscape();
        }
        else if (Mode == GameMode.PointerLost && Input.GetMouseButtonDown(0))
        {
            Resume();   // el navegador y el editor solo vuelven a capturar el ratón tras un clic
        }

        if (IsBrowser) WatchBrowserPointer();
    }

    private void LateUpdate()
    {
        // En el escritorio (y en el editor, donde Esc también suelta el cursor) se vuelve a bloquear mientras se explora.
        if (!IsBrowser && Mode == GameMode.Exploration && Application.isFocused
            && Cursor.lockState != CursorLockMode.Locked)
        {
            ApplyCursor();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            // Cambiar de pestaña o de ventana mientras se explora detiene el juego.
            if (Mode == GameMode.Exploration) SetMode(IsBrowser ? GameMode.PointerLost : GameMode.Paused);
        }
        else
        {
            ApplyCursor();   // al volver, el sistema puede haber cambiado el cursor
        }
    }

    // ───────────────────────── Pantallas (panel, ficha, resumen) ─────────────────────────

    // Abre una pantalla. onClose debe ocultar su interfaz: se llama al pulsar Esc o si otra pantalla la reemplaza.
    // Devuelve false si ahora no se puede abrir (con la pausa abierta).
    public bool Open(GameMode screen, Action onClose)
    {
        if (!IsScreen(screen)) throw new ArgumentException($"{screen} no es una pantalla.", nameof(screen));
        if (Mode == GameMode.Paused || Mode == GameMode.PointerLost) return false;

        if (Mode == screen)
        {
            closeScreen = onClose;
            return true;
        }

        if (IsScreen(Mode)) CloseCurrentScreen();   // solo una pantalla a la vez
        closeScreen = onClose;
        SetMode(screen);
        return true;
    }

    // Avisa de que una pantalla se cerró desde su propio script. Si no es la que está abierta, no hace nada.
    public void Close(GameMode screen)
    {
        if (Mode != screen) return;
        closeScreen = null;
        SetMode(GameMode.Exploration);
    }

    private void CloseCurrentScreen()
    {
        GameMode closing = Mode;
        Action close = closeScreen;
        closeScreen = null;
        close?.Invoke();
        if (Mode == closing) SetMode(GameMode.Exploration);   // por si su script no llamó a Close
    }

    // ───────────────────────── Pausa ─────────────────────────

    public void Pause()
    {
        if (Mode == GameMode.Exploration || Mode == GameMode.PointerLost) SetMode(GameMode.Paused);
    }

    public void Resume()
    {
        if (Mode == GameMode.Paused || Mode == GameMode.PointerLost) SetMode(GameMode.Exploration);
    }

    private void HandleEscape()
    {
        switch (Mode)
        {
            case GameMode.Exploration:
                // En el navegador, Esc lo usa el navegador para liberar el puntero: de eso se encarga WatchBrowserPointer.
                if (!IsBrowser) Pause();
                break;
            case GameMode.PointerLost:
                SetMode(GameMode.Paused);
                break;
            case GameMode.Paused:
                if (!pauseMenu.Back()) ResumeAfterEscape();
                break;
            default:
                CloseCurrentScreen();
                // En el editor, este mismo Esc suelta el ratón: hace falta un clic para recuperarlo.
                if (Application.isEditor && Mode == GameMode.Exploration) SetMode(GameMode.PointerLost);
                break;
        }
    }

    // En el editor de Unity, Esc siempre suelta el ratón y el juego no puede volver a capturarlo por código:
    // en vez de reanudar directamente, se muestra «Haz clic para continuar», como en el navegador.
    private void ResumeAfterEscape()
    {
        if (Application.isEditor) SetMode(GameMode.PointerLost);
        else Resume();
    }

    private void WatchBrowserPointer()
    {
        if (Mode != GameMode.Exploration || Cursor.lockState == CursorLockMode.Locked)
        {
            unlockedSince = -1f;
            return;
        }

        if (unlockedSince < 0f) unlockedSince = Time.unscaledTime;
        else if (Time.unscaledTime - unlockedSince > PointerLostDelay) SetMode(GameMode.PointerLost);
    }

    // ───────────────────────── Tiempo y cursor ─────────────────────────

    private void SetMode(GameMode mode)
    {
        if (Mode == mode) return;
        Mode = mode;
        modeChangedFrame = Time.frameCount;
        ApplyMode();
        ModeChanged?.Invoke(mode);
    }

    private void ApplyMode()
    {
        Time.timeScale = Mode == GameMode.Exploration ? 1f : 0f;
        unlockedSince = -1f;
        ApplyCursor();
    }

    private void ApplyCursor()
    {
        bool exploring = Mode == GameMode.Exploration;
        Cursor.lockState = exploring ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !exploring;
    }
}
