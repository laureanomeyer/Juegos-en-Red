using System;
using UnityEngine;

public class UseLock : MonoBehaviour
{
    public bool LockedByOther { get; private set; }
    public event Action<bool> LockedByOtherChanged;
    public event Action LocalUseStarted;
    public event Action LocalUseEnded;
    public event Action LocalUseRejected;

    public void NotifyUseStarted() => LocalUseStarted?.Invoke();
    public void NotifyUseEnded() => LocalUseEnded?.Invoke();

    public void SetLockedByOther(bool value)
    {
        if (LockedByOther == value) return;
        LockedByOther = value;
        LockedByOtherChanged?.Invoke(value);
    }

    public void RejectLocalUse() => LocalUseRejected?.Invoke();
}
