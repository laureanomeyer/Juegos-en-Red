using UnityEngine;

public interface IPickable
{
    Rigidbody Body { get; }
    string Prompt { get; }
    float Weight { get; }
    bool CanPickUp(HandsHolder holder);
    void OnPickedUp(HandsHolder holder);
    void OnDropped(HandsHolder holder);
}