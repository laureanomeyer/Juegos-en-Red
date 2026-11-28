using System;
using System.Collections.Generic;
using UnityEngine;

// GAME LOOP. Base común de los puzzles. Guarda el ID y las puertas asociadas,
// y cuando el puzzle cambia de estado manda la señal: abre (true) o cierra (false) sus puertas.
// Cada puzzle concreto solo decide CUÁNDO está resuelto y llama a SetSolved().
public abstract class PuzzleBase : MonoBehaviour, IPuzzle
{
    [Tooltip("ID único del puzzle (sirve para progreso, guardado, UI...)")]
    [SerializeField] int puzzleId;
    [Tooltip("Objetos de la ESCENA (arrastrados desde la Hierarchy) que tengan un componente IDoor, ej: SlidingDoor")]
    [SerializeField] GameObject[] doors;

    [Header("Estado (solo lectura)")]
    [Tooltip("Reflejo de IsSolved para verlo en el Inspector. Tocarlo no hace nada.")]
    [SerializeField] bool puzzleIsDone;

    IDoor[] _doors = Array.Empty<IDoor>();

    public int PuzzleId => puzzleId;
    public bool IsSolved { get; private set; }

    public event Action<IPuzzle> SolvedChanged;

    protected virtual void Awake()
    {
        var found = new List<IDoor>();

        foreach (var go in doors)
        {
            if (go == null)
            {
                Debug.LogError($"[Puzzle {puzzleId}] '{name}' tiene un casillero vacío en Doors.", this);
                continue;
            }

            // Un prefab arrastrado desde el Project no es la puerta que está en la escena
            if (!go.scene.IsValid())
            {
                Debug.LogError($"[Puzzle {puzzleId}] '{go.name}' en Doors es un asset del Project, no un objeto de la escena. Arrastrá la puerta desde la Hierarchy.", this);
                continue;
            }

            if (!go.TryGetComponent<IDoor>(out var door))
            {
                Debug.LogError($"[Puzzle {puzzleId}] '{go.name}' en Doors no tiene ningún componente IDoor (ej: SlidingDoor).", this);
                continue;
            }

            found.Add(door);
        }

        _doors = found.ToArray();

        if (_doors.Length == 0)
            Debug.LogWarning($"[Puzzle {puzzleId}] '{name}' no tiene ninguna puerta válida en Doors: al resolverse no va a abrir nada.", this);
    }

    protected void SetSolved(bool solved)
    {
        if (IsSolved == solved) return;   // nada nuevo que avisar

        IsSolved = solved;
        puzzleIsDone = solved;

        foreach (var door in _doors) door.SetOpen(solved);
        SolvedChanged?.Invoke(this);
    }
}
