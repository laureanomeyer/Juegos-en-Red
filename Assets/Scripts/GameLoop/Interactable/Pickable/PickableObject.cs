using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PickableObject : MonoBehaviour, IPickable
{
    [SerializeField] string prompt = "Agarrar [E]";
    [SerializeField, Range(0f, 1f)] float weight = 0.3f;

    UseLock _lock;          // opcional: si no está, el objeto nunca queda bloqueado
    HandsHolder _holder;    // quién lo tiene en la mano (solo el jugador local)

    public Rigidbody Body { get; private set; }
    public string Prompt => prompt;
    public float Weight => weight;

    void Awake()
    {
        Body = GetComponent<Rigidbody>();
        _lock = GetComponent<UseLock>();
    }

    void OnEnable()
    {
        if (_lock != null) _lock.LocalUseRejected += HandleRejected;
    }

    void OnDisable()
    {
        if (_lock != null) _lock.LocalUseRejected -= HandleRejected;
    }

    // Si otro jugador lo tiene agarrado, no se puede agarrar
    public bool CanPickUp(HandsHolder holder) => _lock == null || !_lock.LockedByOther;

    public void OnPickedUp(HandsHolder holder)
    {
        _holder = holder;
        if (_lock != null) _lock.NotifyUseStarted();
    }

    public void OnDropped(HandsHolder holder)
    {
        _holder = null;
        if (_lock != null) _lock.NotifyUseEnded();
    }

    // El servidor dio el objeto a otro jugador (carrera): lo soltamos
    void HandleRejected()
    {
        if (_holder != null) _holder.Drop();
    }
}
