using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botón «Empezar» del menú principal: carga el terreno (DemoScene) y luego el jugador (SampleScene)
// una sola vez, mostrando una pantalla de carga con el progreso.
public class Change_Scenes : MonoBehaviour
{
    private const string TerrainScene = "DemoScene";
    private const string PlayerScene = "SampleScene";

    // Evita que varios clics seguidos inicien la carga más de una vez.
    private static bool isLoading;

    // Por si el editor tiene desactivada la recarga de dominio al entrar en Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => isLoading = false;

    public void IrAlJuego()
    {
        if (isLoading) return;
        isLoading = true;

        foreach (Button button in GetComponentsInChildren<Button>(true)) button.interactable = false;

        // Este objeto (el Canvas del menú) debe sobrevivir al cambio de escena para que la corrutina no se corte.
        DontDestroyOnLoad(gameObject);
        StartCoroutine(LoadGame());
    }

    private IEnumerator LoadGame()
    {
        LoadingScreen loading = LoadingScreen.Show();
        if (TryGetComponent(out Canvas menuCanvas)) menuCanvas.enabled = false;

        // Un cuadro para que se dibuje la pantalla de carga antes de empezar.
        yield return null;

        // 1. El terreno en modo Single, que además descarga el menú.
        AsyncOperation terrain = SceneManager.LoadSceneAsync(TerrainScene, LoadSceneMode.Single);
        while (!terrain.isDone)
        {
            loading.SetProgress(Progress(terrain) * 0.5f);
            yield return null;
        }

        // 2. El jugador, de forma aditiva, sobre el terreno ya cargado.
        AsyncOperation player = SceneManager.LoadSceneAsync(PlayerScene, LoadSceneMode.Additive);
        while (!player.isDone)
        {
            loading.SetProgress(0.5f + Progress(player) * 0.5f);
            yield return null;
        }

        loading.SetProgress(1f);

        // Un cuadro más para que el jugador y la cámara terminen de iniciarse antes de mostrar el escenario.
        yield return null;

        loading.Close();
        isLoading = false;
        Destroy(gameObject);
    }

    // Unity informa el progreso de 0 a 0.9 mientras carga; se pasa a 0..1.
    private static float Progress(AsyncOperation operation) => Mathf.Clamp01(operation.progress / 0.9f);
}
