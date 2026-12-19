using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

[RequireComponent(typeof(PhotonView))]
public class PhotonNicknameSync : MonoBehaviourPunCallbacks
{
    [SerializeField] PlayerNameTag nameTag;
    [Tooltip("El jugador local no necesita ver su propio nombre sobre la cabeza")]
    [SerializeField] bool hideForLocalPlayer = true;

    string disconnectedSufix;

    Animator _animator;

    private void Awake()
    {
        disconnectedSufix = LocalizationSettings.StringDatabase.GetLocalizedString("ScriptsStringsTable", "DisconnectedSuffix");
    }

    public override void OnEnable()
    {
        base.OnEnable();
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        UpdateLocalizedStrings();
    }
    public override void OnDisable()
    {
        base.OnDisable(); // Vital para Photon
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }
    void Start()
    {
        _animator = GetComponentInChildren<Animator>();

        if (nameTag == null) return;

        if (photonView.IsMine && hideForLocalPlayer)
        {
            nameTag.SetVisible(false);
            return;
        }

        Refresh();
    }

    private void OnLocaleChanged(Locale newLocale)
    {
        UpdateLocalizedStrings();
        Refresh();
    }
    private void UpdateLocalizedStrings()
    {
        disconnectedSufix = LocalizationSettings.StringDatabase.GetLocalizedString("ScriptsStringsTable", "DisconnectedSuffix");
    }

    void Refresh()
    {
        Player owner = photonView.Owner;
        bool away = owner != null && owner.IsInactive;

        if (nameTag != null) nameTag.SetName(GetDisplayName(owner) + (away ? disconnectedSufix : ""));
        if (_animator != null) _animator.speed = away ? 0f : 1f;
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (otherPlayer == photonView.Owner) Refresh();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        // Al volver, el mismo actor "entra" otra vez a la sala con IsInactive = false.
        if (newPlayer == photonView.Owner) Refresh();
    }

    static string GetDisplayName(Player player)
    {
        if (player == null) return string.Empty;
        return string.IsNullOrWhiteSpace(player.NickName)
            ? $"Jugador {player.ActorNumber}"
            : player.NickName;
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (targetPlayer == photonView.Owner) Refresh();
    }

  

}
