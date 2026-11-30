using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// NETWORKING. Sincroniza la victoria y el reinicio de la partida.
//
// - "victory" en las propiedades de la sala: quien se reconecta durante la pantalla de victoria la ve igual.
// - El Master declara la victoria y, al terminar la cuenta regresiva, reinicia:
//     1) DestroyAll(): borra los jugadores y limpia la caché de la sala (si no, un jugador
//        que se reconecte después vería jugadores duplicados).
//     2) Pone en null el estado de todos los puzzles y victory = false.
// - Cada cliente, al recibir victory = false, recarga la escena por su cuenta: PUN no avisa a los demás
//   si el Master recarga la MISMA escena (el nombre de escena en la sala no cambia).
//
// No necesita PhotonView (solo usa propiedades de la sala). Va junto a VictoryCondition.
[RequireComponent(typeof(VictoryCondition))]
public class PhotonVictorySync : MonoBehaviourPunCallbacks
{
    const string VictoryKey = "victory";

    // Prefijos de las propiedades de los puzzles (ver los otros Photon...Sync)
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

    // ───────────── Victoria ─────────────
    void HandleVictoryRequested()
    {
        if (!PhotonNetwork.InRoom) { _victory.ApplyVictory(true); return; }
        TryDeclareVictory();
    }

    // Todos los clientes llegan a la misma conclusión (los puzzles están sincronizados), pero escribe solo el Master
    void TryDeclareVictory()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
        if (ReadVictory() || !_victory.ConditionMet) return;

        Log("victoria");
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { VictoryKey, true } });
    }

    // ───────────── Reinicio ─────────────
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

    // ───────────── Estado replicado ─────────────
    public override void OnRoomPropertiesUpdate(Hashtable changed)
    {
        if (!changed.ContainsKey(VictoryKey)) return;

        bool wasVictory = _victory.IsVictory;
        ApplyState();

        // Se terminó la victoria: cada uno recarga la escena (vuelven a la sala central con todo reiniciado)
        if (wasVictory && !ReadVictory())
        {
            Log("recargando escena");
            PhotonNetwork.LoadLevel(SceneManager.GetActiveScene().name);
        }
    }

    public override void OnJoinedRoom() => ApplyState();

    // Si el Master se va en el medio, el nuevo retoma: declara la victoria o termina el reinicio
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