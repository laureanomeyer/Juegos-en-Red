using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using Photon.Voice.PUN;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[DefaultExecutionOrder(-100)]
public class PhotonManager : MonoBehaviourPunCallbacks
{
    public static PhotonManager Instance { get; private set; }
    public event Action OnRoomJoined;
    public event Action<IReadOnlyDictionary<string, RoomInfo>> OnRoomListUpdated;
    public event Action<string> OnCreateFailed;
    public event Action<string> OnJoinFailed;
    public event Action<Player> OnPlayerEntered;
    public event Action<Player> OnPartnerDisconnected;
    public event Action<Player> OnPartnerRejoined;
    public event Action<Player> OnPartnerLeft;
    public event Action OnReconnecting;
    public event Action OnReconnected;
    public event Action OnConnectionLost;
    public event Action<string> OnRejoinFailed;

    [Header("Escenas")]
    [SerializeField] private string menuSceneName = "Menu";
    [SerializeField] private string gameSceneName = "Game";

    [Header("Sala")]
    [SerializeField] private int playerTtlMs = 15000;
    [SerializeField] private float recoverDelay = 2f;

    [Header("Voz")]
    [Tooltip("Máximo de segundos que se espera a que el cliente de voz salga de su sala antes de crear/unirse a otra")]
    [SerializeField] private float voiceLeaveTimeout = 4f;

    private const byte MAX_PLAYERS = 2;
    private const string PASSWORD_KEY = "pwd";
    private const string HAS_PASSWORD_KEY = "hasPwd";
    private const string NOT_READY_MSG = "Todavía conectando al servidor, esperá un segundo e intentá de nuevo";

    private readonly Dictionary<string, RoomInfo> cachedRoomList = new Dictionary<string, RoomInfo>();
    private readonly HashSet<int> inactiveActors = new HashSet<int>();
    private bool wasInRoom;
    private bool isRejoining;
    private string menuRejoinRoom;
    private Coroutine voiceWait;
    private Coroutine leaveRoutine;

    public IReadOnlyDictionary<string, RoomInfo> CachedRoomList => cachedRoomList;
    public bool IsReady => PhotonNetwork.IsConnectedAndReady;
    public bool IsInRoom => PhotonNetwork.InRoom;
    public bool IsMaster => PhotonNetwork.IsMasterClient;

    public int ActivePlayerCount
    {
        get
        {
            if (!PhotonNetwork.InRoom) return 0;
            int count = 0;
            foreach (var p in PhotonNetwork.PlayerList)
                if (!p.IsInactive) count++;
            return count;
        }
    }

    public bool HasPartner => ActivePlayerCount >= MAX_PLAYERS;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.AuthValues = new AuthenticationValues(SaveService.GetOrCreateUserId());
        PhotonNetwork.NetworkingClient.LoadBalancingPeer.DisconnectTimeout = 20000;
        PhotonNetwork.ConnectUsingSettings();
    }

    public void SetNickname(string typed)
    {
        PhotonNetwork.NickName = string.IsNullOrWhiteSpace(typed)
            ? $"Player_{UnityEngine.Random.Range(100, 999)}"
            : typed.Trim();
    }

    public void CreateRoom(string roomName, string password)
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            OnCreateFailed?.Invoke(NOT_READY_MSG);
            return;
        }

        var options = new RoomOptions
        {
            MaxPlayers = MAX_PLAYERS,
            IsVisible = true,
            IsOpen = true,
            PlayerTtl = playerTtlMs,
            EmptyRoomTtl = 0,
            DeleteNullProperties = true,
            CustomRoomProperties = new Hashtable
            {
                { PASSWORD_KEY, password ?? "" },
                { HAS_PASSWORD_KEY, !string.IsNullOrEmpty(password) }
            },
            CustomRoomPropertiesForLobby = new[] { PASSWORD_KEY, HAS_PASSWORD_KEY }
        };

        PlayerPositionSync.ClearLocalPose();
        RunWhenVoiceIdle(() => PhotonNetwork.CreateRoom(roomName, options));
    }

    public void JoinRoom(string roomName, string enteredPassword)
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            OnJoinFailed?.Invoke(NOT_READY_MSG);
            return;
        }

        if (cachedRoomList.TryGetValue(roomName, out var info) && RoomHasPassword(info))
        {
            string realPassword = info.CustomProperties.TryGetValue(PASSWORD_KEY, out var pw) ? (string)pw : "";
            if (realPassword != enteredPassword)
            {
                OnJoinFailed?.Invoke("Contraseña incorrecta");
                return;
            }
        }

        PlayerPositionSync.ClearLocalPose();
        RunWhenVoiceIdle(() => PhotonNetwork.JoinRoom(roomName));
    }

    public void RejoinOrJoin(string roomName)
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            OnJoinFailed?.Invoke(NOT_READY_MSG);
            return;
        }

        menuRejoinRoom = roomName;
        RunWhenVoiceIdle(() => PhotonNetwork.RejoinRoom(roomName));
    }

    public bool RoomHasPassword(RoomInfo info)
    {
        return info != null
            && info.CustomProperties.TryGetValue(HAS_PASSWORD_KEY, out var hp)
            && (bool)hp;
    }

    public void LeaveRoom()
    {
        if (!PhotonNetwork.InRoom)
        {
            GoToMenu();
            return;
        }

        if (leaveRoutine != null) return;
        leaveRoutine = StartCoroutine(LeaveWhenVoiceSettled());
    }

    private IEnumerator LeaveWhenVoiceSettled()
    {
        var voice = PunVoiceClient.Instance;
        var client = voice != null ? voice.Client : null;

        if (client != null)
            Debug.Log($"[PhotonManager] Estado de Voice al salir: {client.State}");

        float timeout = voiceLeaveTimeout;
        while (client != null && VoiceEnteringRoom(client) && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        leaveRoutine = null;

        if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom(becomeInactive: true);
        else GoToMenu();
    }

    private static bool VoiceEnteringRoom(LoadBalancingClient c) =>
        !c.InRoom
        && c.State != ClientState.Disconnected
        && c.State != ClientState.PeerCreated;
    private void RunWhenVoiceIdle(Action action)
    {
        if (voiceWait != null) StopCoroutine(voiceWait);
        voiceWait = StartCoroutine(WaitForVoiceIdle(action));
    }

    private IEnumerator WaitForVoiceIdle(Action action)
    {
        var voice = PunVoiceClient.Instance;
        var client = voice != null ? voice.Client : null;

        float timeout = voiceLeaveTimeout;
        while (client != null && VoiceBusy(client) && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        voiceWait = null;

        if (PhotonNetwork.IsConnectedAndReady) action();
    }

    private static bool VoiceBusy(LoadBalancingClient c) =>
        c.InRoom
        || c.State == ClientState.Joining
        || c.State == ClientState.Leaving
        || c.State == ClientState.DisconnectingFromMasterServer
        || c.State == ClientState.ConnectingToGameServer
        || c.State == ClientState.ConnectedToGameServer
        || c.State == ClientState.DisconnectingFromGameServer;

    public override void OnConnectedToMaster()
    {
        if (isRejoining) return;

        cachedRoomList.Clear();
        PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("[PhotonManager] En el lobby de Photon, listo para crear / unirse a salas");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        if (cause == DisconnectCause.DisconnectByClientLogic) return;

        bool transient = cause == DisconnectCause.ClientTimeout || cause == DisconnectCause.ServerTimeout;

        if (transient && wasInRoom && !isRejoining)
        {
            isRejoining = true;
            OnReconnecting?.Invoke();

            if (!PhotonNetwork.ReconnectAndRejoin())
                GiveUpAndReturnToMenu();
            return;
        }

        GiveUpAndReturnToMenu();
    }

    private void GiveUpAndReturnToMenu()
    {
        isRejoining = false;
        wasInRoom = false;
        inactiveActors.Clear();

        OnConnectionLost?.Invoke();
        GoToMenu();

        CancelInvoke(nameof(RecoverConnection));
        Invoke(nameof(RecoverConnection), recoverDelay);
    }

    private void RecoverConnection()
    {
        var state = PhotonNetwork.NetworkClientState;

        if (state == ClientState.ConnectedToMasterServer)
            PhotonNetwork.JoinLobby();
        else if (state == ClientState.Disconnected || state == ClientState.PeerCreated)
            PhotonNetwork.ConnectUsingSettings();
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        foreach (var info in roomList)
        {
            if (info.RemovedFromList) cachedRoomList.Remove(info.Name);
            else cachedRoomList[info.Name] = info;
        }

        OnRoomListUpdated?.Invoke(cachedRoomList);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"[PhotonManager] No se pudo crear la sala: {message}");
        OnCreateFailed?.Invoke(message);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"[PhotonManager] No se pudo unir a la sala: {message}");


        if (isRejoining)
        {
            GiveUpAndReturnToMenu();
            return;
        }

        if (!string.IsNullOrEmpty(menuRejoinRoom))
        {
            string room = menuRejoinRoom;
            menuRejoinRoom = null;
            OnRejoinFailed?.Invoke(room);
            return;
        }

        string friendly = returnCode == ErrorCode.GameDoesNotExist
            ? "No existe una sala con ese nombre"
            : message;

        OnJoinFailed?.Invoke(friendly);
    }

    public override void OnJoinedRoom()
    {
        wasInRoom = true;
        menuRejoinRoom = null;

        SaveService.SaveNickname(PhotonNetwork.NickName);
        SaveService.SaveLastRoom(PhotonNetwork.CurrentRoom.Name);

        if (isRejoining)
        {
            isRejoining = false;
            OnReconnected?.Invoke();
            return;
        }

        inactiveActors.Clear();
        Debug.Log($"[PhotonManager] Unido a '{PhotonNetwork.CurrentRoom.Name}' ({PhotonNetwork.CurrentRoom.PlayerCount}/{MAX_PLAYERS})");
        OnRoomJoined?.Invoke();

        if (PhotonNetwork.IsMasterClient && SceneManager.GetActiveScene().name != gameSceneName)
            PhotonNetwork.LoadLevel(gameSceneName);
    }

    public override void OnLeftRoom()
    {
        wasInRoom = false;
        isRejoining = false;
        inactiveActors.Clear();

        GoToMenu();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (inactiveActors.Remove(newPlayer.ActorNumber))
            OnPartnerRejoined?.Invoke(newPlayer);
        else
            OnPlayerEntered?.Invoke(newPlayer);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (otherPlayer.IsInactive)
        {
            inactiveActors.Add(otherPlayer.ActorNumber);
            OnPartnerDisconnected?.Invoke(otherPlayer);
        }
        else
        {
            inactiveActors.Remove(otherPlayer.ActorNumber);
            OnPartnerLeft?.Invoke(otherPlayer);

            if (ActivePlayerCount == 1) StartCoroutine(RestartGameplay());
        }
    }

    private IEnumerator RestartGameplay()
    {
        yield return null;

        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || ActivePlayerCount != 1) yield break;
        Debug.Log("[PhotonManager] Quedé solo: reinicio el gameplay y vuelvo a la sala central");

        var reset = new Hashtable();
        foreach (var key in PhotonNetwork.CurrentRoom.CustomProperties.Keys)
            if (!PASSWORD_KEY.Equals(key) && !HAS_PASSWORD_KEY.Equals(key))
                reset[key] = null;
        if (reset.Count > 0) PhotonNetwork.CurrentRoom.SetCustomProperties(reset);

        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable
        {
            { PlayerPositionSync.POS_KEY, null },
            { PlayerPositionSync.ROT_KEY, null },
            { PlayerPositionSync.ROOM_KEY, null }
        });
        PlayerPositionSync.ClearLocalPose();

        float timeout = 2f;
        while (timeout > 0f && RoomHasAnyKey(reset))
        {
            timeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        PhotonNetwork.DestroyAll();
        PhotonNetwork.LoadLevel(gameSceneName);
    }

    private static bool RoomHasAnyKey(Hashtable keys)
    {
        foreach (var key in keys.Keys)
            if (PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(key)) return true;
        return false;
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log($"[PhotonManager] Nuevo Master: {newMasterClient.NickName}");
    }

    private void GoToMenu()
    {
        if (SceneManager.GetActiveScene().name != menuSceneName)
            SceneManager.LoadScene(menuSceneName);
    }
}