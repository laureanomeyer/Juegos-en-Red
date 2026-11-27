using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// NETWORKING. Sincroniza el UseLock entre jugadores.
//
// - Quién usa el objeto vive en las propiedades de la sala ("use_<ViewID>" = ActorNumber, 0 = libre).
//   Así se replica solo, y quien entra tarde o se reconecta lo recibe sin hacer nada.
// - El Master Client es el árbitro: decide quién se queda el objeto si dos lo piden a la vez.
// - Si quien lo usa se va o se cae, el Master lo libera.
//
// Va en el MISMO GameObject que el PhotonView (los RPC se buscan ahí).
[RequireComponent(typeof(PhotonView), typeof(UseLock))]
public class PhotonUseLockSync : MonoBehaviourPunCallbacks
{
    [Tooltip("Activar en objetos con física (agarrables): quien lo usa pasa a simular su Rigidbody. " +
             "Requiere Ownership Transfer = Takeover en el PhotonView. Dejar apagado en consolas.")]
    [SerializeField] bool takeOwnershipOnUse = false;

    UseLock _lock;
    int _userActor;   // 0 = nadie

    // Quién lo está usando ahora (para UI, nombres, efectos). 0 = nadie.
    public int UserActorNumber => _userActor;

    string Key => "use_" + photonView.ViewID;
    int LocalActor => PhotonNetwork.LocalPlayer.ActorNumber;

    void Awake() => _lock = GetComponent<UseLock>();

    void Start()
    {
        if (photonView.ViewID == 0)
        {
            Debug.LogError($"[UseLock] '{name}' tiene un PhotonView sin ViewID, no se va a sincronizar. Revisá el ID de escena.", this);
            enabled = false;
            return;
        }

        ApplyState();
    }

    public override void OnEnable()
    {
        base.OnEnable();
        _lock.LocalUseStarted += HandleLocalUseStarted;
        _lock.LocalUseEnded += HandleLocalUseEnded;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _lock.LocalUseStarted -= HandleLocalUseStarted;
        _lock.LocalUseEnded -= HandleLocalUseEnded;
    }


    // ───────────── Jugador local → servidor ─────────────
    void HandleLocalUseStarted()
    {
        if (!PhotonNetwork.InRoom) return;   // sin sala no hay con quién competir
        photonView.RPC(nameof(RPC_RequestUse), RpcTarget.MasterClient);
    }

    void HandleLocalUseEnded()
    {
        if (!PhotonNetwork.InRoom) return;
        photonView.RPC(nameof(RPC_RequestRelease), RpcTarget.MasterClient);
    }

    // ───────────── Árbitro (solo actúa el Master) ─────────────
    [PunRPC]
    void RPC_RequestUse(PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        int requester = info.Sender.ActorNumber;
        int current = ReadUserActor();

        if (current == 0 || current == requester)
            WriteUserActor(requester);
        else
            photonView.RPC(nameof(RPC_UseDenied), info.Sender);   // ya lo tiene otro
    }

    [PunRPC]
    void RPC_RequestRelease(PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        if (ReadUserActor() == info.Sender.ActorNumber)
            WriteUserActor(0);
    }

    // Llega al jugador que perdió la carrera: el juego corta el uso local
    [PunRPC]
    void RPC_UseDenied() => _lock.RejectLocalUse();

    // ───────────── Estado replicado ─────────────
    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(Key)) ApplyState();
    }

    // Al volver de una reconexión releemos el estado real de la sala
    public override void OnJoinedRoom() => ApplyState();

    void ApplyState()
    {
        if (!PhotonNetwork.InRoom) return;

        _userActor = ReadUserActor();
        _lock.SetLockedByOther(_userActor != 0 && _userActor != LocalActor);

        // Me tocó a mí: paso a ser quien simula el objeto
        if (takeOwnershipOnUse && _userActor == LocalActor && !photonView.IsMine)
            photonView.TransferOwnership(PhotonNetwork.LocalPlayer);
    }

    int ReadUserActor()
    {
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        return props != null && props.TryGetValue(Key, out object value) && value is int actor ? actor : 0;
    }

    void WriteUserActor(int actor)
    {
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { Key, actor } });
    }

    // ───────────── Si quien lo usa desaparece ─────────────
    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        // Se llama tanto si se cayó (queda inactivo) como si se fue de verdad
        if (PhotonNetwork.IsMasterClient && ReadUserActor() == otherPlayer.ActorNumber)
            WriteUserActor(0);
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        int actor = ReadUserActor();
        if (actor == 0) return;

        Player user = PhotonNetwork.CurrentRoom.GetPlayer(actor);
        if (user == null || user.IsInactive) WriteUserActor(0);
    }
}
