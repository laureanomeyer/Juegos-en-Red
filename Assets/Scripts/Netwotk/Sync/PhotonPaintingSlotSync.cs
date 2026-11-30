using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PhotonView), typeof(PaintingSlot))]
public class PhotonPaintingSlotSync : MonoBehaviourPunCallbacks
{
    [Tooltip("Muestra en consola por qué el Master acepta o rechaza un cuadro. Apagar cuando ande.")]
    [SerializeField] bool debugLogs;

    PaintingSlot _slot;

    string Key => "slot_" + photonView.ViewID;

    void Awake() => _slot = GetComponent<PaintingSlot>();

    public override void OnEnable()
    {
        base.OnEnable();
        _slot.InsertRequested += HandleInsertRequested;
        _slot.RemoveRequested += HandleRemoveRequested;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _slot.InsertRequested -= HandleInsertRequested;
        _slot.RemoveRequested -= HandleRemoveRequested;
    }

    void Start()
    {
        if (photonView.ViewID == 0)
        {
            Debug.LogError($"[PaintingSlot] '{name}' tiene un PhotonView sin ViewID, no se va a sincronizar. Revisá el ID de escena.", this);
            enabled = false;
            return;
        }

        ApplyState();
    }

    void HandleInsertRequested(PaintingObject painting)
    {
        var view = painting.GetComponent<PhotonView>();

        if (!PhotonNetwork.InRoom || view == null)
        {
            _slot.ApplyInsert(painting);
            return;
        }

        photonView.RPC(nameof(RPC_RequestInsert), RpcTarget.MasterClient, view.ViewID);
    }

    void HandleRemoveRequested(PaintingObject painting)
    {
        var view = painting.GetComponent<PhotonView>();

        if (!PhotonNetwork.InRoom || view == null)
        {
            _slot.ApplyRemove();
            return;
        }

        photonView.RPC(nameof(RPC_RequestRemove), RpcTarget.MasterClient, view.ViewID);
    }

    [PunRPC]
    void RPC_RequestInsert(int paintingViewId, PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        if (ReadPaintingId() != 0) { Log("rechazado: la pared ya tiene un cuadro"); return; }

        PhotonView paintingView = PhotonView.Find(paintingViewId);
        if (paintingView == null) { Log($"rechazado: no existe un PhotonView con ID {paintingViewId}"); return; }

        var painting = paintingView.GetComponent<PaintingObject>();
        if (painting == null) { Log("rechazado: ese PhotonView no tiene PaintingObject"); return; }
        if (painting.IsPlaced) { Log("rechazado: el cuadro ya está puesto en otra pared"); return; }

        var use = paintingView.GetComponent<PhotonUseLockSync>();
        if (use != null)
        {
            int user = use.UserActorNumber;
            if (user != 0 && user != info.Sender.ActorNumber)
            {
                Log($"rechazado: el cuadro lo tiene el jugador {user}");
                return;
            }
        }

        Log($"aceptado: cuadro {paintingViewId} en la pared {photonView.ViewID}");
        WritePaintingId(paintingViewId);
    }

    [PunRPC]
    void RPC_RequestRemove(int paintingViewId)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        if (ReadPaintingId() == paintingViewId)
            WritePaintingId(0);
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(Key)) ApplyState();
    }

    public override void OnJoinedRoom() => ApplyState();

    void ApplyState()
    {
        if (!PhotonNetwork.InRoom) return;

        int id = ReadPaintingId();

        if (id == 0)
        {
            _slot.ApplyRemove();
            return;
        }

        if (_slot.Current != null && _slot.Current.GetComponent<PhotonView>().ViewID == id) return;

        PhotonView view = PhotonView.Find(id);
        var painting = view != null ? view.GetComponent<PaintingObject>() : null;
        if (painting != null) _slot.ApplyInsert(painting);
    }

    void Log(string message)
    {
        if (debugLogs) Debug.Log($"[PaintingSlot:{name}] {message}", this);
    }

    int ReadPaintingId()
    {
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        return props != null && props.TryGetValue(Key, out object value) && value is int id ? id : 0;
    }

    void WritePaintingId(int paintingViewId)
    {
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { Key, paintingViewId } });
    }
}
