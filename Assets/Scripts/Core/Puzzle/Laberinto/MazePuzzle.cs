using System;
using System.Collections.Generic;
using UnityEngine;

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

    public void ReachGoal(int goalIndex)
    {
        if (goalIndex != Stage) return;

        if (GoalReachedRequested != null) GoalReachedRequested(goalIndex);
        else ApplyStage(goalIndex + 1);
    }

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