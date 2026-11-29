using System;
using UnityEngine;

// GAME LOOP. Cuadro: un agarrable que se puede encastrar en una PaintingSlot.
// Reemplaza al componente PickableObject en el prefab del cuadro (hereda de él).
// El cuadro tiene que tener UN solo collider.
public class PaintingObject : PickableObject
{
    [Tooltip("Identifica al cuadro. La pared que lo espera tiene el mismo número en Expected Painting Id")]
    [SerializeField] int id;

    public int Id => id;
    public PaintingSlot CurrentSlot { get; private set; }
    public bool IsPlaced => CurrentSlot != null;

    // Solo se disparan en el cliente del jugador que lo agarra / lo suelta.
    // Por eso la pared sabe quién tiene que proponer el encastre sin ningún chequeo extra.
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
        // Si estaba en la pared lo descongelamos ya, para que la mano lo pueda mover.
        // (El estado lógico de la pared se actualiza después, por la red.)
        if (IsPlaced) Unfreeze();

        base.OnPickedUp(holder);
        Grabbed?.Invoke(this);
    }

    public override void OnDropped(HandsHolder holder)
    {
        base.OnDropped(holder);
        Released?.Invoke(this);
    }

    // La llama la pared, en todos los clientes
    public void PlaceAt(PaintingSlot slot, Transform point)
    {
        CurrentSlot = slot;

        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        Body.interpolation = RigidbodyInterpolation.None;   // para que el salto a la pared sea instantáneo
        transform.SetPositionAndRotation(point.position, point.rotation);

        // Congelado (y no kinematic) para que PhotonRigidbodyView pueda seguir
        // sincronizándolo sin avisos de Unity.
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
