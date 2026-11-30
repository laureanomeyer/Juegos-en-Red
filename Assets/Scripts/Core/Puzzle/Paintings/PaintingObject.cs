using System;
using UnityEngine;
using UnityEngine.Serialization;

public class PaintingObject : PickableObject
{
    [Tooltip("Clave de Remote Config con el id de este cuadro")]
    [SerializeField] string idKey;
    [FormerlySerializedAs("id")]
    [SerializeField] int fallbackId;

    public int Id => RemoteIds.Get(idKey, fallbackId);
    public PaintingSlot CurrentSlot { get; private set; }
    public bool IsPlaced => CurrentSlot != null;

    public event Action<PaintingObject> Grabbed;
    public event Action<PaintingObject> Released;

    RigidbodyConstraints _freeConstraints;
    bool _freeGravity;

    protected override void Awake()
    {
        base.Awake();
        _freeConstraints = Body.constraints;
        _freeGravity = Body.useGravity;
    }

    public override void OnPickedUp(HandsHolder holder)
    {
        if (IsPlaced) Unfreeze();

        base.OnPickedUp(holder);
        Grabbed?.Invoke(this);
    }

    public override void OnDropped(HandsHolder holder)
    {
        base.OnDropped(holder);
        Released?.Invoke(this);
    }

    public void PlaceAt(PaintingSlot slot, Transform point)
    {
        CurrentSlot = slot;

        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        Body.interpolation = RigidbodyInterpolation.None;   
        transform.SetPositionAndRotation(point.position, point.rotation);

        Body.useGravity = false;
        Body.constraints = RigidbodyConstraints.FreezeAll;
    }

    public void Unplace(PaintingSlot slot)
    {
        if (CurrentSlot != slot) return;
        CurrentSlot = null;
        Unfreeze();
    }

    void Unfreeze()
    {
        Body.constraints = _freeConstraints;
        Body.useGravity = _freeGravity;
    }
}