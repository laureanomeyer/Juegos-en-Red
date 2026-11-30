using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// GAME LOOP. Condición de victoria: se gana cuando todos los puzzles de la lista están resueltos.
// Alcanza con poner el último (el laberinto): los puzzles van en orden y cada uno bloquea el camino al siguiente.
// No conviene poner el de placas: su Sala 1 se "desresuelve" a propósito al sacar peso.
//
// No sabe de red: avisa con VictoryRequested / RestartRequested y la red responde con ApplyVictory().
// Sin red, gana y reinicia directo.
public class VictoryCondition : MonoBehaviour
{
    [Tooltip("Puzzles que tienen que estar resueltos para ganar (normalmente solo Puzzle3_Laberinto)")]
    [SerializeField] PuzzleBase[] requiredPuzzles;
    [Tooltip("Segundos que se muestra la pantalla de victoria antes de volver a la sala central")]
    [SerializeField] float restartDelay = 8f;

    [Header("Estado (solo lectura)")]
    [SerializeField] bool isVictoryView;

    public bool IsVictory { get; private set; }
    public float RestartDelay => restartDelay;

    public bool ConditionMet
    {
        get
        {
            if (requiredPuzzles == null || requiredPuzzles.Length == 0) return false;
            foreach (var p in requiredPuzzles)
                if (p == null || !p.IsSolved) return false;
            return true;
        }
    }

    public event Action<bool> VictoryChanged;   // para la UI
    public event Action VictoryRequested;       // juego ? red
    public event Action RestartRequested;       // juego ? red (terminó la cuenta regresiva)

    void OnEnable()
    {
        foreach (var p in requiredPuzzles)
            if (p != null) p.SolvedChanged += HandleSolvedChanged;
        Evaluate();
    }

    void OnDisable()
    {
        foreach (var p in requiredPuzzles)
            if (p != null) p.SolvedChanged -= HandleSolvedChanged;
        CancelInvoke(nameof(RequestRestart));
    }

    void HandleSolvedChanged(IPuzzle _) => Evaluate();

    void Evaluate()
    {
        if (IsVictory || !ConditionMet) return;

        if (VictoryRequested != null) VictoryRequested();   // con red: decide el Master
        else ApplyVictory(true);                             // sin red: directo
    }

    // Lo llama la red, igual en todos los clientes
    public void ApplyVictory(bool victory)
    {
        if (IsVictory == victory) return;
        IsVictory = victory;
        isVictoryView = victory;

        CancelInvoke(nameof(RequestRestart));
        if (victory) Invoke(nameof(RequestRestart), restartDelay);

        VictoryChanged?.Invoke(victory);
    }

    void RequestRestart()
    {
        if (RestartRequested != null) RestartRequested();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}