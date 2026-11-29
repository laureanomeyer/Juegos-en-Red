using System;
using UnityEngine;

public class WeightCube : PickableObject
{
    [SerializeField, Range(1, 3)] int plateWeight = 1;

    public int PlateWeight => plateWeight;
    public bool IsHeldByAnyone => IsHeld || (_lock != null && _lock.LockedByOther);
    public event Action<WeightCube> HeldChanged;

    UseLock _lock;

    protected override void Awake()
    {
        base.Awake();
        _lock = GetComponent<UseLock>();
        if (_lock != null) _lock.LockedByOtherChanged += HandleLockedByOtherChanged;
    }

    void OnDestroy()
    {
        if (_lock != null) _lock.LockedByOtherChanged -= HandleLockedByOtherChanged;
    }

    public override void OnPickedUp(HandsHolder holder)
    {
        base.OnPickedUp(holder);
        HeldChanged?.Invoke(this);
    }

    public override void OnDropped(HandsHolder holder)
    {
        base.OnDropped(holder);
        HeldChanged?.Invoke(this);
    }

    void HandleLockedByOtherChanged(bool _) => HeldChanged?.Invoke(this);
}
