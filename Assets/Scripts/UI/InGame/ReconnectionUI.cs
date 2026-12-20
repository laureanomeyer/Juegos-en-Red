using TMPro;
using UnityEngine;

public class ReconnectionUI : MonoBehaviour
{
    [SerializeField] private GameObject overlay;

    private TMP_Text statusText;
    private string reconnectionStatus;
    private string reconnectionAttemptFormat;

    private INetworkService network;
    private ILocalizationService localization;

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
        localization = ServiceLocator.Get<ILocalizationService>();
        if (localization != null)
        {
            localization.OnLanguageChanged += HandleLanguageChanged;
            UpdateLocalizedStrings();
        }

        if (!ServiceLocator.TryGet(out network)) return;

        network.OnReconnecting += Show;
        network.OnReconnectAttempt += HandleAttempt;
        network.OnReconnected += Hide;
        network.OnConnectionLost += Hide;
    }

    private void OnDisable()
    {
        if (localization != null) localization.OnLanguageChanged -= HandleLanguageChanged;
        if (network == null) return;

        network.OnReconnecting -= Show;
        network.OnReconnectAttempt -= HandleAttempt;
        network.OnReconnected -= Hide;
        network.OnConnectionLost -= Hide;
    }

    private void HandleLanguageChanged()
    {
        UpdateLocalizedStrings();

        if (overlay.activeSelf && attempt == 0 && statusText != null)
            statusText.text = reconnectionStatus;
    }

    private void UpdateLocalizedStrings()
    {
        reconnectionStatus = localization.Get("ReconnectionStatus", "Se cortó la conexión. Reconectando...");
        reconnectionAttemptFormat = localization.Get("ReconnectionAttemptMsg", "Se cortó la conexión. Reconectando... (intento {0}/{1}, {2:0}s)");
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
