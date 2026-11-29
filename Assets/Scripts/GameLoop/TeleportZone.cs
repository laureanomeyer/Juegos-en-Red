using UnityEngine;


[RequireComponent(typeof(Collider))]
public class TeleportZone : MonoBehaviour
{
    [Tooltip("Adónde lleva. Solo se usa su rotación en Y")]
    [SerializeField] Transform destination;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (destination == null) return;

        var player = MazeTrap.GetLocalPlayer(other);   // solo el jugador que controlo yo
        if (player == null) return;

        player.Teleport(destination.position, Quaternion.Euler(0f, destination.eulerAngles.y, 0f));
    }
}