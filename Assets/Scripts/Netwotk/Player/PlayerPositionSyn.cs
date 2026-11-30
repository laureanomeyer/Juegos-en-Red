using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PhotonView))]
public class PlayerPositionSync : MonoBehaviourPun
{
    public const string POS_KEY = "pos";
    public const string ROT_KEY = "rotY";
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
            { ROT_KEY, transform.eulerAngles.y }
        });
    }

    // Lo usa el PlayerSpawner al reconectar
    public static bool TryGetSavedPose(Player player, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (player == null || !player.CustomProperties.TryGetValue(POS_KEY, out object pos))
            return false;

        position = (Vector3)pos;
        if (player.CustomProperties.TryGetValue(ROT_KEY, out object rotY))
            rotation = Quaternion.Euler(0f, (float)rotY, 0f);

        return true;
    }
}
