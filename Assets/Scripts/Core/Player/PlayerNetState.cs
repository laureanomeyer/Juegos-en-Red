using System;
using UnityEngine;


public struct PlayerNetState
{
    public const int SIZE = 5;

    private const byte TALKING = 1 << 0;
    private const byte IN_CENTRAL = 1 << 1;
    private const float PITCH_THRESHOLD = 1f; 

    public bool Talking;
    public bool InCentralRoom;
    public float Pitch;

    public byte[] ToBytes()
    {
        
        byte[] bytes = new byte[SIZE];

        byte mask = 0;
        if (Talking) mask |= TALKING;
        if (InCentralRoom) mask |= IN_CENTRAL;

        bytes[0] = mask;
        BitConverter.TryWriteBytes(new Span<byte>(bytes, 1, 4), Pitch);
        return bytes;
    }

    public static bool TryParse(byte[] bytes, out PlayerNetState state)
    {
        state = default;
        if (bytes == null || bytes.Length != SIZE) return false;

        state.Talking = (bytes[0] & TALKING) != 0;
        state.InCentralRoom = (bytes[0] & IN_CENTRAL) != 0;
        state.Pitch = BitConverter.ToSingle(bytes, 1);
        return true;
    }

    public bool IsDifferentFrom(PlayerNetState other) =>
        Talking != other.Talking
        || InCentralRoom != other.InCentralRoom
        || Mathf.Abs(Pitch - other.Pitch) > PITCH_THRESHOLD;
}