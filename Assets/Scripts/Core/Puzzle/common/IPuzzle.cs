using System;

public interface IPuzzle
{
    int PuzzleId { get; }
    bool IsSolved { get; }
    event Action<IPuzzle> SolvedChanged;
}
