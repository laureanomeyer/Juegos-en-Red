using System;
using UnityEngine;

public class WeightCube : PickableObject
{
    [SerializeField, Range(1, 3)] int plateWeight = 1;

    public int PlateWeight => plateWeight;
    public bool IsHeldByAnyone => IsHeld || (Lock != null && Lock.LockedByOther);
    public event Action<WeightCube> HeldChanged;

    protected override void Awake()
    {
        base.Awake();   // acá PickableObject ya busca el UseLock
        if (Lock != null) Lock.LockedByOtherChanged += HandleLockedByOtherChanged;
    }

    void OnDestroy()
    {
        if (Lock != null) Lock.LockedByOtherChanged -= HandleLockedByOtherChanged;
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