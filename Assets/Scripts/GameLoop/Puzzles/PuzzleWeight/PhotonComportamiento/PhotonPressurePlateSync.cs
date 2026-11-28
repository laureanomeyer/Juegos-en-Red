using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PhotonView), typeof(PressurePlate))]
public class PhotonPressurePlateSync : MonoBehaviourPunCallbacks
{
    [SerializeField] float settleTime = 0.25f;
    [SerializeField] bool debugLogs;
    PressurePlate _plate;

    string Key => "plate_" + photonView.ViewID;
    void Awake() => _plate = GetComponent<PressurePlate>();

    public override void OnEnable()
    {
        base.OnEnable();
        _plate.LocalWeightChanged += HandleLocalWeightChanged;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _plate.LocalWeightChanged -= HandleLocalWeightChanged;
        CancelInvoke(nameof(PublishLocalWeight));
    }

    void Start()
    {
        if (photonView.ViewID == 0)
        {
            Debug.LogError($"[PressurePlate] '{name}' tiene un PhotonView sin ViewID, no se va a sincronizar. Revisá el ID de escena.", this);
            enabled = false;
            return;
        }

        ApplyState();
    }

    void HandleLocalWeightChanged(PressurePlate _)
    {
        if (!PhotonNetwork.InRoom)
        {
            _plate.ApplyWeight(_plate.LocalWeight);
            return;
        }

        if (!PhotonNetwork.IsMasterClient) return; 

        CancelInvoke(nameof(PublishLocalWeight));
        Invoke(nameof(PublishLocalWeight), settleTime);
    }

    void PublishLocalWeight()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;

        int weight = _plate.LocalWeight;
        if (ReadWeight() == weight) return;

        Log($"peso {weight}");
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { Key, weight } });
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (PhotonNetwork.IsMasterClient) PublishLocalWeight();
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(Key)) ApplyState();
    }

    public override void OnJoinedRoom() => ApplyState();

    void ApplyState()
    {
        if (!PhotonNetwork.InRoom) return;
        _plate.ApplyWeight(ReadWeight());
    }

    int ReadWeight()
    {
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        return props != null && props.TryGetValue(Key, out object value) && value is int w ? w : 0;
    }

    void Log(string message)
    {
        if (debugLogs) Debug.Log($"[PressurePlate:{name}] {message}", this);
    }
}
