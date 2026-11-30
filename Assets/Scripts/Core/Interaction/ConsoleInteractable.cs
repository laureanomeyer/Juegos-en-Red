using UnityEngine;
using UnityEngine.InputSystem;

public class ConsoleInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] GameObject uiPanel;
    [SerializeField] string prompt = "Usar consola [E]";

    Interactor _user;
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

        if (_lock != null) _lock.NotifyUseEnded();
    }

    void Update()
    {
        if (_user != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }
}
