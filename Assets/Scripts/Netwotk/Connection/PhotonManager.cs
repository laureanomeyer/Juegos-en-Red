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
    /// <summary>Intento actual, máximo de intentos y segundos que quedan antes de perder el lugar.</summary>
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

    // Reconexión seamless
    private const int PLAYER_TTL_MS = 30000;          // cuánto nos guarda el servidor el lugar al caernos
    private const int DISCONNECT_TIMEOUT_MS = 10000;  // sin respuesta del servidor durante esto = caída (10 s, el default de Photon)
    private const int MAX_RECONNECT_ATTEMPTS = 6;
    private const float FIRST_RETRY_DELAY = 1f;       // se duplica en cada intento (backoff exponencial)
    private const float MAX_RETRY_DELAY = 5f;
    private const float ATTEMPT_TIMEOUT = 8f;         // máximo que se espera la respuesta de un intento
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

    // Estado de la reconexión
    private Coroutine reconnectRoutine;
    private string rejoinRoomName;          // sala a la que hay que volver
    private float rejoinDeadline;           // Time.unscaledTime en el que vence el PlayerTTL
    private bool attemptFinished;           // el intento actual terminó (bien o mal)
    private bool rejoinTargetGone;          // la sala o nuestro lugar ya no existen: no tiene sentido reintentar
    private bool rejoinWhenOnMaster;
    private bool leavingOnPurpose;          // true solo cuando el jugador eligió salir (menú de pausa)        // el intento actual entró por ConnectUsingSettings: hay que pedir RejoinRoom al llegar al Master

    public bool IsReconnecting => isRejoining;

    public IReadOnlyDictionary<string, RoomInfo> CachedRoomList => cachedRoomList;
    // IsConnectedAndReady también da true en el NameServer (antes de llegar al Master),
    // y ahí Photon no deja crear/unirse a salas. Por eso pedimos además estar en el Master.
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

        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.AuthValues = new AuthenticationValues(GetUserId());
        PhotonNetwork.NetworkingClient.LoadBalancingPeer.DisconnectTimeout = DISCONNECT_TIMEOUT_MS;
        // Si la app pasa a segundo plano (alt-tab, mobile) se siguen mandando ACKs un rato,
        // así una minimización corta no cuenta como caída.
        PhotonNetwork.KeepAliveInBackground = 60f;
        PhotonNetwork.ConnectUsingSettings();
    }

    /// <summary>
    /// El UserId identifica al jugador para Photon y es lo que permite el rejoin.
    /// El guardado vive en Application.persistentDataPath, que es la MISMA carpeta para el Editor
    /// y para la Build en una misma PC. Sin esto, los dos clientes tendrían el mismo UserId y
    /// Photon rechaza al segundo ("UserId already joined the specified game").
    /// En el Editor se le agrega un sufijo: sigue siendo estable entre sesiones (el rejoin funciona)
    /// pero distinto al de la Build.
    /// </summary>
    private static string GetUserId()
    {
        string id = SaveService.GetOrCreateUserId();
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
            OnCreateFailed?.Invoke(NOT_READY_MSG);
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
        if (!IsReady)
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
        else OnJoinFailed?.Invoke(NOT_READY_MSG);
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
            // Camino alternativo: ReconnectAndRejoin no se pudo usar y nos reconectamos
            // "de cero" al Master Server. Desde acá pedimos volver a la sala con RejoinRoom,
            // que recupera el mismo ActorNumber y las propiedades del jugador (soft disconnect).
            // Si llegamos al Master porque falló un RejoinRoom, no reintentamos acá: lo hace
            // el bucle respetando el backoff.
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

        // Si ya estamos reconectando, este OnDisconnected es solo el fallo de un intento:
        // lo marcamos y el bucle de reintentos decide qué hacer.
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

    /// <summary>
    /// Caídas de red "transitorias": vale la pena intentar volver.
    /// No se reintenta si nos echaron, si falla la autenticación o si el servidor está lleno.
    /// </summary>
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
        // El servidor nos guarda el lugar PlayerTTL ms desde que ÉL detecta la caída.
        // Usamos ese mismo tiempo como presupuesto aproximado de los reintentos; si el lugar
        // vence antes, el servidor responde JoinFailedWithRejoinerNotFound y cortamos igual.
        rejoinDeadline = Time.unscaledTime + PLAYER_TTL_MS / 1000f;

        Debug.Log($"[PhotonManager] Conexión perdida ({cause}). Intentando volver a '{rejoinRoomName}'...");
        OnReconnecting?.Invoke();

        if (reconnectRoutine != null) StopCoroutine(reconnectRoutine);
        reconnectRoutine = StartCoroutine(ReconnectLoop());
    }

    /// <summary>
    /// Bucle de reconexión con backoff exponencial (1s, 2s, 4s... hasta MAX_RETRY_DELAY).
    /// Cada intento usa ReconnectAndRejoin (rápido, reutiliza el token de la sesión) y,
    /// si no se puede, se reconecta al Master y hace RejoinRoom (ver OnConnectedToMaster).
    /// El intento termina cuando entramos a la sala (OnJoinedRoom), falla (OnDisconnected /
    /// OnJoinRoomFailed) o vence ATTEMPT_TIMEOUT.
    /// </summary>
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

            if (!isRejoining) yield break;              // OnJoinedRoom: volvimos
            if (rejoinTargetGone) break;                 // la sala o nuestro lugar ya no existen

            // Si el intento quedó colgado, lo cortamos para que el próximo arranque limpio.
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

        // Seguimos conectados al Master (p. ej. falló un RejoinRoom): reintentamos el rejoin directo.
        if (state == ClientState.ConnectedToMasterServer)
            return PhotonNetwork.RejoinRoom(rejoinRoomName);

        if (state != ClientState.Disconnected && state != ClientState.PeerCreated)
            return true; // ya hay un intento en curso, lo dejamos terminar

        // Camino rápido: vuelve directo al Game Server de la sala con el token guardado.
        if (PhotonNetwork.ReconnectAndRejoin()) return true;

        // Camino alternativo: conexión nueva al Master; OnConnectedToMaster hace el RejoinRoom.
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
            ? "No existe una sala con ese nombre"
            : message;

        OnJoinFailed?.Invoke(friendly);
    }

    /// <summary>
    /// Decide si un RejoinRoom fallido merece otro intento.
    /// </summary>
    private void HandleRejoinFailed(short returnCode)
    {
        switch (returnCode)
        {
            // El servidor todavía no se dio cuenta de que nos caímos y nos ve "activos".
            // Pasa seguido cuando la caída fue corta: se reintenta en unos segundos.
            case ErrorCode.JoinFailedFoundActiveJoiner:
                Debug.Log("[PhotonManager] El servidor todavía nos ve conectados, reintento en breve");
                break;

            // La sala se cerró o venció el PlayerTTL y perdimos el lugar: no hay a dónde volver.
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
        rejoinRoomName = PhotonNetwork.CurrentRoom.Name; // se guarda ahora porque al caerse CurrentRoom queda en null

        SaveService.SaveNickname(PhotonNetwork.NickName);
        SaveService.SaveLastRoom(PhotonNetwork.CurrentRoom.Name);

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
        // Photon también llama a OnLeftRoom cuando se CAE la conexión estando en una sala
        // (justo antes de OnDisconnected). Si no salimos a propósito, no hacemos nada acá:
        // OnDisconnected decide si se reconecta o si vuelve al menú.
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