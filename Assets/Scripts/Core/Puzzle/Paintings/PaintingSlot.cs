using System;
using System.Collections.Generic;
using UnityEngine;

// GAME LOOP. Hueco de una pared especial donde se encastra un cuadro.
// Va en un EMPTY hijo de la pared: su posición y rotación son la pose del cuadro,
// y su collider (Is Trigger) es la zona donde soltar el cuadro. La pared queda solo como malla.
// Sin Updates: todo se resuelve con eventos de física y del cuadro.
[RequireComponent(typeof(Collider))]
public class PaintingSlot : MonoBehaviour
{
    [Tooltip("Id del cuadro que va en esta pared (el mismo número que en PaintingObject)")]
    [SerializeField] int expectedPaintingId;
    [Tooltip("Opcional. Si queda vacío se usa este mismo objeto como pose")]
    [SerializeField] Transform snapPoint;

    [Header("Estado (solo lectura)")]
    [Tooltip("Es solo un reflejo de IsCorrect para verlo en el Inspector. Tocarlo no hace nada.")]
    [SerializeField] bool isCorrectView;
    public PaintingObject Current { get; private set; }
    public bool IsCorrect => Current != null && Current.Id == expectedPaintingId;

    // Avisa SOLO cuando la pared pasa de correcta a incorrecta o al revés (la escucha la puerta)
    public event Action<PaintingSlot> CorrectChanged;

    // Del juego hacia la red. Si nadie las escucha (sin red) se aplica directo.
    public event Action<PaintingObject> InsertRequested;
    public event Action<PaintingObject> RemoveRequested;

    readonly HashSet<PaintingObject> _inside = new HashSet<PaintingObject>();

    Transform SnapPoint => snapPoint != null ? snapPoint : transform;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    // ───────────── Detección (eventos de física, sin Update) ─────────────
    void OnTriggerEnter(Collider other)
    {
        var painting = other.GetComponentInParent<PaintingObject>();
        if (painting == null || !_inside.Add(painting)) return;

        painting.Released += HandleReleased;
    }

    void OnTriggerExit(Collider other)
    {
        var painting = other.GetComponentInParent<PaintingObject>();
        if (painting == null || !_inside.Remove(painting)) return;

        painting.Released -= HandleReleased;
    }

    void OnDisable()
    {
        foreach (var painting in _inside)
            if (painting != null) painting.Released -= HandleReleased;
        _inside.Clear();
    }

    // El jugador soltó (o lanzó) un cuadro estando dentro de la zona
    void HandleReleased(PaintingObject painting)
    {
        if (Current != null || painting.IsPlaced) return;   // pared ocupada, o el cuadro ya está en otra

        if (InsertRequested != null) InsertRequested(painting);   // con red: decide el servidor
        else ApplyInsert(painting);                               // sin red: se aplica directo
    }

    // El jugador agarró el cuadro que estaba puesto en la pared
    void HandleGrabbed(PaintingObject painting)
    {
        if (Current != painting) return;

        if (RemoveRequested != null) RemoveRequested(painting);
        else ApplyRemove();
    }

    // ───────────── Estado (la red lo aplica igual en todos los clientes) ─────────────
    public void ApplyInsert(PaintingObject painting)
    {
        if (painting == null || Current == painting) return;
        if (Current != null) ApplyRemove();

        bool wasCorrect = IsCorrect;

        Current = painting;
        isCorrectView = IsCorrect;          // NUEVO
        painting.PlaceAt(this, SnapPoint);
        painting.Grabbed += HandleGrabbed;

        if (IsCorrect != wasCorrect) CorrectChanged?.Invoke(this);
    }

    public void ApplyRemove()
    {
        if (Current == null) return;

        bool wasCorrect = IsCorrect;
        var painting = Current;

        Current = null;
        isCorrectView = false;              // NUEVO
        painting.Grabbed -= HandleGrabbed;
        painting.Unplace(this);

        if (wasCorrect) CorrectChanged?.Invoke(this);
    }

    // Ayuda visual en el editor: flecha azul = adelante, verde = arriba del cuadro
    void OnDrawGizmosSelected()
    {
        Transform t = snapPoint != null ? snapPoint : transform;
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(t.position, t.forward * 0.5f);
        Gizmos.color = Color.green;
        Gizmos.DrawRay(t.position, t.up * 0.5f);
    }
}
