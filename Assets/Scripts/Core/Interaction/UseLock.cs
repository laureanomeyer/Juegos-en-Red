using System;
using UnityEngine;

// GAME LOOP. "Candado de uso" de un objeto (agarrable o consola). Es la costura entre
// el juego y la red: el juego avisa cuándo el jugador local empieza o termina de usarlo,
// y la capa de red le dice si OTRO jugador lo está usando. No sabe nada de Photon.
//
// Va en el mismo objeto que PickableObject / ConsoleInteractable.
// Si falta, esos scripts funcionan igual (sin candado), útil para probar sin red.
public class UseLock : MonoBehaviour
{
    // true mientras otro jugador lo está usando: CanPickUp / CanInteract devuelven false
    public bool LockedByOther { get; private set; }

    // Para feedback visual (resaltado, ícono de "ocupado", etc.)
    public event Action<bool> LockedByOtherChanged;

    // Del juego hacia la red
    public event Action LocalUseStarted;
    public event Action LocalUseEnded;

    // De la red hacia el juego: el servidor dijo que no, hay que cortar el uso local
    public event Action LocalUseRejected;

    // --- Lo llama el objeto del juego ---
    public void NotifyUseStarted() => LocalUseStarted?.Invoke();
    public void NotifyUseEnded() => LocalUseEnded?.Invoke();

    // --- Lo llama la capa de red ---
    public void SetLockedByOther(bool value)
    {
        if (LockedByOther == value) return;
        LockedByOther = value;
        LockedByOtherChanged?.Invoke(value);
    }

    public void RejectLocalUse() => LocalUseRejected?.Invoke();
}
