using System;
using UnityEngine;

// GAME LOOP. Las trampas invisibles de UN laberinto y su estado "apagadas por un rato".
// Va en un objeto PADRE de las trampas: cada MazeTrap hija lo encuentra sola.
// No sabe nada de red: la capa de red escucha DisableRequested y responde con ApplyDisabled().
// Sin Update: el "volver a prender" es un Invoke que corre solo mientras están apagadas.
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

    // El botón solo se ofrece si se puede apretar (la capa de red igual lo vuelve a validar)
    public bool CanRequestDisable => !IsDisabled && Time.time >= _rearmTime + cooldown;

    // true = se apagaron, false = se prendieron. Para feedback (luz del botón, sonido) y para las trampas.
    public event Action<bool> DisabledChanged;

    // Del juego hacia la red. Si nadie la escucha (sin red) se aplica directo.
    public event Action DisableRequested;

    // Feedback opcional: sonido, flash en pantalla, etc.
    public event Action<NewPlayerMovement> PlayerCaught;

    float _rearmTime = float.NegativeInfinity;

    // Lo llama el botón
    public void RequestDisable()
    {
        if (!CanRequestDisable) return;

        if (DisableRequested != null) DisableRequested();   // con red: decide el Master
        else ApplyDisabled(disableDuration);                // sin red: directo
    }

    // Lo llama la red (en todos los clientes) con el tiempo que FALTA, ya descontado el lag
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
        DisabledChanged?.Invoke(false);   // las trampas revisan si el jugador quedó parado encima
    }

    void OnDisable()
    {
        CancelInvoke(nameof(Rearm));
        IsDisabled = false;
        isDisabledView = false;
    }

    // Lo llama MazeTrap cuando el jugador LOCAL la pisa estando activa
    public void Catch(NewPlayerMovement player)
    {
        Transform p = RespawnPoint;
        player.Teleport(p.position, Quaternion.Euler(0f, p.eulerAngles.y, 0f));
        PlayerCaught?.Invoke(player);
    }
}