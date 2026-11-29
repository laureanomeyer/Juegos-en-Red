// HandsHolder.cs (en el jugador, con un hijo "HoldPoint" frente a la cámara, algo bajo)
using System.Collections;
using UnityEngine;

public class HandsHolder : MonoBehaviour
{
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

    [Header("Posición segura (opcional)")]
    [Tooltip("APAGADO = el objeto sigue exactamente al HoldPoint, como en el sistema original. " +
             "Encendido = además se mantiene lejos del cuerpo y sobre el piso al mirar hacia abajo.")]
    [SerializeField] bool keepAwayFromBody = false;
    [Tooltip("Distancia horizontal mínima entre el jugador y el objeto. Subirla con objetos grandes")]
    [SerializeField] float minHorizontalDistance = 1.2f;
    [Tooltip("Altura mínima del objeto sobre los pies del jugador")]
    [SerializeField] float minHeightAboveFeet = 0.7f;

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

    void Awake()
    {
        // Todos los colliders del jugador (el CharacterController y cualquier otro en sus hijos),
        // sin depender de que estén cargados a mano en el Inspector
        playerColliders = transform.root.GetComponentsInChildren<Collider>(true);
    }

    public void PickUp(IPickable pickable)
    {
        if (IsHolding) return;
        _held = pickable;
        _rb = pickable.Body;
        _heldColliders = _rb.GetComponentsInChildren<Collider>();
        playerColliders = transform.root.GetComponentsInChildren<Collider>(true);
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
        // del jugador (por ejemplo mirando hacia abajo), reactivarla de golpe lo expulsa
        // con una fuerza enorme y deja al jugador trabado. Se reactiva cuando ya no se superponen.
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

        rb.linearVelocity = holdPoint.forward * speed;
        rb.angularVelocity = Random.onUnitSphere * throwSpin * charge01;
    }

    void FixedUpdate()
    {
        if (!IsHolding) return;

        Vector3 target = keepAwayFromBody ? GetSafeTarget() : holdPoint.position;
        Vector3 toTarget = target - _rb.position;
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
        Quaternion delta = holdPoint.rotation * Quaternion.Inverse(_rb.rotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        if (Mathf.Abs(angle) > 0.01f && axis.sqrMagnitude > 0.001f)
            _rb.angularVelocity = axis.normalized * (angle * Mathf.Deg2Rad * rotationStrength * heavy);
    }

    // El HoldPoint sigue a la cámara; al mirar hacia abajo quedaría debajo (o dentro) del jugador.
    // Acá se corrige: el objeto siempre queda a una distancia mínima del cuerpo y por encima del piso.
    Vector3 GetSafeTarget()
    {
        Vector3 target = holdPoint.position;
        if (playerColliders == null || playerColliders.Length == 0 || playerColliders[0] == null) return target;

        Bounds body = playerColliders[0].bounds;
        for (int i = 1; i < playerColliders.Length; i++)
            if (playerColliders[i] != null) body.Encapsulate(playerColliders[i].bounds);

        Vector3 flat = target - body.center;
        flat.y = 0f;

        if (flat.magnitude < minHorizontalDistance)
        {
            Vector3 dir = flat.sqrMagnitude > 0.0001f ? flat.normalized : transform.forward;
            target.x = body.center.x + dir.x * minHorizontalDistance;
            target.z = body.center.z + dir.z * minHorizontalDistance;
        }

        target.y = Mathf.Max(target.y, body.min.y + minHeightAboveFeet);
        return target;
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
