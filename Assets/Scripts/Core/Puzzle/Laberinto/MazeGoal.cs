using UnityEngine;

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