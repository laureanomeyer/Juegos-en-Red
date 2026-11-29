using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Interactor : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] float range = 3f;
    [SerializeField] float pickupRange = 6f;
    [SerializeField] LayerMask mask = ~0;
    [SerializeField] InputActionReference interactAction;
    [SerializeField] HandsHolder hands;


    bool _consoleLocked;
    public bool InputLocked => _consoleLocked || UIState.IsAnyOpen;
    public string CurrentPrompt { get; private set; }

    public event Action<bool> InputLockChanged;

    IInteractable _interactable;
    IPickable _pickable;

    void OnEnable()
    {
        interactAction.action.Enable();
        interactAction.action.performed += OnInteracted;
    }

    void OnDisable()
    {
        interactAction.action.performed -= OnInteracted;
    }

    void Update()
    {
        _interactable = null; _pickable = null; CurrentPrompt = null;
        if (InputLocked) return;

        float maxRange = Mathf.Max(range, pickupRange);

        if (Physics.Raycast(cam.transform.position, cam.transform.forward,
                out var hit, maxRange, mask, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance <= range)
            {
                var inter = hit.collider.GetComponentInParent<IInteractable>();
                if (inter != null && inter.CanInteract(this))
                {
                    _interactable = inter;
                    CurrentPrompt = inter.Prompt;
                    return;
                }
            }

            if (!hands.IsHolding && hit.distance <= pickupRange)
            {
                var pick = hit.collider.GetComponentInParent<IPickable>();
                if (pick != null && pick.CanPickUp(hands))
                {
                    _pickable = pick;
                    CurrentPrompt = pick.Prompt;
                }
            }
        }
    }

    void OnInteracted(InputAction.CallbackContext _)
    {
        if (InputLocked) { InteractWhileLocked?.Invoke(); return; }
        if (_interactable != null) _interactable.Interact(this);
        else if (hands.IsHolding) hands.Drop();
        else if (_pickable != null) hands.PickUp(_pickable);
    }

    public void LockInput(bool locked)
    {
        if (_consoleLocked == locked) return;   // evita abrir dos veces y desbalancear el contador
        _consoleLocked = locked;

        if (locked) UIState.Open(); else UIState.Close();
        InputLockChanged?.Invoke(locked);
    }

    void OnDestroy()
    {
        if (_consoleLocked) UIState.Close();
    }

    public event Action InteractWhileLocked;


}