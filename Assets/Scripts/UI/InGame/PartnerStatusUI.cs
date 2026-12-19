using Photon.Realtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Settings;

public class PartnerStatusUI : MonoBehaviour
{
    [SerializeField] private GameObject banner;
    [SerializeField] private TMP_Text messageText;
    private string waitingPlayer;
    private string partnerLeft;
    private string partnerDisconnected;

    private void Awake()
    {
        waitingPlayer = LocalizationSettings.StringDatabase.GetLocalizedString("ScriptsStringsTable", "WaitingPlayer");
        partnerLeft = LocalizationSettings.StringDatabase.GetLocalizedString("ScriptsStringsTable", "PartnerLeft");
        partnerDisconnected = LocalizationSettings.StringDatabase.GetLocalizedString("ScriptsStringsTable", "PartnerDisconnected");
    }
    private void OnEnable()
    {
        var manager = PhotonManager.Instance;
        if (manager == null) return;

        manager.OnPlayerEntered += HandlePartnerBack;
        manager.OnPartnerRejoined += HandlePartnerBack;
        manager.OnPartnerDisconnected += HandlePartnerDisconnected;
        manager.OnPartnerLeft += HandlePartnerLeft;

        if (manager.HasPartner) Hide();
        else Show(waitingPlayer);
    }

    private void OnDisable()
    {
        var manager = PhotonManager.Instance;
        if (manager == null) return;

        manager.OnPlayerEntered -= HandlePartnerBack;
        manager.OnPartnerRejoined -= HandlePartnerBack;
        manager.OnPartnerDisconnected -= HandlePartnerDisconnected;
        manager.OnPartnerLeft -= HandlePartnerLeft;
    }

    private void HandlePartnerBack(Player partner) => Hide();

    private void HandlePartnerDisconnected(Player partner) =>
        Show(partnerDisconnected);

    private void HandlePartnerLeft(Player partner) =>
        Show(partnerLeft);

    private void Show(string message)
    {
        if (messageText != null) messageText.text = message;
        banner.SetActive(true);
    }

    private void Hide() => banner.SetActive(false);
}