using System;
using System.Collections.Generic;

public readonly struct RoomSummary
{
    public readonly string Name;
    public readonly int PlayerCount;
    public readonly int MaxPlayers;
    public readonly bool IsOpen;
    public readonly bool HasPassword;

    public RoomSummary(string name, int playerCount, int maxPlayers, bool isOpen, bool hasPassword)
    {
        Name = name;
        PlayerCount = playerCount;
        MaxPlayers = maxPlayers;
        IsOpen = isOpen;
        HasPassword = hasPassword;
    }
}

public interface INetworkService
{
    event Action OnRoomJoined;
    event Action<IReadOnlyList<RoomSummary>> OnRoomListUpdated;
    event Action<string> OnCreateFailed;
    event Action<string> OnJoinFailed;
    event Action<string> OnRejoinFailed;

    event Action<string> OnPlayerEntered;
    event Action<string> OnPartnerDisconnected;
    event Action<string> OnPartnerRejoined;
    event Action<string> OnPartnerLeft;

    event Action OnReconnecting;
    event Action<int, int, float> OnReconnectAttempt;
    event Action OnReconnected;
    event Action OnConnectionLost;

    bool IsReady { get; }
    bool IsInRoom { get; }
    bool IsMaster { get; }
    bool HasPartner { get; }
    bool IsReconnecting { get; }
    IReadOnlyList<RoomSummary> Rooms { get; }

    bool TryGetRoom(string roomName, out RoomSummary room);
    void SetNickname(string typed);
    void CreateRoom(string roomName, string password);
    void JoinRoom(string roomName, string enteredPassword);
    void RejoinOrJoin(string roomName);
    void LeaveRoom();
}
