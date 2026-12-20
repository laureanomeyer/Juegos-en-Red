using UnityEngine;

public class RoomFlowController : MonoBehaviour
{
    [SerializeField] private MainMenuPanelUI mainMenuPanel;
    [SerializeField] private CreateRoomPanelUI createRoomPanel;
    [SerializeField] private JoinRoomPanelUI joinRoomPanel;
    [SerializeField] private JoinPopupPanelUI joinPopupPanel;

    private string pendingRoomName;
    private INetworkService network;
    private ILocalizationService localization;

    private void Awake()
    {
        localization = ServiceLocator.Get<ILocalizationService>();

        mainMenuPanel.OnCreateRoomClicked += ShowCreateRoomPanel;
        mainMenuPanel.OnJoinRoomClicked += ShowJoinRoomPanel;
        mainMenuPanel.OnLastRoomClicked += HandleLastRoomClicked;

        createRoomPanel.OnCreateRequested += HandleCreateRequested;
        createRoomPanel.OnCancelRequested += ShowMainMenu;

        joinRoomPanel.OnBackRequested += ShowMainMenu;
        joinRoomPanel.OnRoomSelected += HandleRoomSelected;

        joinPopupPanel.OnJoinConfirmed += HandleJoinConfirmed;
        joinPopupPanel.OnCancelRequested += joinPopupPanel.Close;
    }

    private void OnEnable()
    {
        ShowMainMenu();

        if (!ServiceLocator.TryGet(out network))
        {
            Debug.LogError("[RoomFlowController] No hay INetworkService registrado (falta el PhotonManager en la escena Menu).");
            return;
        }

        network.OnCreateFailed += HandleFailure;
        network.OnJoinFailed += HandleFailure;
        network.OnRoomJoined += HideAll;
        network.OnConnectionLost += HandleConnectionLost;
        network.OnRoomListUpdated += joinRoomPanel.Refresh;
        network.OnRejoinFailed += HandleRejoinFailed;

        joinRoomPanel.Refresh(network.Rooms);
    }

    private void OnDisable()
    {
        if (network == null) return;

        network.OnCreateFailed -= HandleFailure;
        network.OnJoinFailed -= HandleFailure;
        network.OnRoomJoined -= HideAll;
        network.OnConnectionLost -= HandleConnectionLost;
        network.OnRoomListUpdated -= joinRoomPanel.Refresh;
        network.OnRejoinFailed -= HandleRejoinFailed;
    }

    private void ShowMainMenu()
    {
        mainMenuPanel.Show();
        createRoomPanel.Hide();
        joinRoomPanel.Hide();
        joinPopupPanel.Close();
    }

    private void ShowCreateRoomPanel()
    {
        if (!TryApplyNickname()) return;

        mainMenuPanel.Hide();
        createRoomPanel.Show();
    }

    private void ShowJoinRoomPanel()
    {
        if (!TryApplyNickname()) return;

        mainMenuPanel.Hide();
        joinRoomPanel.Show();
        joinRoomPanel.Refresh(network.Rooms);
    }

    private void HideAll()
    {
        mainMenuPanel.Hide();
        createRoomPanel.Hide();
        joinRoomPanel.Hide();
        joinPopupPanel.Close();
    }

    private void HandleCreateRequested(string roomName, string password)
    {
        if (string.IsNullOrWhiteSpace(roomName))
        {
            createRoomPanel.SetStatus(T("RoomNameRequired", "Poné un nombre de sala"));
            return;
        }

        createRoomPanel.SetStatus(T("RoomCreating", "Creando sala..."));
        network.CreateRoom(roomName.Trim(), password);
    }

    private void HandleRoomSelected(string roomName, bool hasPassword)
    {
        pendingRoomName = roomName;
        joinPopupPanel.Open(roomName, hasPassword);
    }

    private void HandleJoinConfirmed(string password)
    {
        if (string.IsNullOrEmpty(pendingRoomName)) return;

        joinPopupPanel.SetStatus(T("RoomSearching", "Buscando sala..."));
        network.JoinRoom(pendingRoomName, password);
    }

    private void HandleLastRoomClicked()
    {
        if (!TryApplyNickname()) return;

        string room = mainMenuPanel.LastRoom;
        if (string.IsNullOrEmpty(room)) return;

        mainMenuPanel.SetStatus(T("RoomRejoining", "Volviendo a la sala..."));
        network.RejoinOrJoin(room);
    }

    private void HandleRejoinFailed(string room)
    {
        bool hasPassword = network.TryGetRoom(room, out var info) && info.HasPassword;

        if (hasPassword)
        {
            ShowJoinRoomPanel();
            HandleRoomSelected(room, true);
            return;
        }

        network.JoinRoom(room, "");
    }

    private bool TryApplyNickname()
    {
        string nick = mainMenuPanel.Nickname;

        if (string.IsNullOrWhiteSpace(nick))
        {
            mainMenuPanel.SetStatus(T("NicknameRequired", "Poné un nickname"));
            return false;
        }

        mainMenuPanel.SetStatus("");
        network.SetNickname(nick);
        return true;
    }

    private void HandleFailure(string message)
    {
        if (joinPopupPanel.gameObject.activeSelf) joinPopupPanel.SetStatus(message);
        else if (createRoomPanel.gameObject.activeSelf) createRoomPanel.SetStatus(message);
        else mainMenuPanel.SetStatus(message);
    }

    private void HandleConnectionLost()
    {
        ShowMainMenu();
        mainMenuPanel.SetStatus(T("ConnectionLostMsg", "Se perdió la conexión con el servidor"));
    }

    private const string UI_TABLE = "Ui";

    private string T(string key, string fallback) =>
        localization != null ? localization.Get(UI_TABLE, key, fallback) : fallback;
}