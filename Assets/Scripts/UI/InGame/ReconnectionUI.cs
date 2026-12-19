using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class ReconnectionUI : MonoBehaviour
{
    [SerializeField] private GameObject overlay;

    private TMP_Text statusText; 
    private string reconnectionStatus;
    private string reconnectionAttemptFormat; // Ej. en tabla: "Se cortó la conexión. Reconectando... (intento {0}/{1}, {2:0}s)"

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
        
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        UpdateLocalizedStrings();

        if (PhotonManager.Instance == null) return;

        PhotonManager.Instance.OnReconnecting += Show;
        PhotonManager.Instance.OnReconnectAttempt += HandleAttempt;
        PhotonManager.Instance.OnReconnected += Hide;
        PhotonManager.Instance.OnConnectionLost += Hide;
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        if (PhotonManager.Instance == null) return;

        PhotonManager.Instance.OnReconnecting -= Show;
        PhotonManager.Instance.OnReconnectAttempt -= HandleAttempt;
        PhotonManager.Instance.OnReconnected -= Hide;
        PhotonManager.Instance.OnConnectionLost -= Hide;
    }

    private void OnLocaleChanged(Locale newLocale)
    {
        UpdateLocalizedStrings();

        // Si el cartel está abierto antes del primer intento, refrescamos el texto al instante
        if (overlay.activeSelf && attempt == 0 && statusText != null)
        {
            statusText.text = reconnectionStatus;
        }
    }

    private void UpdateLocalizedStrings()
    {
        reconnectionStatus = LocalizationSettings.StringDatabase.GetLocalizedString("ScriptsStringsTable", "ReconnectionStatus");
        reconnectionAttemptFormat = LocalizationSettings.StringDatabase.GetLocalizedString("ScriptsStringsTable", "ReconnectionAttemptMsg");
    }

    private void Update()
    {
        if (!overlay.activeSelf || statusText == null || attempt == 0) return;

        float remaining = Mathf.Max(0f, deadline - Time.unscaledTime);
        statusText.text = string.Format(reconnectionAttemptFormat, attempt, maxAttempts, remaining);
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
        if (statusText != null) statusText.text = reconnectionStatus;
        overlay.SetActive(true);
    }

    private void Hide() => overlay.SetActive(false);
}
