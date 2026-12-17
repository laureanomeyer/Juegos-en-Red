using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class PhotonNicknameSync : MonoBehaviourPunCallbacks
{
    [SerializeField] PlayerNameTag nameTag;
    [Tooltip("El jugador local no necesita ver su propio nombre sobre la cabeza")]
    [SerializeField] bool hideForLocalPlayer = true;

    const string DISCONNECTED_SUFFIX = " (desconectado)";

    Animator _animator;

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

    void Refresh()
    {
        Player owner = photonView.Owner;
        bool away = owner != null && owner.IsInactive;

        // Mientras el compañero está caído, Photon deja su avatar en la escena (soft disconnect),
        // congelado en el último estado recibido. Lo marcamos para que se entienda qué pasa:
        // el nombre dice "(desconectado)" y la animación se pausa (si no, queda corriendo en el lugar).
        if (nameTag != null) nameTag.SetName(GetDisplayName(owner) + (away ? DISCONNECTED_SUFFIX : ""));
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
