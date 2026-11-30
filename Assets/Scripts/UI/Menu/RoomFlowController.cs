using UnityEngine;

public class RoomFlowController : MonoBehaviour
{
    [SerializeField] private MainMenuPanelUI mainMenuPanel;
    [SerializeField] private CreateRoomPanelUI createRoomPanel;
    [SerializeField] private JoinRoomPanelUI joinRoomPanel;
    [SerializeField] private JoinPopupPanelUI joinPopupPanel;

    private string pendingRoomName;

    private void Awake()
    {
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

        if (PhotonManager.Instance == null)
        {
            Debug.LogError("[RoomFlowController] Falta el PhotonManager en la escena Menu.");
            return;
        }

        PhotonManager.Instance.OnCreateFailed += HandleFailure;
        PhotonManager.Instance.OnJoinFailed += HandleFailure;
        PhotonManager.Instance.OnRoomJoined += HideAll;
        PhotonManager.Instance.OnConnectionLost += HandleConnectionLost;
        PhotonManager.Instance.OnRoomListUpdated += joinRoomPanel.Refresh;
        PhotonManager.Instance.OnRejoinFailed += HandleRejoinFailed;

        joinRoomPanel.Refresh(PhotonManager.Instance.CachedRoomList);
    }

    private void OnDisable()
    {
        if (PhotonManager.Instance == null) return;

        PhotonManager.Instance.OnCreateFailed -= HandleFailure;
        PhotonManager.Instance.OnJoinFailed -= HandleFailure;
        PhotonManager.Instance.OnRoomJoined -= HideAll;
        PhotonManager.Instance.OnConnectionLost -= HandleConnectionLost;
        PhotonManager.Instance.OnRoomListUpdated -= joinRoomPanel.Refresh;
        PhotonManager.Instance.OnRejoinFailed -= HandleRejoinFailed;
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
        joinRoomPanel.Refresh(PhotonManager.Instance.CachedRoomList);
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
            createRoomPanel.SetStatus("Poné un nombre de sala");
            return;
        }

        createRoomPanel.SetStatus("Creando sala...");
        PhotonManager.Instance.CreateRoom(roomName.Trim(), password);
    }

    private void HandleRoomSelected(string roomName, bool hasPassword)
    {
        pendingRoomName = roomName;
        joinPopupPanel.Open(roomName, hasPassword);
    }

    private void HandleJoinConfirmed(string password)
    {
        if (string.IsNullOrEmpty(pendingRoomName)) return;

        joinPopupPanel.SetStatus("Buscando sala...");
        PhotonManager.Instance.JoinRoom(pendingRoomName, password);
    }

    private void HandleLastRoomClicked()
    {
        if (!TryApplyNickname()) return;

        string room = mainMenuPanel.LastRoom;
        if (string.IsNullOrEmpty(room)) return;

        // Primero intenta recuperar el lugar reservado; si no había, sigue en HandleRejoinFailed.
        mainMenuPanel.SetStatus("Volviendo a la sala...");
        PhotonManager.Instance.RejoinOrJoin(room);
    }

    // No había lugar reservado: entra como jugador nuevo (si la sala tiene contraseña, se la pide).
    private void HandleRejoinFailed(string room)
    {
        bool hasPassword = PhotonManager.Instance.CachedRoomList.TryGetValue(room, out var info)
                           && PhotonManager.Instance.RoomHasPassword(info);

        if (hasPassword)
        {
            ShowJoinRoomPanel();
            HandleRoomSelected(room, true);
            return;
        }

        PhotonManager.Instance.JoinRoom(room, "");
    }

    private bool TryApplyNickname()
    {
        string nick = mainMenuPanel.Nickname;

        if (string.IsNullOrWhiteSpace(nick))
        {
            mainMenuPanel.SetStatus("Poné un nickname");
            return false;
        }

        mainMenuPanel.SetStatus("");
        PhotonManager.Instance.SetNickname(nick);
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
        mainMenuPanel.SetStatus("Se perdió la conexión con el servidor");
    }
}