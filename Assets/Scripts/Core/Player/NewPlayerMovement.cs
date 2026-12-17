using Unity.Services.RemoteConfig;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class NewPlayerMovement : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] InputActionReference moveAction;
    [SerializeField] InputActionReference jumpAction;
    [SerializeField] InputActionReference sprintAction;

    [Header("Referencias")]
    [SerializeField] Interactor interactor;
    [SerializeField] HandsHolder hands;

    [Header("Velocidad")]
    private const float DEFAULT_WALK_SPEED = 4f;
    private const float DEFAULT_SPRINT_SPEED = 7f;
    private float walkSpeed = DEFAULT_WALK_SPEED;
    private float sprintSpeed = DEFAULT_SPRINT_SPEED;
    [SerializeField] float acceleration = 12f;
    [SerializeField] float airControl = 0.4f;

    [Header("Salto y gravedad")]
    [SerializeField] float jumpHeight = 1.2f;
    [SerializeField] float gravity = -20f;
    [SerializeField] float coyoteTime = 0.12f;

    [Header("Cargando objetos")]
    [Tooltip("Si es true, no se puede correr mientras llevás algo en las manos")]
    [SerializeField] bool noSprintWhileHolding = true;
    [Tooltip("Qué tanto reduce el salto un objeto pesado (0 = nada, 1 = muy pesado no salta)")]
    [SerializeField, Range(0f, 1f)] float heavyJumpPenalty = 0.5f;

    CharacterController _cc;
    Vector3 _horizontalVel;
    float _verticalVel;
    float _lastGroundedTime;
    public float HorizontalSpeed => _horizontalVel.magnitude;
    public bool IsGrounded { get; private set; }

    void Awake()
    {
        _cc = GetComponent<CharacterController>();

        // Al reconectarse, Photon vuelve a crear el Player: este Awake corre DESPUÉS de que
        // Remote Config ya terminó de descargar, así que FetchCompleted no vuelve a llegar.
        // Por eso leemos la config que ya está en memoria ahora mismo, y además nos suscribimos
        // por si la descarga todavía no terminó (primer spawn).
        LeerVelocidad();
        RemoteConfigService.Instance.FetchCompleted += AplicarVelocidad;
    }

    void OnDestroy()
    {
        // Sin esto, el Player destruido al caerse queda suscripto y la próxima descarga
        // de Remote Config intenta usar un objeto que ya no existe.
        RemoteConfigService.Instance.FetchCompleted -= AplicarVelocidad;
    }

    void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();
        sprintAction.action.Enable();
    }

    void Update()
    {
        bool locked = interactor != null && interactor.InputLocked;

        Vector2 input = locked ? Vector2.zero : Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
        bool wantsSprint = !locked && sprintAction.action.IsPressed()
                           && !(noSprintWhileHolding && hands != null && hands.IsHolding);

        float speed = wantsSprint ? sprintSpeed : walkSpeed;
        if (hands != null) speed *= hands.SpeedMultiplier;

        Vector3 wishDir = (transform.right * input.x + transform.forward * input.y) * speed;

        bool grounded = _cc.isGrounded;
        IsGrounded = grounded;
        if (grounded) _lastGroundedTime = Time.time;

        float accel = acceleration * (grounded ? 1f : airControl);
        _horizontalVel = Vector3.MoveTowards(_horizontalVel, wishDir, accel * Time.deltaTime * Mathf.Max(speed, 1f));

        if (grounded && _verticalVel < 0f) _verticalVel = -2f;

        bool canJump = Time.time - _lastGroundedTime <= coyoteTime;
        if (!locked && canJump && jumpAction.action.WasPressedThisFrame())
        {
            float penalty = hands != null && hands.IsHolding
                ? 1f - hands.Held.Weight * heavyJumpPenalty
                : 1f;
            _verticalVel = Mathf.Sqrt(jumpHeight * penalty * -2f * gravity);
            _lastGroundedTime = -999f;
        }

        _verticalVel += gravity * Time.deltaTime;

        Vector3 motion = _horizontalVel + Vector3.up * _verticalVel;
        _cc.Move(motion * Time.deltaTime);
    }

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        if (hands != null && hands.IsHolding) hands.Drop();

        _cc.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        _cc.enabled = true;

        _horizontalVel = Vector3.zero;
        _verticalVel = 0f;
    }
    void AplicarVelocidad(ConfigResponse response) => LeerVelocidad();

    void LeerVelocidad()
    {
        var config = RemoteConfigService.Instance.appConfig;
        if (config == null) return; // todavía no hay config: quedan los valores por defecto

        walkSpeed = config.GetFloat("General_Speed", DEFAULT_WALK_SPEED);
        sprintSpeed = config.GetFloat("Sprint_Speed", DEFAULT_SPRINT_SPEED);
    }
}