using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

// Guarda la posición del jugador local en sus custom properties de Photon cada cierto tiempo.
// Photon conserva esas propiedades mientras el jugador está caído (PlayerTtl),
// así al reconectar sabemos dónde estaba. No se guarda nada en disco.
[RequireComponent(typeof(PhotonView))]
public class PlayerPositionSync : MonoBehaviourPun
{
    public const string POS_KEY = "pos";
    public const string ROT_KEY = "rotY";
    public const string ROOM_KEY = "posRoom";

    private const float MIN_DISTANCE = 0.1f; // si no se movió esto, no se manda nada
    [SerializeField] private float sendInterval = 1f; // cada cuánto se revisa

    private Vector3 lastSentPosition;
    private float timer;

    private void Start()
    {
        lastSentPosition = transform.position;
    }

    private void Update()
    {
        if (!photonView.IsMine || !PhotonNetwork.InRoom) return;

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

    // Lo usa el PlayerSpawner al reconectar: devuelve la última posición guardada de ese jugador
    // en la sala actual.
    public static bool TryGetSavedPose(Player player, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (player == null || !player.CustomProperties.TryGetValue(POS_KEY, out object pos))
            return false;

        // La posición es de otra sala: no sirve.
        if (!PhotonNetwork.InRoom
            || !player.CustomProperties.TryGetValue(ROOM_KEY, out object room)
            || (string)room != PhotonNetwork.CurrentRoom.Name)
            return false;

        position = (Vector3)pos;
        if (player.CustomProperties.TryGetValue(ROT_KEY, out object rotY))
            rotation = Quaternion.Euler(0f, (float)rotY, 0f);

        return true;
    }

    // Reinicio de partida: olvidar la posición (local y en el servidor) para aparecer en el spawn.
    // A diferencia de ClearLocalPose, mantiene el slot (capa / puerta).
    public static void ForgetPose()
    {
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

    // Sala nueva: no arrastrar la posición de la sala anterior.
    public static void ClearLocalPose()
    {
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(POS_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(ROT_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(ROOM_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(PlayerSpawner.SLOT_KEY); // el lugar (capa/puerta) también es por sala
    }
}
