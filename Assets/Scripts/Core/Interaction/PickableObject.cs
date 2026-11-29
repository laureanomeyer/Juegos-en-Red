using UnityEngine;

// Ahora es extensible: PaintingObject y otros tipos de agarrables heredan de acá.
[RequireComponent(typeof(Rigidbody))]
public class PickableObject : MonoBehaviour, IPickable
{
    [SerializeField] string prompt = "Agarrar [E]";
    [SerializeField, Range(0f, 1f)] float weight = 0.3f;

    UseLock _lock;          // opcional: si no está, el objeto nunca queda bloqueado
    HandsHolder _holder;    // quién lo tiene en la mano (solo el jugador local)

    // Para las clases hijas (WeightCube, etc.): el mismo candado, sin declarar otro campo
    protected UseLock Lock => _lock;



    public Rigidbody Body { get; private set; }
    public string Prompt => prompt;
    public float Weight => weight;

    // true solo en el cliente del jugador que lo tiene en la mano
    public bool IsHeld => _holder != null;

    protected virtual void Awake()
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
    public virtual bool CanPickUp(HandsHolder holder) => _lock == null || !_lock.LockedByOther;

    public virtual void OnPickedUp(HandsHolder holder)
    {
        _holder = holder;
        if (_lock != null) _lock.NotifyUseStarted();
    }

    public virtual void OnDropped(HandsHolder holder)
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
