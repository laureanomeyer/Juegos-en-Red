using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class PhotonNicknameSync : MonoBehaviourPunCallbacks
{
    [SerializeField] PlayerNameTag nameTag;
    [Tooltip("El jugador local no necesita ver su propio nombre sobre la cabeza")]
    [SerializeField] bool hideForLocalPlayer = true;

    string disconnectedSufix = " (desconectado)";

    Animator _animator;
    ILocalizationService _localization;

    public override void OnEnable()
    {
        base.OnEnable();
        _localization = ServiceLocator.Get<ILocalizationService>();
        if (_localization == null) return;
        _localization.OnLanguageChanged += OnLanguageChanged;
        UpdateLocalizedStrings();
    }
    public override void OnDisable()
    {
        base.OnDisable();
        if (_localization != null) _localization.OnLanguageChanged -= OnLanguageChanged;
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

    private void OnLanguageChanged()
    {
        UpdateLocalizedStrings();
        Refresh();
    }
    private void UpdateLocalizedStrings()
    {
        disconnectedSufix = _localization.Get("DisconnectedSuffix", disconnectedSufix);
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
