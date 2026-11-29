using UnityEngine;
using UnityEngine.InputSystem;

// Va en el Player. Tap en Drop = soltar. Mantener Drop = cargar y lanzar al soltar.
public class ThrowController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] InputActionReference dropAction;
    [SerializeField] HandsHolder hands;
    [SerializeField] Interactor interactor;   // para respetar el bloqueo de input (consolas)

    [Header("Carga")]
    [Tooltip("Si soltás la tecla antes de este tiempo, solo se suelta el objeto sin lanzarlo")]
    [SerializeField] float tapThreshold = 0.2f;
    [Tooltip("Segundos de carga para llegar a la fuerza máxima (contados desde el tap)")]
    [SerializeField] float maxChargeTime = 1.5f;

    float _heldTime;
    bool _charging;

    // La UI lee estas dos propiedades
    public bool IsCharging => _charging && _heldTime > tapThreshold;
    public float Charge01 =>
        Mathf.Clamp01((_heldTime - tapThreshold) / Mathf.Max(0.01f, maxChargeTime - tapThreshold));

    /* Sistema de arrojado de objetos. no lo usamos por ahora
   
    void OnEnable() => dropAction.action.Enable();

    void Update()
    {
        bool locked = interactor != null && interactor.InputLocked;

        // Sin objeto en mano (o con una consola abierta) se cancela cualquier carga
        if (locked || !hands.IsHolding) { Cancel(); return; }

        var action = dropAction.action;

        if (action.WasPressedThisFrame())
        {
            _charging = true;
            _heldTime = 0f;
        }

        if (!_charging) return;

        if (action.IsPressed()) _heldTime += Time.deltaTime;

        if (action.WasReleasedThisFrame())
        {
            if (_heldTime < tapThreshold) hands.Drop();
            else hands.Throw(Charge01);
            Cancel();
        }
    }

    void Cancel()
    {
        _charging = false;
        _heldTime = 0f;
    }
    */
}
