using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PhotonView), typeof(MazeTrapGroup))]
public class PhotonMazeTrapSync : MonoBehaviourPunCallbacks
{
    [SerializeField] bool debugLogs;

    MazeTrapGroup _group;

    string Key => "traps_" + photonView.ViewID;

    void Awake() => _group = GetComponent<MazeTrapGroup>();

    public override void OnEnable()
    {
        base.OnEnable();
        _group.DisableRequested += HandleDisableRequested;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _group.DisableRequested -= HandleDisableRequested;
    }

    void Start()
    {
        if (photonView.ViewID == 0)
        {
            Debug.LogError($"[MazeTraps] '{name}' tiene un PhotonView sin ViewID, no se va a sincronizar. Revisá el ID de escena.", this);
            enabled = false;
            return;
        }

        ApplyState();
    }

    void HandleDisableRequested()
    {
        if (!PhotonNetwork.InRoom)
        {
            _group.ApplyDisabled(_group.DisableDuration);
            return;
        }

        photonView.RPC(nameof(RPC_RequestDisable), RpcTarget.MasterClient);
    }

    [PunRPC]
    void RPC_RequestDisable(PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        int pressedAt = info.SentServerTimestamp;
        int cooldownMs = Mathf.RoundToInt(_group.Cooldown * 1000f);

        if (TryReadUntil(out int until) && unchecked(pressedAt - until) < cooldownMs)
        {
            Log("rechazado: todavía apagadas o en cooldown");
            return;
        }

        int newUntil = unchecked(pressedAt + Mathf.RoundToInt(_group.DisableDuration * 1000f));
        Log($"apagadas hasta {newUntil}");
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { Key, newUntil } });
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(Key)) ApplyState();
    }

    public override void OnJoinedRoom() => ApplyState();

    void ApplyState()
    {
        if (!PhotonNetwork.InRoom || !TryReadUntil(out int until)) return;

        int remainingMs = unchecked(until - PhotonNetwork.ServerTimestamp);
        if (remainingMs > 0) _group.ApplyDisabled(remainingMs / 1000f);
    }

    bool TryReadUntil(out int until)
    {
        until = 0;
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        if (props == null || !props.TryGetValue(Key, out object value) || value is not int v) return false;
        until = v;
        return true;
    }

    void Log(string message)
    {
        if (debugLogs) Debug.Log($"[MazeTraps:{name}] {message}", this);
    }
}