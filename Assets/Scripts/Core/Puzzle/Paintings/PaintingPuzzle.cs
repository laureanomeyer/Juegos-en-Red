using System.Collections.Generic;
using UnityEngine;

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
