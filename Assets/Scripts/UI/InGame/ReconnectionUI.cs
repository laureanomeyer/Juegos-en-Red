using TMPro;
using UnityEngine;

public class ReconnectionUI : MonoBehaviour
{
    [SerializeField] private GameObject overlay;

    private TMP_Text statusText; // se busca solo dentro del overlay, no hace falta asignarlo

    private float deadline;
    private int attempt;
    private int maxAttempts;

    private void Awake()
    {
        statusText = overlay.GetComponentInChildren<TMP_Text>(true);
        overlay.SetActive(false);
    }

    private void OnEnable()
    {
        if (PhotonManager.Instance == null) return;

        PhotonManager.Instance.OnReconnecting += Show;
        PhotonManager.Instance.OnReconnectAttempt += HandleAttempt;
        PhotonManager.Instance.OnReconnected += Hide;
        PhotonManager.Instance.OnConnectionLost += Hide;
    }

    private void OnDisable()
    {
        if (PhotonManager.Instance == null) return;

        PhotonManager.Instance.OnReconnecting -= Show;
        PhotonManager.Instance.OnReconnectAttempt -= HandleAttempt;
        PhotonManager.Instance.OnReconnected -= Hide;
        PhotonManager.Instance.OnConnectionLost -= Hide;
    }

    private void Update()
    {
        if (!overlay.activeSelf || statusText == null || attempt == 0) return;

        float remaining = Mathf.Max(0f, deadline - Time.unscaledTime);
        statusText.text = $"Se cortó la conexión. Reconectando... (intento {attempt}/{maxAttempts}, {remaining:0}s)";
    }

    private void HandleAttempt(int current, int max, float secondsLeft)
    {
        attempt = current;
        maxAttempts = max;
        deadline = Time.unscaledTime + secondsLeft;
    }

    private void Show()
    {
        attempt = 0;
        if (statusText != null) statusText.text = "Se cortó la conexión. Reconectando...";
        overlay.SetActive(true);
    }

    private void Hide() => overlay.SetActive(false);
}
