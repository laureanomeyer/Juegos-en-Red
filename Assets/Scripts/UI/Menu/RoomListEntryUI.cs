using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomListEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private Button selectButton;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private TMP_Text stateText;

    public void Setup(string roomName, int playerCount, int maxPlayers, bool hasPassword, bool isOpen, Action<string, bool> onSelected)
    {
        if (roomNameText != null) roomNameText.text = roomName;
        if (playerCountText != null) playerCountText.text = $"{playerCount}/{maxPlayers}";
        if (lockIcon != null) lockIcon.SetActive(hasPassword);

        bool isFull = playerCount >= maxPlayers;
        bool isJoinable = isOpen && !isFull;

        if (selectButton != null)
        {
            selectButton.interactable = isJoinable;
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(() => onSelected?.Invoke(roomName, hasPassword));
        }

        if (stateText != null)
        {
            ServiceLocator.TryGet(out ILocalizationService localization);
            if (!isOpen) stateText.text = localization != null ? localization.Get("Ui", "RoomInProgress", "En curso") : "En curso";
            else if (isFull) stateText.text = localization != null ? localization.Get("Ui", "RoomFull", "Llena") : "Llena";
            else stateText.text = string.Empty;
        }
    }
}
