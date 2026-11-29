using System.Collections.Generic;
using UnityEngine;

// GAME LOOP. Puzzle de los cuadros. Va en un objeto PADRE de las paredes: toma solos
// todos los PaintingSlot que tenga debajo en la jerarquía.
//
// Está resuelto cuando TODAS sus paredes tienen el cuadro correcto. Si un cuadro correcto
// se saca de su pared, vuelve a "no resuelto" y la puerta se cierra.
//
// Sin Updates: solo reacciona al evento CorrectChanged de cada pared, que se dispara
// únicamente cuando una pared cambia de correcta a incorrecta o al revés.
public class PaintingPuzzle : PuzzleBase
{
    PaintingSlot[] _slots;
    readonly HashSet<PaintingSlot> _correct = new HashSet<PaintingSlot>();

    protected override void Awake()
    {
        base.Awake();

        _slots = GetComponentsInChildren<PaintingSlot>(true);
        if (_slots.Length == 0)
            Debug.LogWarning($"[PaintingPuzzle] '{name}' no tiene ningún PaintingSlot como hijo.", this);
    }

    void OnEnable()
    {
        foreach (var slot in _slots)
        {
            slot.CorrectChanged += HandleChanged;
            if (slot.IsCorrect) _correct.Add(slot);
        }

        Evaluate();
    }

    void OnDisable()
    {
        foreach (var slot in _slots)
            if (slot != null) slot.CorrectChanged -= HandleChanged;
        _correct.Clear();
    }

    void HandleChanged(PaintingSlot slot)
    {
        if (slot.IsCorrect) _correct.Add(slot);
        else _correct.Remove(slot);

        Evaluate();
    }

    void Evaluate() => SetSolved(_slots.Length > 0 && _correct.Count == _slots.Length);
}
