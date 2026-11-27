using UnityEngine;
using UnityEngine.InputSystem;

public class ConsoleInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] GameObject uiPanel;
    [SerializeField] string prompt = "Usar consola [E]";

    Interactor _user;
    UseLock _lock;   // opcional: si no está, la consola nunca queda bloqueada

    public string Prompt => prompt;

    // Libre para vos solo si nadie la usa acá y tampoco otro jugador
    public bool CanInteract(Interactor who) =>
        _user == null && (_lock == null || !_lock.LockedByOther);

    void Awake() => _lock = GetComponent<UseLock>();

    void OnEnable()
    {
        if (_lock != null) _lock.LocalUseRejected += Close;   // carrera: el servidor la dio al otro
    }

    void OnDisable()
    {
        if (_lock != null) _lock.LocalUseRejected -= Close;
    }

    public void Interact(Interactor who)
    {
        _user = who;
        uiPanel.SetActive(true);
        who.LockInput(true);
        who.InteractWhileLocked += Close;   // E dentro de la consola = cerrar

        if (_lock != null) _lock.NotifyUseStarted();
    }

    public void Close()   // también lo conectás al botón "Exit"
    {
        if (_user == null) return;

        uiPanel.SetActive(false);
        _user.InteractWhileLocked -= Close;
        _user.LockInput(false);
        _user = null;

        if (_lock != null) _lock.NotifyUseEnded();
    }

    void Update()
    {
        if (_user != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }
}
