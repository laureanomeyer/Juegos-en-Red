using System;
using System.Collections.Generic;
using UnityEngine;

// GAME LOOP. Puzzle del laberinto con trampas invisibles. Tiene dos etapas:
//   Etapa 0: un jugador recorre el laberinto 1 guiado por el otro (que ve el mapa y tiene el botón).
//   Etapa 1: llegó a la meta 1 -> se abren las First Stage Doors (la entrada del laberinto 2)
//            y se invierten los roles.
//   Etapa 2: llegó a la meta 2 -> resuelto, se abren las Doors de PuzzleBase.
// Las etapas solo avanzan, nunca vuelven atrás (salvo un reinicio de partida).
public class MazePuzzle : PuzzleBase
{
    const int GoalCount = 2;

    [Tooltip("Puertas de la ESCENA (IDoor) que se abren al terminar el PRIMER laberinto, " +
             "ej: la entrada del segundo laberinto")]
    [SerializeField] GameObject[] firstStageDoors;

    [Header("Estado (solo lectura)")]
    [SerializeField] int stageView;

    IDoor[] _firstStageDoors = Array.Empty<IDoor>();

    public int Stage { get; private set; }

    // Del juego hacia la red: "se llegó a esta meta". Si nadie lo escucha (sin red) se aplica directo.
    public event Action<int> GoalReachedRequested;

    protected override void Awake()
    {
        base.Awake();

        var found = new List<IDoor>();
        foreach (var go in firstStageDoors)
        {
            if (go == null) continue;
            if (go.TryGetComponent<IDoor>(out var door)) found.Add(door);
            else Debug.LogError($"[MazePuzzle] '{go.name}' en First Stage Doors no tiene ningún componente IDoor.", this);
        }
        _firstStageDoors = found.ToArray();
    }

    // Lo llama MazeGoal
    public void ReachGoal(int goalIndex)
    {
        if (goalIndex != Stage) return;   // meta fuera de orden, o ya contada

        if (GoalReachedRequested != null) GoalReachedRequested(goalIndex);
        else ApplyStage(goalIndex + 1);
    }

    // Lo llama la red, igual en todos los clientes
    public void ApplyStage(int stage)
    {
        stage = Mathf.Clamp(stage, 0, GoalCount);
        if (Stage == stage) return;

        Stage = stage;
        stageView = stage;

        foreach (var door in _firstStageDoors) door.SetOpen(stage >= 1);
        SetSolved(stage >= GoalCount);
    }
}