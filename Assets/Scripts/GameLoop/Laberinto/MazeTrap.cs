using UnityEngine;

// GAME LOOP. Trampa invisible del laberinto: un collider Is Trigger, sin malla visible para los jugadores.
// Va como hija (directa o no) de un MazeTrapGroup.
//
// Solo reacciona al jugador LOCAL: en los jugadores remotos el CharacterController y el
// NewPlayerMovement están apagados (PlayerOnlineBootstraper), así que nunca pasan este filtro.
// Cada cliente decide sobre su propio jugador; la red solo sincroniza CUÁNDO están apagadas.
[RequireComponent(typeof(Collider))]
public class MazeTrap : MonoBehaviour
{
    MazeTrapGroup _group;
    NewPlayerMovement _localInside;   // el jugador local está parado sobre esta trampa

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

    // Se volvieron a prender con el jugador todavía encima: lo agarra igual
    void HandleDisabledChanged(bool disabled)
    {
        if (!disabled && _localInside != null) Catch();
    }

    void Catch()
    {
        var player = _localInside;
        _localInside = null;   // al teletransportarlo no siempre llega OnTriggerExit
        _group.Catch(player);
    }

    // Solo el CharacterController (no los colliders del cuerpo) y solo si es el jugador que controlo yo
    public static NewPlayerMovement GetLocalPlayer(Collider other)
    {
        if (other is not CharacterController) return null;
        var movement = other.GetComponent<NewPlayerMovement>();
        return movement != null && movement.isActiveAndEnabled ? movement : null;
    }
}