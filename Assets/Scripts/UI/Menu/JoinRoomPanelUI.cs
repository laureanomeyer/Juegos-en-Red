using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class JoinRoomPanelUI : MonoBehaviour
{
    [SerializeField] private Button backButton;
    [SerializeField] private Transform roomListContent;
    [SerializeField] private RoomListEntryUI roomListEntryPrefab;

    public event Action OnBackRequested;
    public event Action<string, bool> OnRoomSelected;

    private readonly List<GameObject> spawnedEntries = new List<GameObject>();

    private void Awake()
    {
        backButton.onClick.AddListener(() => OnBackRequested?.Invoke());
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);

    public void Refresh(IReadOnlyList<RoomSummary> rooms)
    {
        foreach (var entry in spawnedEntries)
        {
            Destroy(entry);
        }
        spawnedEntries.Clear();

        if (rooms == null || roomListEntryPrefab == null || roomListContent == null) return;

        foreach (RoomSummary room in rooms)
        {
            RoomListEntryUI entryUI = Instantiate(roomListEntryPrefab, roomListContent);

            entryUI.Setup(room.Name, room.PlayerCount, room.MaxPlayers, room.HasPassword, room.IsOpen,
                (roomName, hasPwd) => OnRoomSelected?.Invoke(roomName, hasPwd));

            spawnedEntries.Add(entryUI.gameObject);
        }
    }
}
