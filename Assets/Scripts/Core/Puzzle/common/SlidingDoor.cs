using System.Collections;
using UnityEngine;

// GAME LOOP. Puerta que sube al abrirse y baja al cerrarse, moviendo su transform.
// Sin Update: la corrutina solo corre mientras la puerta se mueve; en reposo no cuesta nada.
// No necesita red propia: cada cliente la mueve al recibir el mismo estado del puzzle.
public class SlidingDoor : MonoBehaviour, IDoor
{
    [Tooltip("Cuánto se desplaza al abrir, en el espacio local del padre (por defecto, hacia arriba)")]
    [SerializeField] Vector3 openOffset = new Vector3(0f, 3f, 0f);
    [Tooltip("Segundos que tarda en recorrer todo el camino")]
    [SerializeField] float duration = 1.5f;
    [SerializeField] AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Estado (solo lectura)")]
    [Tooltip("Reflejo de IsOpen para verlo en el Inspector. Tocarlo no hace nada.")]
    [SerializeField] bool isOpenView;

    Vector3 _closedPosition;
    Vector3 _openPosition;
    Coroutine _move;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        _closedPosition = transform.localPosition;
        _openPosition = _closedPosition + openOffset;
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;

        // Una corrutina no puede correr en un objeto desactivado
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning($"[SlidingDoor] '{name}' está desactivada en la jerarquía, no se puede mover. Activala.", this);
            return;
        }

        IsOpen = open;
        isOpenView = open;

        if (_move != null) StopCoroutine(_move);
        _move = StartCoroutine(MoveTo(open ? _openPosition : _closedPosition));
    }

    IEnumerator MoveTo(Vector3 target)
    {
        Vector3 start = transform.localPosition;

        // La duración es proporcional a lo que falta recorrer, así invertir el
        // movimiento a mitad de camino no se siente brusco
        float fullDistance = (_openPosition - _closedPosition).magnitude;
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
