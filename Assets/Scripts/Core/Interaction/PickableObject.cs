using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PickableObject : MonoBehaviour, IPickable
{
    [SerializeField] string prompt = "Agarrar [E]";
    [SerializeField, Range(0f, 1f)] float weight = 0.3f;

    UseLock _lock;
    HandsHolder _holder;
    protected UseLock Lock => _lock;



    public Rigidbody Body { get; private set; }
    public string Prompt => prompt;
    public float Weight => weight;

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

    void HandleRejected()
    {
        if (_holder != null) _holder.Drop();
    }
}
