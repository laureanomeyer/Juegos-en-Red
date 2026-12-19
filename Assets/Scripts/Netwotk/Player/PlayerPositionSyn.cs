using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(PhotonView))]
public class PlayerPositionSync : MonoBehaviourPun, IPunObservable
{
    public const string POSE_KEY = "pose";

    private const float MIN_DISTANCE = 0.1f;
    private const float FULL_SYNC_INTERVAL = 0.5f; // reenvío aunque nada cambie, por si se perdió un paquete
    private const float MAX_HEAD_PITCH = 60f;
    private const float HEAD_TURN_SPEED = 360f;    // grados por segundo

    [SerializeField] private float sendInterval = 1f; // cada cuánto se revisa
    [Tooltip("Muestra en consola los paquetes de estado enviados y recibidos")]
    [SerializeField] private bool debugLogs;

    private Vector3 lastSentPosition;
    private float timer;

    private RadioPushToTalk radio;
    private PlayerLook look;
    private Transform head;          // hueso de la cabeza, solo si el modelo es Humanoid
    private PlayerNetState lastSent;
    private float nextFullSync;
    private float remotePitch;
    private float shownPitch;


    private static bool hasLocalPose;
    private static Vector3 localPosition;
    private static Quaternion localRotation;
    private static string localPoseRoom;

    private void Awake()
    {
        radio = GetComponentInChildren<RadioPushToTalk>(true);
        look = GetComponentInChildren<PlayerLook>(true);


        if (photonView.ObservedComponents == null)
            photonView.ObservedComponents = new List<Component>();
        if (!photonView.ObservedComponents.Contains(this))
            photonView.ObservedComponents.Add(this);
        if (photonView.Synchronization == ViewSynchronization.Off)
            photonView.Synchronization = ViewSynchronization.UnreliableOnChange;
    }

    private void Start()
    {
        lastSentPosition = transform.position;

        var animator = GetComponentInChildren<Animator>(true);
        if (!photonView.IsMine && animator != null && animator.isHuman)
            head = animator.GetBoneTransform(HumanBodyBones.Head);
    }


    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            PlayerNetState state = ReadLocalState();

            if (!state.IsDifferentFrom(lastSent) && Time.time < nextFullSync)
            {
                stream.SendNext(null);
                return;
            }

            byte[] bytes = state.ToBytes();
            stream.SendNext(bytes);
            lastSent = state;
            nextFullSync = Time.time + FULL_SYNC_INTERVAL;

            if (debugLogs) Debug.Log($"[PlayerState] Enviado: {System.BitConverter.ToString(bytes)}", this);
        }
        else if (stream.ReceiveNext() is byte[] bytes && PlayerNetState.TryParse(bytes, out var state))
        {
            remotePitch = state.Pitch;
            if (radio != null) radio.ApplyRemoteState(state.Talking, state.InCentralRoom);

            if (debugLogs) Debug.Log($"[PlayerState] Recibido: {System.BitConverter.ToString(bytes)}", this);
        }
    }

    private PlayerNetState ReadLocalState() => new PlayerNetState
    {
        Talking = radio != null && radio.IsPressing,
        InCentralRoom = radio == null || radio.InCentralRoom,
        Pitch = look != null ? look.Pitch : 0f
    };

    private void LateUpdate()
    {
        if (head == null) return;

        float target = Mathf.Clamp(remotePitch, -MAX_HEAD_PITCH, MAX_HEAD_PITCH);
        shownPitch = Mathf.MoveTowards(shownPitch, target, HEAD_TURN_SPEED * Time.deltaTime);
        head.rotation = Quaternion.AngleAxis(shownPitch, transform.right) * head.rotation;
    }

    private void Update()
    {
        if (!photonView.IsMine) return;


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
            { POSE_KEY, new PlayerPose(transform.position, transform.eulerAngles.y, PhotonNetwork.CurrentRoom.Name) }
        });
    }

    public static bool TryGetSavedPose(Player player, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (player == null || !PhotonNetwork.InRoom) return false;
        if (!player.CustomProperties.TryGetValue(POSE_KEY, out object value) || value is not PlayerPose pose) return false;
        if (pose.Room != PhotonNetwork.CurrentRoom.Name) return false;

        position = pose.Position;
        rotation = Quaternion.Euler(0f, pose.RotationY, 0f);
        return true;
    }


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
                { POSE_KEY, null }
            });

        PhotonNetwork.LocalPlayer.CustomProperties.Remove(POSE_KEY);
    }

    public static void ClearLocalPose()
    {
        ClearLocalCache();
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(POSE_KEY);
        PhotonNetwork.LocalPlayer.CustomProperties.Remove(PlayerSpawner.SLOT_KEY);
    }
}