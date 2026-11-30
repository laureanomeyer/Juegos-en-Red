
using System.Collections;
using UnityEngine;

public class HandsHolder : MonoBehaviour
{
    [Tooltip("Hijo de la cámara. Su posición y rotación locales definen dónde queda el objeto respecto de la mirada")]
    [SerializeField] Transform holdPoint;
    [Tooltip("Se completa solo al iniciar con TODOS los colliders del jugador (CharacterController y los de sus hijos). No hace falta cargarlo.")]
    [SerializeField] Collider[] playerColliders;
    [Tooltip("Muestra en consola con cuántos colliders del jugador se ignora el objeto al agarrarlo")]
    [SerializeField] bool debugLogs;
    [SerializeField] float followStrength = 25f;
    [SerializeField] float maxSpeed = 15f;
    [SerializeField] float rotationStrength = 15f;
    [SerializeField] float breakDistance = 2.5f;
    [SerializeField] float minSpeedMultiplier = 0.5f;
    [SerializeField] float arriveDistance = 0.6f;
    [SerializeField] float arriveTimeout = 2f;

    [Header("Inclinación de la mano")]
    [Tooltip("El objeto sigue la mirada, pero sin inclinarse más allá de los límites de abajo. " +
             "Así no se pega a la cámara ni queda bajo los pies al mirar casi vertical.")]
    [SerializeField] bool limitPitch = true;
    [Tooltip("Grados máximos hacia abajo que sigue la mirada")]
    [SerializeField, Range(0f, 89f)] float maxLookDown = 45f;
    [Tooltip("Grados máximos hacia arriba que sigue la mirada")]
    [SerializeField, Range(0f, 89f)] float maxLookUp = 60f;

    [Header("Lanzamiento")]
    [SerializeField] float minThrowSpeed = 4f;
    [SerializeField] float maxThrowSpeed = 18f;
    [SerializeField, Range(0f, 1f)] float heavyThrowFactor = 0.35f;
    [SerializeField] float throwSpin = 3f;

    public bool IsHolding => _held != null;
    public IPickable Held => _held;

    bool _arrived;
    float _pickupTime;

    public float SpeedMultiplier =>
        _held == null ? 1f : Mathf.Lerp(1f, minSpeedMultiplier, _held.Weight);

    IPickable _held;
    Rigidbody _rb;
    Collider[] _heldColliders;
    Transform _cam;

    void Awake()
    {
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

        StartCoroutine(RestoreCollisionWhenClear(rb, colliders));
    }

    public void Throw(float charge01)
    {
        if (!IsHolding) return;

        Rigidbody rb = _rb;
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

        GetHoldPose(out Vector3 targetPosition, out Quaternion targetRotation);

        Vector3 toTarget = targetPosition - _rb.position;
        float dist = toTarget.magnitude;

        if (!_arrived && dist < arriveDistance) _arrived = true;
        if (_arrived && dist > breakDistance) { Drop(); return; }
        if (!_arrived && Time.time - _pickupTime > arriveTimeout) { Drop(); return; }

        float heavy = Mathf.Lerp(1f, 0.25f, _held.Weight);

        Vector3 desiredVel = toTarget * followStrength * heavy;
        _rb.linearVelocity = Vector3.ClampMagnitude(desiredVel, maxSpeed);

        Quaternion delta = targetRotation * Quaternion.Inverse(_rb.rotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        if (Mathf.Abs(angle) > 0.01f && axis.sqrMagnitude > 0.001f)
            _rb.angularVelocity = axis.normalized * (angle * Mathf.Deg2Rad * rotationStrength * heavy);
    }

    void GetHoldPose(out Vector3 position, out Quaternion rotation)
    {
        if (!limitPitch || _cam == null)
        {
            position = holdPoint.position;
            rotation = holdPoint.rotation;
            return;
        }

        float pitch = Mathf.DeltaAngle(0f, _cam.eulerAngles.x);
        pitch = Mathf.Clamp(pitch, -maxLookUp, maxLookDown);

        Quaternion look = Quaternion.Euler(pitch, _cam.eulerAngles.y, 0f);

        Vector3 offset = Vector3.Scale(holdPoint.localPosition, _cam.lossyScale);

        position = _cam.position + look * offset;
        rotation = look * holdPoint.localRotation;
    }

    IEnumerator RestoreCollisionWhenClear(Rigidbody rb, Collider[] objectColliders)
    {
        while (true)
        {
            yield return new WaitForFixedUpdate();

            if (rb == null) yield break;
            if (IsHolding && _rb == rb) yield break;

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
