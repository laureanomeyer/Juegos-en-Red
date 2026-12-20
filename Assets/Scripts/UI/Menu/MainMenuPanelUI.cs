using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuPanelUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Button joinRoomButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button lastRoomButton;
    [SerializeField] private TMP_Text lastRoomButtonText;

    public event Action OnCreateRoomClicked;
    public event Action OnJoinRoomClicked;
    public event Action OnLastRoomClicked;

    public string Nickname => nicknameInput != null ? nicknameInput.text.Trim() : "";
    public string LastRoom { get; private set; }

    private void Awake()
    {
        createRoomButton.onClick.AddListener(() => OnCreateRoomClicked?.Invoke());
        joinRoomButton.onClick.AddListener(() => OnJoinRoomClicked?.Invoke());

        SaveData save = ServiceLocator.Get<ISaveService>().Load();

        if (nicknameInput != null && !string.IsNullOrEmpty(save.nickname))
            nicknameInput.text = save.nickname;

        LastRoom = save.lastRoom;

        if (lastRoomButton != null)
        {
            lastRoomButton.onClick.AddListener(() => OnLastRoomClicked?.Invoke());
            lastRoomButton.gameObject.SetActive(!string.IsNullOrEmpty(LastRoom));
        }

        if (lastRoomButtonText != null)
            lastRoomButtonText.text = $"Volver a {LastRoom}";
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);

    public void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }
}
