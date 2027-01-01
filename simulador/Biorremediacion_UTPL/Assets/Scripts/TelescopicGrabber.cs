using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(Interactable))]
public class TelescopicGrabber : MonoBehaviour
{
    [Header("Punta")]
    [Tooltip("Objeto vacío colocado en las pinzas de la punta.")]
    [FormerlySerializedAs("puntaAgarrador")]
    [SerializeField] private Transform tip;

    [Tooltip("Distancia máxima a la que la punta puede alcanzar una sonda.")]
    [FormerlySerializedAs("distanciaDeteccionSonda")]
    [SerializeField, Min(0f)] private float probeReach = 4f;

    [Tooltip("Escala de la sonda en la punta respecto a su escala original (antes era un 6 fijo en el código).")]
    [SerializeField, Min(0.01f)] private float probeScaleAtTip = 6f;

    private Interactable attachedProbe;

    public float ProbeReach => probeReach;
    public bool HasProbe => attachedProbe != null;
    public WaterProbe Probe => attachedProbe != null ? attachedProbe.GetComponentInChildren<WaterProbe>() : null;

    public bool CanAttach(Interactable candidate) =>
        !HasProbe
        && tip != null
        && candidate != null
        && candidate.Type == InteractableType.Probe
        && !candidate.IsHeld;

    public bool AttachProbe(Interactable probe)
    {
        if (!CanAttach(probe)) return false;

        // Como trigger la sonda no empuja nada, pero WaterProbe sigue detectando el agua.
        probe.Hold(tip, Interactable.ColliderMode.Trigger, probeScaleAtTip);
        attachedProbe = probe;
        return true;
    }

    public void ReleaseProbe()
    {
        if (!HasProbe) return;
        attachedProbe.Release();
        attachedProbe = null;
    }
}