using Photon.Pun;
using Photon.Realtime;
using Photon.Voice.PUN;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[DefaultExecutionOrder(-100)]
public class PhotonManager : MonoBehaviourPunCallbacks, INetworkService
{
    private static PhotonManager Instance { get; set; }
    public event Action OnRoomJoined;
    public event Action<IReadOnlyList<RoomSummary>> OnRoomListUpdated;
    public event Action<string> OnCreateFailed;
    public event Action<string> OnJoinFailed;
    public event Action<string> OnPlayerEntered;
    public event Action<string> OnPartnerDisconnected;
    public event Action<string> OnPartnerRejoined;
    public event Action<string> OnPartnerLeft;
    public event Action OnReconnecting;
    public event Action OnReconnected;
    public event Action OnConnectionLost;
    public event Action<string> OnRejoinFailed;

    public event Action<int, int, float> OnReconnectAttempt;

    [Header("Escenas")]
    [SerializeField] private string menuSceneName = "Menu";
    [SerializeField] private string gameSceneName = "Game";

    [Header("Sala")]
    [SerializeField] private float recoverDelay = 2f;

    [Header("Voz")]
    [Tooltip("Máximo de segundos que se espera a que el cliente de voz salga de su sala antes de crear/unirse a otra")]
    [SerializeField] private float voiceLeaveTimeout = 4f;

    private const byte MAX_PLAYERS = 2;

    private const int PLAYER_TTL_MS = 30000;
    private const int DISCONNECT_TIMEOUT_MS = 10000;
    private const int MAX_RECONNECT_ATTEMPTS = 6;
    private const float FIRST_RETRY_DELAY = 1f;
    private const float MAX_RETRY_DELAY = 5f;
    private const float ATTEMPT_TIMEOUT = 8f;
    private const string PASSWORD_KEY = "pwd";
    private const string HAS_PASSWORD_KEY = "hasPwd";
    private string not_ready_msg;
    private string incorrectPswd;

    private readonly Dictionary<string, RoomInfo> cachedRoomList = new Dictionary<string, RoomInfo>();
    private readonly HashSet<int> inactiveActors = new HashSet<int>();
    private bool wasInRoom;
    private bool isRejoining;
    private string menuRejoinRoom;
    private Coroutine voiceWait;
    private Coroutine leaveRoutine;

    private Coroutine reconnectRoutine;
    private string rejoinRoomName;
    private float rejoinDeadline;
    private bool attemptFinished;
    private bool rejoinTargetGone;
    private bool rejoinWhenOnMaster;
    private bool leavingOnPurpose;

    public bool IsReconnecting => isRejoining;

    private ISaveService save;
    private ILocalizationService localization;

    public IReadOnlyList<RoomSummary> Rooms
    {
        get
        {
            var list = new List<RoomSummary>(cachedRoomList.Count);
            foreach (var info in cachedRoomList.Values)
                if (!info.RemovedFromList) list.Add(ToSummary(info));
            return list;
        }
    }

    public bool TryGetRoom(string roomName, out RoomSummary room)
    {
        if (!string.IsNullOrEmpty(roomName) && cachedRoomList.TryGetValue(roomName, out var info) && !info.RemovedFromList)
        {
            room = ToSummary(info);
            return true;
        }

        room = default;
        return false;
    }

    private RoomSummary ToSummary(RoomInfo info) =>
        new RoomSummary(info.Name, info.PlayerCount, info.MaxPlayers, info.IsOpen, RoomHasPassword(info));

    private static string NameOf(Player player) =>
        player == null ? "" : string.IsNullOrWhiteSpace(player.NickName) ? $"Jugador {player.ActorNumber}" : player.NickName;

    public bool IsReady => PhotonNetwork.IsConnectedAndReady && PhotonNetwork.Server == ServerConnection.MasterServer;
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

        save = ServiceLocator.Get<ISaveService>();
        localization = ServiceLocator.Get<ILocalizationService>();
        ServiceLocator.Register<INetworkService>(this);

        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.AuthValues = new AuthenticationValues(GetUserId(save));
        PhotonNetwork.NetworkingClient.LoadBalancingPeer.DisconnectTimeout = DISCONNECT_TIMEOUT_MS;

        PhotonNetwork.KeepAliveInBackground = 60f;
        PlayerPose.Register();
        PhotonNetwork.ConnectUsingSettings();
    }

    private void OnDestroy()
    {
        if (Instance == this) ServiceLocator.Unregister<INetworkService>(this);
    }

    public override void OnEnable()
    {
        base.OnEnable();
        if (localization == null) return;
        localization.OnLanguageChanged += UpdateLocalizedStrings;
        UpdateLocalizedStrings();
    }

    public override void OnDisable()
    {
        base.OnDisable();
        if (localization != null) localization.OnLanguageChanged -= UpdateLocalizedStrings;
    }

    private void UpdateLocalizedStrings()
    {
        not_ready_msg = localization.Get("NotReadyMsg");
        incorrectPswd = localization.Get("IncorrectPswd");
    }

    private static string GetUserId(ISaveService save)
    {
        string id = save.GetOrCreateUserId();
#if UNITY_EDITOR
        id += "-editor";
#endif
        return id;
    }

    public void SetNickname(string typed)
    {
        PhotonNetwork.NickName = string.IsNullOrWhiteSpace(typed)
            ? $"Player_{UnityEngine.Random.Range(100, 999)}"
            : typed.Trim();
    }

    public void CreateRoom(string roomName, string password)
    {
        if (!IsReady)
        {
            OnCreateFailed?.Invoke(not_ready_msg);
            return;
        }

        var options = new RoomOptions
        {
            MaxPlayers = MAX_PLAYERS,
            IsVisible = true,
            IsOpen = true,
            PlayerTtl = PLAYER_TTL_MS,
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
        if (!IsReady)
        {
            OnJoinFailed?.Invoke(not_ready_msg);
            return;
        }

        if (cachedRoomList.TryGetValue(roomName, out var info) && RoomHasPassword(info))
        {
            string realPassword = info.CustomProperties.TryGetValue(PASSWORD_KEY, out var pw) ? (string)pw : "";
            if (realPassword != enteredPassword)
            {
                OnJoinFailed?.Invoke(incorrectPswd);
                return;
            }
        }

        PlayerPositionSync.ClearLocalPose();
        RunWhenVoiceIdle(() => PhotonNetwork.JoinRoom(roomName));
    }

    public void RejoinOrJoin(string roomName)
    {
        if (!IsReady)
        {
            OnJoinFailed?.Invoke(not_ready_msg);
            return;
        }

        menuRejoinRoom = roomName;
        RunWhenVoiceIdle(() => PhotonNetwork.RejoinRoom(roomName));
    }

    private static bool RoomHasPassword(RoomInfo info)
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

        if (PhotonNetwork.InRoom)
        {
            leavingOnPurpose = true;
            PhotonNetwork.LeaveRoom(becomeInactive: true);
        }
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

        if (IsReady) action();
        else OnJoinFailed?.Invoke(not_ready_msg);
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
        if (isRejoining)
        {
            if (rejoinWhenOnMaster)
            {
                rejoinWhenOnMaster = false;
                if (!PhotonNetwork.RejoinRoom(rejoinRoomName)) attemptFinished = true;
            }
            return;
        }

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

        if (isRejoining)
        {
            Debug.Log($"[PhotonManager] Falló un intento de reconexión ({cause})");
            attemptFinished = true;
            return;
        }

        if (wasInRoom && IsRecoverable(cause) && !string.IsNullOrEmpty(rejoinRoomName))
        {
            StartReconnect(cause);
            return;
        }

        GiveUpAndReturnToMenu();
    }

    private static bool IsRecoverable(DisconnectCause cause)
    {
        switch (cause)
        {
            case DisconnectCause.ClientTimeout:
            case DisconnectCause.ServerTimeout:
            case DisconnectCause.Exception:
            case DisconnectCause.ExceptionOnConnect:
            case DisconnectCause.DisconnectByServerReasonUnknown:
                return true;
            default:
                return false;
        }
    }

    private void StartReconnect(DisconnectCause cause)
    {
        isRejoining = true;
        rejoinTargetGone = false;
        rejoinWhenOnMaster = false;

        rejoinDeadline = Time.unscaledTime + PLAYER_TTL_MS / 1000f;

        Debug.Log($"[PhotonManager] Conexión perdida ({cause}). Intentando volver a '{rejoinRoomName}'...");
        OnReconnecting?.Invoke();

        if (reconnectRoutine != null) StopCoroutine(reconnectRoutine);
        reconnectRoutine = StartCoroutine(ReconnectLoop());
    }

    private IEnumerator ReconnectLoop()
    {
        float delay = FIRST_RETRY_DELAY;

        for (int attempt = 1; attempt <= MAX_RECONNECT_ATTEMPTS; attempt++)
        {
            float remaining = rejoinDeadline - Time.unscaledTime;
            if (remaining <= 0f || rejoinTargetGone) break;

            OnReconnectAttempt?.Invoke(attempt, MAX_RECONNECT_ATTEMPTS, remaining);
            Debug.Log($"[PhotonManager] Reconexión: intento {attempt}/{MAX_RECONNECT_ATTEMPTS} (quedan {remaining:0.0}s)");

            attemptFinished = false;
            if (!TryStartAttempt()) attemptFinished = true;

            float waited = 0f;
            while (!attemptFinished && waited < ATTEMPT_TIMEOUT)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!isRejoining) yield break;
            if (rejoinTargetGone) break;

            if (!attemptFinished && PhotonNetwork.NetworkClientState != ClientState.Disconnected)
            {
                PhotonNetwork.Disconnect();
                float cut = 3f;
                while (PhotonNetwork.NetworkClientState != ClientState.Disconnected && cut > 0f)
                {
                    cut -= Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            yield return new WaitForSecondsRealtime(delay);
            delay = Mathf.Min(delay * 2f, MAX_RETRY_DELAY);
        }

        reconnectRoutine = null;
        if (isRejoining)
        {
            Debug.LogWarning("[PhotonManager] No se pudo volver a la sala. Volviendo al menú.");
            GiveUpAndReturnToMenu();
        }
    }

    private bool TryStartAttempt()
    {
        var state = PhotonNetwork.NetworkClientState;

        if (state == ClientState.ConnectedToMasterServer)
            return PhotonNetwork.RejoinRoom(rejoinRoomName);

        if (state != ClientState.Disconnected && state != ClientState.PeerCreated)
            return true;

        if (PhotonNetwork.ReconnectAndRejoin()) return true;

        rejoinWhenOnMaster = true;
        return PhotonNetwork.ConnectUsingSettings();
    }

    private void GiveUpAndReturnToMenu()
    {
        if (reconnectRoutine != null)
        {
            StopCoroutine(reconnectRoutine);
            reconnectRoutine = null;
        }

        isRejoining = false;
        rejoinWhenOnMaster = false;
        rejoinRoomName = null;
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

        OnRoomListUpdated?.Invoke(Rooms);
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
            HandleRejoinFailed(returnCode);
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
            ? localization.Get("Ui", "RoomNotFound", "No existe una sala con ese nombre")
            : message;

        OnJoinFailed?.Invoke(friendly);
    }

    private void HandleRejoinFailed(short returnCode)
    {
        switch (returnCode)
        {
            case ErrorCode.JoinFailedFoundActiveJoiner:
                Debug.Log("[PhotonManager] El servidor todavía nos ve conectados, reintento en breve");
                break;

            case ErrorCode.GameDoesNotExist:
            case ErrorCode.JoinFailedWithRejoinerNotFound:
                rejoinTargetGone = true;
                break;
        }

        attemptFinished = true;
    }

    public override void OnJoinedRoom()
    {
        wasInRoom = true;
        menuRejoinRoom = null;
        leavingOnPurpose = false;
        rejoinRoomName = PhotonNetwork.CurrentRoom.Name;

        save.SaveNickname(PhotonNetwork.NickName);
        save.SaveLastRoom(PhotonNetwork.CurrentRoom.Name);

        if (isRejoining)
        {
            isRejoining = false;
            if (reconnectRoutine != null)
            {
                StopCoroutine(reconnectRoutine);
                reconnectRoutine = null;
            }

            Debug.Log($"[PhotonManager] Reconectado a '{rejoinRoomName}' con el mismo ActorNumber ({PhotonNetwork.LocalPlayer.ActorNumber})");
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
        if (isRejoining || !leavingOnPurpose) return;

        leavingOnPurpose = false;
        wasInRoom = false;
        rejoinRoomName = null;
        isRejoining = false;
        inactiveActors.Clear();

        GoToMenu();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (inactiveActors.Remove(newPlayer.ActorNumber))
            OnPartnerRejoined?.Invoke(NameOf(newPlayer));
        else
            OnPlayerEntered?.Invoke(NameOf(newPlayer));
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (otherPlayer.IsInactive)
        {
            inactiveActors.Add(otherPlayer.ActorNumber);
            OnPartnerDisconnected?.Invoke(NameOf(otherPlayer));
        }
        else
        {
            inactiveActors.Remove(otherPlayer.ActorNumber);
            OnPartnerLeft?.Invoke(NameOf(otherPlayer));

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
            { PlayerPositionSync.POSE_KEY, null }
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
