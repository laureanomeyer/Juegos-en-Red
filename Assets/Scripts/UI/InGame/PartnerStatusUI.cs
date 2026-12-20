using TMPro;
using UnityEngine;

public class PartnerStatusUI : MonoBehaviour
{
    [SerializeField] private GameObject banner;
    [SerializeField] private TMP_Text messageText;

    private INetworkService network;
    private ILocalizationService localization;
    private string currentKey;

    private void OnEnable()
    {
        localization = ServiceLocator.Get<ILocalizationService>();
        if (localization != null) localization.OnLanguageChanged += RefreshText;

        if (!ServiceLocator.TryGet(out network)) return;

        network.OnPlayerEntered += HandlePartnerBack;
        network.OnPartnerRejoined += HandlePartnerBack;
        network.OnPartnerDisconnected += HandlePartnerDisconnected;
        network.OnPartnerLeft += HandlePartnerLeft;

        if (network.HasPartner) Hide();
        else Show("WaitingPlayer");
    }

    private void OnDisable()
    {
        if (localization != null) localization.OnLanguageChanged -= RefreshText;
        if (network == null) return;

        network.OnPlayerEntered -= HandlePartnerBack;
        network.OnPartnerRejoined -= HandlePartnerBack;
        network.OnPartnerDisconnected -= HandlePartnerDisconnected;
        network.OnPartnerLeft -= HandlePartnerLeft;
    }

    private void HandlePartnerBack(string partner) => Hide();

    private void HandlePartnerDisconnected(string partner) => Show("PartnerDisconnected");

    private void HandlePartnerLeft(string partner) => Show("PartnerLeft");

    private void Show(string key)
    {
        currentKey = key;
        RefreshText();
        banner.SetActive(true);
    }

    private void RefreshText()
    {
        if (messageText != null && localization != null && !string.IsNullOrEmpty(currentKey))
            messageText.text = localization.Get(currentKey);
    }

    private void Hide()
    {
        currentKey = null;
        banner.SetActive(false);
    }
}
