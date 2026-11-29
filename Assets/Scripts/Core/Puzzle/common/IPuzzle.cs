using System;

// GAME LOOP. Contrato de cualquier puzzle: tiene un ID y avisa cuando pasa a resuelto / no resuelto.
// Cualquier sistema (UI de progreso, guardado, audio...) puede escuchar SolvedChanged sin conocer
// el tipo concreto de puzzle.
public interface IPuzzle
{
    int PuzzleId { get; }
    bool IsSolved { get; }

    // Se dispara solo cuando IsSolved cambia (true o false), nunca de forma repetida
    event Action<IPuzzle> SolvedChanged;
}
