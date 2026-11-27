using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

// NETWORKING. Va en la raíz del prefab del jugador (junto al PhotonView).
// Lee el nickname del dueño de este jugador y se lo pasa al cartel del GameLoop.
[RequireComponent(typeof(PhotonView))]
public class PhotonNicknameSync : MonoBehaviourPunCallbacks
{
    [SerializeField] PlayerNameTag nameTag;
    [Tooltip("El jugador local no necesita ver su propio nombre sobre la cabeza")]
    [SerializeField] bool hideForLocalPlayer = true;

    void Start()
    {
        if (nameTag == null) return;

        if (photonView.IsMine && hideForLocalPlayer)
        {
            nameTag.SetVisible(false);
            return;
        }

        Refresh();
    }

    void Refresh() => nameTag.SetName(GetDisplayName(photonView.Owner));

    static string GetDisplayName(Player player)
    {
        if (player == null) return string.Empty;
        return string.IsNullOrWhiteSpace(player.NickName)
            ? $"Jugador {player.ActorNumber}"
            : player.NickName;
    }

    // Si alguien cambia su nombre con la sala ya armada, se actualiza el cartel
    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (nameTag != null && targetPlayer == photonView.Owner) Refresh();
    }
}
