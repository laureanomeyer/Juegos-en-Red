using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PhotonView))]
public class PlayerPositionSync : MonoBehaviourPun
{
    public const string POS_KEY = "pos";
    public const string ROT_KEY = "rotY";
    public const string ROOM_KEY = "posRoom";

    private const float MIN_DISTANCE = 0.1f;
    [SerializeField] private float sendInterval = 1f; // cada cuánto se revisa

    private Vector3 lastSentPosition;
    private float timer;

    // Última pose del jugador local, guardada EN MEMORIA cada frame.
    // Las Custom Properties se mandan cada 1 s, así que al caerse pueden tener hasta 1 s de atraso
    // (y mientras no hay red no se pueden mandar). Esta copia local es exacta al momento del corte
    // y sobrevive aunque Photon destruya el Player, porque es estática.
    private static bool hasLocalPose;
    private static Vector3 localPosition;
    private static Quaternion localRotation;
    private static string localPoseRoom;

    private void Start()
    {
        lastSentPosition = transform.position;
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        // Solo se actualiza mientras hay conexión: así queda la pose del momento exacto del corte.
        if (PhotonNetwork.InRoom)
        {
            hasLocalPose = true;
            localPosition = transform.position;
            localRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            localPoseRoom = PhotonNetwork.CurrentRoom.Name;
        }

        if (!PhotonNetwork.InRoom) return;

        timer += Time.deltaTime;
        if (timer < sendInterval) return;
        timer = 0f;

        if ((transform.position - lastSentPosition).sqrMagnitude < MIN_DISTANCE * MIN_DISTANCE) return;

        lastSentPosition = transform.position;
        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable
        {
            { POS_KEY, transform.position },
            { ROT_KEY, transform.eulerAngles.y },
            { ROOM_KEY, PhotonNetwork.CurrentRoom.Name }
        });
    }

    public static bool TryGetSavedPose(Player player, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (player == null || !player.CustomProperties.TryGetValue(POS_KEY, out object pos))
            return false;

        if (!PhotonNetwork.InRoom
            || !player.CustomProperties.TryGetValue(ROOM_KEY, out object room)
            || (string)room != PhotonNetwork.CurrentRoom.Name)
            return false;

        position = (Vector3)pos;
        if (player.CustomProperties.TryGetValue(ROT_KEY, out object rotY))
            rotation = Quaternion.Euler(0f, (float)rotY, 0f);

        return true;
    }

    /// <summary>
    /// Pose local guardada al momento del corte. Se usa solo al reconectar.
    /// Se consume: después de leerla se borra, para que no se use en un spawn normal.
    /// </summary>
    public static bool TryTakeLocalPose(out Vector3 position, out Quaternion rotation)
    {
        position = localPosition;
        rotation = localRotation;

        bool valid = hasLocalPose
                     && PhotonNetwork.InRoom
                     && localPoseRoom == PhotonNetwork.CurrentRoom.Name;

        hasLocalPose = false;
        return valid;
    }

    private static void ClearLocalCache()
    {
        hasLocalPose = false;
        localPoseRoom = null;
    }

    public static void ForgetPose()
    {
        ClearLocalCache();

        if (PhotonNetwork.InRoom)
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable
            {
                { POS_KEY, null },
                { ROT_KEY, null },
                { ROOM_KEY, null }
            });

        PhotonNetwork.LocalPlayer.CustomProperties.Remove(POS_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(ROT_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(ROOM_KEY);
    }

    public static void ClearLocalPose()
    {
        ClearLocalCache();
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(POS_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(ROT_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(ROOM_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(PlayerSpawner.SLOT_KEY);
    }
}
