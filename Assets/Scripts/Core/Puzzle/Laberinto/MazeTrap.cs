using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MazeTrap : MonoBehaviour
{
    MazeTrapGroup _group;
    NewPlayerMovement _localInside;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake()
    {
        _group = GetComponentInParent<MazeTrapGroup>();
        if (_group == null)
            Debug.LogError($"[MazeTrap] '{name}' no está debajo de un MazeTrapGroup.", this);
    }

    void OnEnable()
    {
        if (_group != null) _group.DisabledChanged += HandleDisabledChanged;
    }

    void OnDisable()
    {
        if (_group != null) _group.DisabledChanged -= HandleDisabledChanged;
        _localInside = null;
    }

    void OnTriggerEnter(Collider other)
    {
        if (_group == null) return;

        var player = GetLocalPlayer(other);
        if (player == null) return;

        _localInside = player;
        if (!_group.IsDisabled) Catch();
    }

    void OnTriggerExit(Collider other)
    {
        if (_localInside != null && GetLocalPlayer(other) == _localInside) _localInside = null;
    }

    void HandleDisabledChanged(bool disabled)
    {
        if (!disabled && _localInside != null) Catch();
    }

    void Catch()
    {
        var player = _localInside;
        _localInside = null;
        _group.Catch(player);
    }

    public static NewPlayerMovement GetLocalPlayer(Collider other)
    {
        if (other is not CharacterController) return null;
        var movement = other.GetComponent<NewPlayerMovement>();
        return movement != null && movement.isActiveAndEnabled ? movement : null;
    }
}