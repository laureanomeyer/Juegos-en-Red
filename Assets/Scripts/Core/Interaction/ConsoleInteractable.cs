using UnityEngine;
using UnityEngine.InputSystem;

public class ConsoleInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] GameObject uiPanel;
    [SerializeField] string prompt = "Usar consola [E]";

    Interactor _user;
    bool _inUse;   // true mientras la consola está abierta (aunque el Interactor se destruya)
    UseLock _lock;

    public string Prompt => prompt;

    public bool CanInteract(Interactor who) =>
        _user == null && (_lock == null || !_lock.LockedByOther);

    void Awake() => _lock = GetComponent<UseLock>();

    void OnEnable()
    {
        if (_lock != null) _lock.LocalUseRejected += Close;
    }

    void OnDisable()
    {
        if (_lock != null) _lock.LocalUseRejected -= Close;
    }

    public void Interact(Interactor who)
    {
        _user = who;
        _inUse = true;
        uiPanel.SetActive(true);
        who.LockInput(true);
        who.InteractWhileLocked += Close;

        if (_lock != null) _lock.NotifyUseStarted();
    }

    public void Close()
    {
        if (_user == null) return;

        uiPanel.SetActive(false);
        _user.InteractWhileLocked -= Close;
        _user.LockInput(false);
        _user = null;
        _inUse = false;

        if (_lock != null) _lock.NotifyUseEnded();
    }

    void Update()
    {
        // Si el jugador se cae con la consola abierta, Photon destruye su Player (y su Interactor).
        // _user pasa a ser null y Close() ya no puede cerrar nada: el panel quedaría abierto.
        // Acá lo detectamos y la cerramos a mano.
        if (_inUse && _user == null)
        {
            _inUse = false;
            uiPanel.SetActive(false);
            if (_lock != null) _lock.NotifyUseEnded();
            return;
        }

        if (_user != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }
}
