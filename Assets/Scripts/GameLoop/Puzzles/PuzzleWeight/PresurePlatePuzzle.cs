using System;
using UnityEngine;
public class PressurePlatePuzzle : PuzzleBase
{
    [SerializeField] PressurePlate[] plates;
    [SerializeField] int requiredWeight = 3;
    [SerializeField] bool latchWhenSolved;
    [SerializeField] TMPro.TMP_Text[] requiredLabels;
    [SerializeField] GameObject[] progressDoors;
    [SerializeField] int currentWeightView;
    [SerializeField] bool isLatchedView;

    IDoorProgress[] _progressDoors = Array.Empty<IDoorProgress>();

    public int RequiredWeight => requiredWeight;
    public int CurrentWeight { get; private set; }
    public bool ConditionMet => CurrentWeight == requiredWeight;
    public bool LatchWhenSolved => latchWhenSolved;
    public bool IsLatched { get; private set; }

    public event Action<PressurePlatePuzzle> LatchRequested;

    protected override void Awake()
    {
        base.Awake();

        if (plates == null || plates.Length == 0)
            Debug.LogWarning($"[PressurePlatePuzzle] '{name}' no tiene ninguna placa asignada.", this);

        var found = new System.Collections.Generic.List<IDoorProgress>();
        foreach (var go in progressDoors)
            if (go != null && go.TryGetComponent<IDoorProgress>(out var p)) found.Add(p);
        _progressDoors = found.ToArray();
    }

    void Start()
    {
        foreach (var label in requiredLabels)
            if (label != null) label.text = requiredWeight.ToString();
    }

    void OnEnable()
    {
        foreach (var plate in plates)
            if (plate != null) plate.WeightChanged += HandleWeightChanged;
        Evaluate();
    }

    void OnDisable()
    {
        foreach (var plate in plates)
            if (plate != null) plate.WeightChanged -= HandleWeightChanged;
    }

    void HandleWeightChanged(PressurePlate _) => Evaluate();

    void Evaluate()
    {
        int sum = 0;
        foreach (var plate in plates) if (plate != null) sum += plate.Weight;
        CurrentWeight = sum;
        currentWeightView = sum;

        float progress = sum > requiredWeight || requiredWeight <= 0 ? 0f : (float)sum / requiredWeight;
        foreach (var door in _progressDoors) door.SetProgress(progress); 

        if (ConditionMet && latchWhenSolved && !IsLatched)
        {
            if (LatchRequested != null) LatchRequested(this);   
            else ApplyLatched(true);                           
        }

        SetSolved(IsLatched || ConditionMet);
    }

    public void ApplyLatched(bool latched)
    {
        if (IsLatched == latched) return;
        IsLatched = latched;
        isLatchedView = latched;
        SetSolved(IsLatched || ConditionMet);
    }
}
