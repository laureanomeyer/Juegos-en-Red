using UnityEngine;

// GAME LOOP. Zona (Is Trigger) al final de un laberinto. Cuando el jugador local entra,
// avisa al MazePuzzle que se llegó a esa meta. El puzzle ignora metas fuera de orden.
[RequireComponent(typeof(Collider))]
public class MazeGoal : MonoBehaviour
{
    [SerializeField] MazePuzzle puzzle;
    [Tooltip("0 = el primer laberinto que se recorre, 1 = el segundo")]
    [SerializeField] int goalIndex;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (puzzle == null || MazeTrap.GetLocalPlayer(other) == null) return;
        puzzle.ReachGoal(goalIndex);
    }
}