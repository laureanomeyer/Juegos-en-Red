using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PhotonView), typeof(MazePuzzle))]
public class PhotonMazePuzzleSync : MonoBehaviourPunCallbacks
{
    [SerializeField] bool debugLogs;

    MazePuzzle _puzzle;

    string Key => "puzzle_" + _puzzle.PuzzleId;

    void Awake() => _puzzle = GetComponent<MazePuzzle>();

    public override void OnEnable()
    {
        base.OnEnable();
        _puzzle.GoalReachedRequested += HandleGoalReachedRequested;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _puzzle.GoalReachedRequested -= HandleGoalReachedRequested;
    }

    void Start()
    {
        if (photonView.ViewID == 0)
        {
            Debug.LogError($"[MazePuzzle] '{name}' tiene un PhotonView sin ViewID, no se va a sincronizar. Revisá el ID de escena.", this);
            enabled = false;
            return;
        }

        ApplyState();
    }

    void HandleGoalReachedRequested(int goalIndex)
    {
        if (!PhotonNetwork.InRoom)
        {
            _puzzle.ApplyStage(goalIndex + 1);
            return;
        }

        photonView.RPC(nameof(RPC_RequestGoal), RpcTarget.MasterClient, goalIndex);
    }

    [PunRPC]
    void RPC_RequestGoal(int goalIndex)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        int stage = ReadStage();
        if (stage != goalIndex) { Log($"rechazado: meta {goalIndex} con la etapa en {stage}"); return; }

        Log($"aceptado: etapa {stage} -> {stage + 1}");
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { Key, stage + 1 } });
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(Key)) ApplyState();
    }

    public override void OnJoinedRoom() => ApplyState();

    void ApplyState()
    {
        if (!PhotonNetwork.InRoom) return;
        _puzzle.ApplyStage(ReadStage());
    }

    int ReadStage()
    {
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        return props != null && props.TryGetValue(Key, out object value) && value is int s ? s : 0;
    }

    void Log(string message)
    {
        if (debugLogs) Debug.Log($"[MazePuzzle:{name}] {message}", this);
    }
}