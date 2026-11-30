using System;
using UnityEngine;

public class MazeTrapGroup : MonoBehaviour
{
    [Tooltip("Adónde vuelve el jugador que pisa una trampa (normalmente la entrada del laberinto). " +
             "Que quede derecho: solo se usa su rotación en Y.")]
    [SerializeField] Transform respawnPoint;
    [Tooltip("Segundos que las trampas quedan apagadas al apretar el botón")]
    [SerializeField] float disableDuration = 1f;
    [Tooltip("Segundos de espera, desde que se vuelven a prender, antes de poder apagarlas otra vez. " +
             "Evita que el botón se spamee y las deje apagadas para siempre.")]
    [SerializeField] float cooldown = 1.5f;

    [Header("Estado (solo lectura)")]
    [SerializeField] bool isDisabledView;

    public bool IsDisabled { get; private set; }
    public float DisableDuration => disableDuration;
    public float Cooldown => cooldown;
    public Transform RespawnPoint => respawnPoint != null ? respawnPoint : transform;
    public bool CanRequestDisable => !IsDisabled && Time.time >= _rearmTime + cooldown;
    public event Action<bool> DisabledChanged;
    public event Action DisableRequested;
    public event Action<NewPlayerMovement> PlayerCaught;

    float _rearmTime = float.NegativeInfinity;

    public void RequestDisable()
    {
        if (!CanRequestDisable) return;

        if (DisableRequested != null) DisableRequested();
        else ApplyDisabled(disableDuration);
    }

    public void ApplyDisabled(float secondsRemaining)
    {
        if (secondsRemaining <= 0f) return;

        CancelInvoke(nameof(Rearm));
        Invoke(nameof(Rearm), secondsRemaining);

        if (IsDisabled) return;
        IsDisabled = true;
        isDisabledView = true;
        DisabledChanged?.Invoke(true);
    }

    void Rearm()
    {
        IsDisabled = false;
        isDisabledView = false;
        _rearmTime = Time.time;
        DisabledChanged?.Invoke(false);
    }

    void OnDisable()
    {
        CancelInvoke(nameof(Rearm));
        IsDisabled = false;
        isDisabledView = false;
    }

    public void Catch(NewPlayerMovement player)
    {
        Transform p = RespawnPoint;
        player.Teleport(p.position, Quaternion.Euler(0f, p.eulerAngles.y, 0f));
        PlayerCaught?.Invoke(player);
    }
}