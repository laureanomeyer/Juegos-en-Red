using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(VictoryCondition))]
public class PhotonVictorySync : MonoBehaviourPunCallbacks
{
    const string VictoryKey = "victory";
    static readonly string[] GameKeyPrefixes = { "slot_", "use_", "plate_", "puzzle_", "traps_" };

    [SerializeField] bool debugLogs;

    VictoryCondition _victory;
    bool _restarting;

    void Awake() => _victory = GetComponent<VictoryCondition>();

    public override void OnEnable()
    {
        base.OnEnable();
        _victory.VictoryRequested += HandleVictoryRequested;
        _victory.RestartRequested += HandleRestartRequested;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        _victory.VictoryRequested -= HandleVictoryRequested;
        _victory.RestartRequested -= HandleRestartRequested;
    }

    void Start() => ApplyState();
    void HandleVictoryRequested()
    {
        if (!PhotonNetwork.InRoom) { _victory.ApplyVictory(true); return; }
        TryDeclareVictory();
    }

    void TryDeclareVictory()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
        if (ReadVictory() || !_victory.ConditionMet) return;

        Log("victoria");
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { VictoryKey, true } });
    }

    void HandleRestartRequested()
    {
        if (!PhotonNetwork.InRoom) { SceneManager.LoadScene(SceneManager.GetActiveScene().name); return; }
        if (PhotonNetwork.IsMasterClient) ResetRoom();
    }

    void ResetRoom()
    {
        if (_restarting || !PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
        _restarting = true;
        Log("reiniciando partida");

        PhotonNetwork.DestroyAll();

        var props = new Hashtable();
        foreach (var key in PhotonNetwork.CurrentRoom.CustomProperties.Keys)
            if (key is string s && IsGameKey(s)) props[s] = null;
        props[VictoryKey] = false;

        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
    }

    static bool IsGameKey(string key)
    {
        foreach (var prefix in GameKeyPrefixes)
            if (key.StartsWith(prefix)) return true;
        return false;
    }

    public override void OnRoomPropertiesUpdate(Hashtable changed)
    {
        if (!changed.ContainsKey(VictoryKey)) return;

        bool wasVictory = _victory.IsVictory;
        ApplyState();

        if (wasVictory && !ReadVictory())
        {
            Log("recargando escena");
            PlayerPositionSync.ForgetPose();
            PhotonNetwork.LoadLevel(SceneManager.GetActiveScene().name);
        }
    }

    public override void OnJoinedRoom() => ApplyState();

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        if (ReadVictory()) Invoke(nameof(ResetRoom), 2f);
        else TryDeclareVictory();
    }

    void ApplyState()
    {
        if (!PhotonNetwork.InRoom) return;
        _victory.ApplyVictory(ReadVictory());
    }

    bool ReadVictory()
    {
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        return props != null && props.TryGetValue(VictoryKey, out object value) && value is bool b && b;
    }

    void Log(string message)
    {
        if (debugLogs) Debug.Log($"[Victory] {message}", this);
    }
}