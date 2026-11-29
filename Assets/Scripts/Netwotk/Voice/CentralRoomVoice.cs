using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CentralRoomVoiceZone : MonoBehaviour
{
    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        // Solo cuenta el CharacterController, para no sumar dos veces por otros colliders del cuerpo
        if (other is not CharacterController) return;
        var radio = other.GetComponentInParent<RadioPushToTalk>();
        if (radio != null) radio.EnterCentralRoom();
    }

    void OnTriggerExit(Collider other)
    {
        if (other is not CharacterController) return;
        var radio = other.GetComponentInParent<RadioPushToTalk>();
        if (radio != null) radio.ExitCentralRoom();
    }
}
