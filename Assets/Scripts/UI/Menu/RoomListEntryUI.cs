using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class RoomListEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private Button selectButton;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private TMP_Text stateText;

    private bool isOpen;
    private bool isFull;

    public void Setup(string roomName, int playerCount, int maxPlayers, bool hasPassword, bool isOpen, Action<string, bool> onSelected)
    {
        if (roomNameText != null) roomNameText.text = roomName;
        if (playerCountText != null) playerCountText.text = $"{playerCount}/{maxPlayers}";
        if (lockIcon != null) lockIcon.SetActive(hasPassword);

        this.isOpen = isOpen;
        isFull = playerCount >= maxPlayers;
        bool isJoinable = isOpen && !isFull;

        if (selectButton != null)
        {
            selectButton.interactable = isJoinable;
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(() => onSelected?.Invoke(roomName, hasPassword));
        }

        RefreshStateText();
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    private void OnLocaleChanged(Locale _) => RefreshStateText();

    private void RefreshStateText()
    {
        if (stateText == null) return;

        if (!isOpen) stateText.text = Loc.Get(LocKeys.RoomStateInProgress);
        else if (isFull) stateText.text = Loc.Get(LocKeys.RoomStateFull);
        else stateText.text = string.Empty;
    }
}