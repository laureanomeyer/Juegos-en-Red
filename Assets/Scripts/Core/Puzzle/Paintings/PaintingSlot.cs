using System;
using System.Collections.Generic;
using Unity.Services.RemoteConfig;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Collider))]
public class PaintingSlot : MonoBehaviour
{
    [Tooltip("Clave de Remote Config con el id del cuadro correcto para esta pared")]
    [SerializeField] string expectedIdKey;
    [FormerlySerializedAs("expectedPaintingId")]
    [SerializeField] int fallbackExpectedId;

    [SerializeField] Transform snapPoint;
    [SerializeField] bool isCorrectView;

    public PaintingObject Current { get; private set; }
    public int ExpectedId => RemoteIds.Get(expectedIdKey, fallbackExpectedId);
    public bool IsCorrect => Current != null && Current.Id == ExpectedId;

    public event Action<PaintingSlot> CorrectChanged;
    public event Action<PaintingObject> InsertRequested;
    public event Action<PaintingObject> RemoveRequested;

    readonly HashSet<PaintingObject> _inside = new HashSet<PaintingObject>();
    bool _wasCorrect;

    Transform SnapPoint => snapPoint != null ? snapPoint : transform;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnEnable()
    {
        RemoteConfigService.Instance.FetchCompleted += OnFetchCompleted;
        SyncCorrect();
    }

    void OnDisable()
    {
        if (RemoteConfigService.Instance != null)
            RemoteConfigService.Instance.FetchCompleted -= OnFetchCompleted;

        foreach (var painting in _inside)
            if (painting != null) painting.Released -= HandleReleased;
        _inside.Clear();
    }

    // Si cambian los ids remotos, el estado correcto/incorrecto puede cambiar sin tocar nada
    void OnFetchCompleted(ConfigResponse _) => SyncCorrect();

    void SyncCorrect()
    {
        bool correct = IsCorrect;
        isCorrectView = correct;
        if (correct == _wasCorrect) return;
        _wasCorrect = correct;
        CorrectChanged?.Invoke(this);
    }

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

    void HandleReleased(PaintingObject painting)
    {
        if (Current != null || painting.IsPlaced) return;

        if (InsertRequested != null) InsertRequested(painting);
        else ApplyInsert(painting);
    }

    void HandleGrabbed(PaintingObject painting)
    {
        if (Current != painting) return;

        if (RemoveRequested != null) RemoveRequested(painting);
        else ApplyRemove();
    }

    public void ApplyInsert(PaintingObject painting)
    {
        if (painting == null || Current == painting) return;
        if (Current != null) ApplyRemove();

        Current = painting;
        painting.PlaceAt(this, SnapPoint);
        painting.Grabbed += HandleGrabbed;

        SyncCorrect();
    }

    public void ApplyRemove()
    {
        if (Current == null) return;

        var painting = Current;
        Current = null;
        painting.Grabbed -= HandleGrabbed;
        painting.Unplace(this);

        SyncCorrect();
    }

    void OnDrawGizmosSelected()
    {
        Transform t = snapPoint != null ? snapPoint : transform;
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(t.position, t.forward * 0.5f);
        Gizmos.color = Color.green;
        Gizmos.DrawRay(t.position, t.up * 0.5f);
    }
}