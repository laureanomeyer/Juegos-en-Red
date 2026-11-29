// HandsHolder.cs (en el jugador, con un hijo "HoldPoint" de la cámara, frente a ella y algo bajo)
using System.Collections;
using UnityEngine;

public class HandsHolder : MonoBehaviour
{
    [Tooltip("Hijo de la cámara. Su posición y rotación locales definen dónde queda el objeto respecto de la mirada")]
    [SerializeField] Transform holdPoint;
    [Tooltip("Se completa solo al iniciar con TODOS los colliders del jugador (CharacterController y los de sus hijos). No hace falta cargarlo.")]
    [SerializeField] Collider[] playerColliders;   // para ignorar colisión con el objeto agarrado
    [Tooltip("Muestra en consola con cuántos colliders del jugador se ignora el objeto al agarrarlo")]
    [SerializeField] bool debugLogs;
    [SerializeField] float followStrength = 25f;
    [SerializeField] float maxSpeed = 15f;
    [SerializeField] float rotationStrength = 15f;
    [SerializeField] float breakDistance = 2.5f;
    [SerializeField] float minSpeedMultiplier = 0.5f;
    [SerializeField] float arriveDistance = 0.6f;   // a esta distancia se considera "llegó a la mano"
    [SerializeField] float arriveTimeout = 2f;      // si no llega en este tiempo, se suelta

    [Header("Inclinación de la mano")]
    [Tooltip("El objeto sigue la mirada, pero sin inclinarse más allá de los límites de abajo. " +
             "Así no se pega a la cámara ni queda bajo los pies al mirar casi vertical.")]
    [SerializeField] bool limitPitch = true;
    [Tooltip("Grados máximos hacia abajo que sigue la mirada")]
    [SerializeField, Range(0f, 89f)] float maxLookDown = 45f;
    [Tooltip("Grados máximos hacia arriba que sigue la mirada")]
    [SerializeField, Range(0f, 89f)] float maxLookUp = 60f;

    [Header("Lanzamiento")]
    [SerializeField] float minThrowSpeed = 4f;     // velocidad con carga mínima
    [SerializeField] float maxThrowSpeed = 18f;    // velocidad con carga completa
    [SerializeField, Range(0f, 1f)] float heavyThrowFactor = 0.35f;  // multiplicador a peso máximo
    [SerializeField] float throwSpin = 3f;         // giro aleatorio al lanzar

    public bool IsHolding => _held != null;
    public IPickable Held => _held;

    bool _arrived;
    float _pickupTime;

    // Multiplicador para tu script de movimiento: speed *= hands.SpeedMultiplier
    public float SpeedMultiplier =>
        _held == null ? 1f : Mathf.Lerp(1f, minSpeedMultiplier, _held.Weight);

    IPickable _held;
    Rigidbody _rb;
    Collider[] _heldColliders;
    Transform _cam;   // la cámara: padre del HoldPoint

    void Awake()
    {
        // Todos los colliders del jugador (el CharacterController y cualquier otro en sus hijos),
        // sin depender de que estén cargados a mano en el Inspector
        playerColliders = transform.root.GetComponentsInChildren<Collider>(true);

        _cam = holdPoint != null ? holdPoint.parent : null;
    }

    public void PickUp(IPickable pickable)
    {
        if (IsHolding) return;
        _held = pickable;
        _rb = pickable.Body;
        _heldColliders = _rb.GetComponentsInChildren<Collider>();
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.WakeUp();
        _arrived = false;
        _pickupTime = Time.time;

        SetIgnorePlayer(_heldColliders, true);

        if (debugLogs)
            Debug.Log($"[Hands] Se ignoran {playerColliders.Length} colliders del jugador contra {_heldColliders.Length} del objeto '{_rb.name}'.", this);

        _held.OnPickedUp(this);
    }

    public void Drop()
    {
        if (!IsHolding) return;

        Rigidbody rb = _rb;
        Collider[] colliders = _heldColliders;

        _held.OnDropped(this);
        _held = null;
        _rb = null;
        _heldColliders = null;

        // La colisión con el jugador NO se reactiva todavía: si el objeto se soltó encima
        // del jugador, reactivarla de golpe lo expulsa con una fuerza enorme y deja al jugador
        // trabado. Se reactiva cuando ya no se superponen.
        StartCoroutine(RestoreCollisionWhenClear(rb, colliders));
    }

    public void Throw(float charge01)
    {
        if (!IsHolding) return;

        Rigidbody rb = _rb;          // Drop() limpia _rb, así que lo guardamos antes
        float weight = _held.Weight;
        Drop();

        float speed = Mathf.Lerp(minThrowSpeed, maxThrowSpeed, charge01)
                      * Mathf.Lerp(1f, heavyThrowFactor, weight);

        // El lanzamiento sale hacia donde mirás de verdad, sin el límite de inclinación
        rb.linearVelocity = holdPoint.forward * speed;
        rb.angularVelocity = Random.onUnitSphere * throwSpin * charge01;
    }

    void FixedUpdate()
    {
        if (!IsHolding) return;

        GetHoldPose(out Vector3 targetPosition, out Quaternion targetRotation);

        Vector3 toTarget = targetPosition - _rb.position;
        float dist = toTarget.magnitude;

        if (!_arrived && dist < arriveDistance) _arrived = true;

        // Una vez que llegó, se suelta si algo lo aleja; si nunca llega (trabado detrás de algo), también
        if (_arrived && dist > breakDistance) { Drop(); return; }
        if (!_arrived && Time.time - _pickupTime > arriveTimeout) { Drop(); return; }

        // Más peso = responde más lento = se siente pesado y se arrastra
        float heavy = Mathf.Lerp(1f, 0.25f, _held.Weight);

        Vector3 desiredVel = toTarget * followStrength * heavy;
        _rb.linearVelocity = Vector3.ClampMagnitude(desiredVel, maxSpeed);

        // Rotación suave hacia la orientación de la mano
        Quaternion delta = targetRotation * Quaternion.Inverse(_rb.rotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        if (Mathf.Abs(angle) > 0.01f && axis.sqrMagnitude > 0.001f)
            _rb.angularVelocity = axis.normalized * (angle * Mathf.Deg2Rad * rotationStrength * heavy);
    }

    // Pose a la que tiende el objeto: sigue la mirada, con la inclinación limitada.
    // Al mirar casi vertical, el objeto se queda a 45° delante tuyo en lugar de pegarse
    // a la cámara o ir a los pies (que es lo que producía el cruce visual y los choques).
    void GetHoldPose(out Vector3 position, out Quaternion rotation)
    {
        if (!limitPitch || _cam == null)
        {
            position = holdPoint.position;
            rotation = holdPoint.rotation;
            return;
        }

        // En Unity, ángulo X positivo = mirando hacia abajo
        float pitch = Mathf.DeltaAngle(0f, _cam.eulerAngles.x);
        pitch = Mathf.Clamp(pitch, -maxLookUp, maxLookDown);

        Quaternion look = Quaternion.Euler(pitch, _cam.eulerAngles.y, 0f);

        // lossyScale: si el jugador está escalado (ej: 0.5) la distancia real a la mano también lo está
        Vector3 offset = Vector3.Scale(holdPoint.localPosition, _cam.lossyScale);

        position = _cam.position + look * offset;
        rotation = look * holdPoint.localRotation;
    }

    IEnumerator RestoreCollisionWhenClear(Rigidbody rb, Collider[] objectColliders)
    {
        while (true)
        {
            yield return new WaitForFixedUpdate();

            if (rb == null) yield break;                    // el objeto ya no existe
            if (IsHolding && _rb == rb) yield break;        // lo volvieron a agarrar: sigue ignorado

            if (!OverlapsPlayer(objectColliders)) break;
        }

        SetIgnorePlayer(objectColliders, false);
    }

    bool OverlapsPlayer(Collider[] objectColliders)
    {
        foreach (var pc in playerColliders)
        {
            if (pc == null) continue;
            foreach (var c in objectColliders)
                if (c != null && pc.bounds.Intersects(c.bounds)) return true;
        }
        return false;
    }

    void SetIgnorePlayer(Collider[] objectColliders, bool ignore)
    {
        foreach (var pc in playerColliders)
        {
            if (pc == null) continue;
            foreach (var c in objectColliders)
                if (c != null) Physics.IgnoreCollision(pc, c, ignore);
        }
    }
}
