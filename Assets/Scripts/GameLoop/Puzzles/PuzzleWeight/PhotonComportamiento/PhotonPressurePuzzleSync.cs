using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PressurePlatePuzzle))]
public class PhotonPressurePuzzleSync : MonoBehaviourPunCallbacks
{
    PressurePlatePuzzle _puzzle;

    string Key => "puzzle_" + _puzzle.PuzzleId;

    void Awake() => _puzzle = GetComponent<PressurePlatePuzzle>();

    public override void OnEnable()
    {
        base.OnEnable();
        _puzzle.LatchRequested += HandleLatchRequested;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _puzzle.LatchRequested -= HandleLatchRequested;
    }

    void Start() => ApplyState();

    void HandleLatchRequested(PressurePlatePuzzle _)
    {
        if (!PhotonNetwork.InRoom) { _puzzle.ApplyLatched(true); return; }
        TryLatch();
    }
    void TryLatch()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
        if (ReadLatched() || !_puzzle.ConditionMet) return;

        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { Key, true } });
    }
    public override void OnMasterClientSwitched(Player newMasterClient) => TryLatch();

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(Key)) ApplyState();
    }

    public override void OnJoinedRoom() => ApplyState();

    void ApplyState()
    {
        if (!PhotonNetwork.InRoom) return;
        _puzzle.ApplyLatched(ReadLatched());
    }

    bool ReadLatched()
    {
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        return props != null && props.TryGetValue(Key, out object value) && value is bool b && b;
    }
}
