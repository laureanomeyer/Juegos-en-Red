using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] InputActionReference lookAction;

    [Header("Referencias")]
    [SerializeField] Transform playerBody;
    [SerializeField] Transform cameraPivot;
    [SerializeField] Interactor interactor;

    [Header("Ajustes")]
    [SerializeField] float sensitivity = 0.12f;
    [SerializeField] float minPitch = -85f;
    [SerializeField] float maxPitch = 85f;

    float _pitch;
    public float Pitch => _pitch;

    void OnEnable() => lookAction.action.Enable();
    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        var a = lookAction.action;

    }

    void LateUpdate()
    {
        if (interactor != null && interactor.InputLocked) return;

        Vector2 delta = lookAction.action.ReadValue<Vector2>() * sensitivity;

        if (delta != Vector2.zero)

            _pitch = Mathf.Clamp(_pitch - delta.y, minPitch, maxPitch);
        cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        playerBody.Rotate(Vector3.up * delta.x, Space.Self);
    }
}