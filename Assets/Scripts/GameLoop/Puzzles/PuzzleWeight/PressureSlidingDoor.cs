using System.Collections;
using UnityEngine;

public class PressureSlidingDoor : MonoBehaviour, IDoor, IDoorProgress
{
    [SerializeField] Vector3 openOffset = new Vector3(0f, 3f, 0f);
    [SerializeField] float duration = 1.5f;
    [SerializeField] AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField, Range(0f, 1f)] float partialMax = 0.25f;
    [SerializeField] bool isOpenView;
    [SerializeField] float progressView;

    Vector3 _closedPosition;
    Coroutine _move;
    float _progress;

    public bool IsOpen { get; private set; }

    void Awake() => _closedPosition = transform.localPosition;

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        isOpenView = open;
        MoveToTarget();
    }

    public void SetProgress(float progress01)
    {
        progress01 = Mathf.Clamp01(progress01);
        if (Mathf.Approximately(_progress, progress01)) return;
        _progress = progress01;
        progressView = progress01;
        if (!IsOpen) MoveToTarget();
    }

    void MoveToTarget()
    {
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning($"[PressureSlidingDoor] '{name}' está desactivada en la jerarquía, no se puede mover. Activala.", this);
            return;
        }

        float amount = IsOpen ? 1f : _progress * partialMax;
        Vector3 target = _closedPosition + openOffset * amount;

        if (_move != null) StopCoroutine(_move);
        _move = StartCoroutine(MoveTo(target));
    }

    IEnumerator MoveTo(Vector3 target)
    {
        Vector3 start = transform.localPosition;

        float fullDistance = openOffset.magnitude;
        float time = fullDistance > 0f ? duration * Vector3.Distance(start, target) / fullDistance : 0f;

        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            transform.localPosition = Vector3.LerpUnclamped(start, target, ease.Evaluate(t / time));
            yield return null;
        }

        transform.localPosition = target;
        _move = null;
    }
}
