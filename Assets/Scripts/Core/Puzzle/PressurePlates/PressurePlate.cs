using System;
using System.Collections.Generic;
using UnityEngine;
 
[RequireComponent(typeof(Collider))]
public class PressurePlate : MonoBehaviour
{
    [SerializeField] int localWeightView;
    [SerializeField] int weightView;

    public int LocalWeight { get; private set; }
    public int Weight { get; private set; }
    public event Action<PressurePlate> LocalWeightChanged;
    public event Action<PressurePlate> WeightChanged;
    readonly HashSet<WeightCube> _inside = new HashSet<WeightCube>();

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        var cube = other.GetComponentInParent<WeightCube>();
        if (cube == null || !_inside.Add(cube)) return;

        cube.HeldChanged += HandleCubeHeldChanged;
        Recalculate();
    }

    void OnTriggerExit(Collider other)
    {
        var cube = other.GetComponentInParent<WeightCube>();
        if (cube == null || !_inside.Remove(cube)) return;

        cube.HeldChanged -= HandleCubeHeldChanged;
        Recalculate();
    }

    void OnDisable()
    {
        foreach (var cube in _inside)
            if (cube != null) cube.HeldChanged -= HandleCubeHeldChanged;
        _inside.Clear();
    }

    void HandleCubeHeldChanged(WeightCube _) => Recalculate();

    void Recalculate()
    {
        int sum = 0;
        foreach (var cube in _inside)
            if (cube != null && !cube.IsHeldByAnyone) sum += cube.PlateWeight;

        if (sum == LocalWeight) return;
        LocalWeight = sum;
        localWeightView = sum;

        if (LocalWeightChanged != null) LocalWeightChanged(this); 
        else ApplyWeight(sum);                                    
    }
    public void ApplyWeight(int weight)
    {
        if (Weight == weight) return;
        Weight = weight;
        weightView = weight;
        WeightChanged?.Invoke(this);
    }
}
