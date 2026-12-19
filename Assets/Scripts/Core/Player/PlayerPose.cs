using System.Text;
using ExitGames.Client.Photon;
using UnityEngine;


public class PlayerPose
{
    
    private const byte TYPE_CODE = (byte)'S';
    private const int FIXED_SIZE = 4 * 4 + 2;

    public Vector3 Position;
    public float RotationY;
    public string Room = "";

    private static bool registered;

    public PlayerPose() { }

    public PlayerPose(Vector3 position, float rotationY, string room)
    {
        Position = position;
        RotationY = rotationY;
        Room = room ?? "";
    }


    public static void Register()
    {
        if (registered) return;

        registered = PhotonPeer.RegisterType(typeof(PlayerPose), TYPE_CODE, Serialize, Deserialize);
        if (!registered)
            Debug.LogError($"[PlayerPose] No se pudo registrar el tipo: el código {TYPE_CODE} ya está en uso.");
    }

    private static short Serialize(StreamBuffer outStream, object customObject)
    {
        var pose = (PlayerPose)customObject;


        byte[] room = Encoding.UTF8.GetBytes(pose.Room ?? "");
        byte[] bytes = new byte[FIXED_SIZE + room.Length];

        int index = 0; 
        Protocol.Serialize(pose.Position.x, bytes, ref index);
        Protocol.Serialize(pose.Position.y, bytes, ref index);
        Protocol.Serialize(pose.Position.z, bytes, ref index);
        Protocol.Serialize(pose.RotationY, bytes, ref index);
        Protocol.Serialize((short)room.Length, bytes, ref index);
        System.Buffer.BlockCopy(room, 0, bytes, index, room.Length);

        outStream.Write(bytes, 0, bytes.Length);
        return (short)bytes.Length;
    }

    private static object Deserialize(StreamBuffer inStream, short length)
    {
        byte[] bytes = new byte[length];
        inStream.Read(bytes, 0, length);

        var pose = new PlayerPose();

        int index = 0;
        Protocol.Deserialize(out pose.Position.x, bytes, ref index);
        Protocol.Deserialize(out pose.Position.y, bytes, ref index);
        Protocol.Deserialize(out pose.Position.z, bytes, ref index);
        Protocol.Deserialize(out pose.RotationY, bytes, ref index);
        Protocol.Deserialize(out short roomLength, bytes, ref index);
        pose.Room = Encoding.UTF8.GetString(bytes, index, roomLength);

        return pose;
    }
}