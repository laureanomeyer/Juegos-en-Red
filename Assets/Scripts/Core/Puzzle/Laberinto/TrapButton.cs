using UnityEngine;

// GAME LOOP. Botón que apaga por un momento las trampas de un laberinto.
// Está del lado del jugador que GUÍA (junto al mapa), no en el laberinto que apaga.
public class TrapButton : MonoBehaviour, IInteractable
{
    [Tooltip("Las trampas que apaga este botón (las del laberinto del COMPAÑERO)")]
    [SerializeField] MazeTrapGroup traps;
    [SerializeField] string prompt = "Apagar trampas [E]";

    [Header("Feedback (opcional)")]
    [Tooltip("Objeto que se prende mientras las trampas están apagadas (una luz, un emissive, etc.)")]
    [SerializeField] GameObject activeIndicator;

    public string Prompt => prompt;

    // Mientras están apagadas o en cooldown el cartel no aparece: así se nota que no se puede apretar
    public bool CanInteract(Interactor who) => traps != null && traps.CanRequestDisable;

    public void Interact(Interactor who) => traps.RequestDisable();

    void OnEnable()
    {
        if (traps == null)
        {
            Debug.LogError($"[TrapButton] '{name}' no tiene un MazeTrapGroup asignado.", this);
            return;
        }

        traps.DisabledChanged += HandleDisabledChanged;
        HandleDisabledChanged(traps.IsDisabled);
    }

    void OnDisable()
    {
        if (traps != null) traps.DisabledChanged -= HandleDisabledChanged;
    }

    void HandleDisabledChanged(bool disabled)
    {
        if (activeIndicator != null) activeIndicator.SetActive(disabled);
    }
}