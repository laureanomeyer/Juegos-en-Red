using Photon.Pun;
using Photon.Realtime;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.InputSystem;

public class RadioPushToTalk : MonoBehaviourPunCallbacks
{
    [SerializeField] private Recorder recorder;
    [Tooltip("AudioSource del Speaker de este mismo prefab")]
    [SerializeField] private AudioSource speakerSource;
    [SerializeField] private Key talkKey = Key.Q;

    public bool IsPressing { get; private set; }
    public bool InCentralRoom { get; private set; } = true;

    public bool IsUsingRadio => IsPressing && !InCentralRoom;

    private int centralZoneCount;

    void Awake()
    {
        if (photonView.IsMine) recorder.TransmitEnabled = false;
        ApplySpeaker();
    }

    void Update()
    {
        if (!photonView.IsMine) return;

        Keyboard kb = Keyboard.current;
        bool pressing = kb != null && kb[talkKey].isPressed;
        bool inCentral = centralZoneCount > 0;

        if (pressing == IsPressing && inCentral == InCentralRoom) return;

        IsPressing = pressing;
        InCentralRoom = inCentral;
        recorder.TransmitEnabled = pressing;

        photonView.RPC(nameof(RPC_VoiceState), RpcTarget.Others, IsPressing, InCentralRoom);
    }

    [PunRPC]
    private void RPC_VoiceState(bool pressing, bool inCentral)
    {
        IsPressing = pressing;
        InCentralRoom = inCentral;
        ApplySpeaker();
    }

    // Sala central = sonido 3D (cercanía). Fuera = 2D (radio, sin distancia).
    private void ApplySpeaker()
    {
        if (speakerSource != null) speakerSource.spatialBlend = InCentralRoom ? 1f : 0f;
    }

    // Si alguien entra (o se reconecta) le mando mi estado actual.
    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (photonView.IsMine)
            photonView.RPC(nameof(RPC_VoiceState), newPlayer, IsPressing, InCentralRoom);
    }

    // Los llama CentralRoomVoiceZone.
    public void EnterCentralRoom()
    {
        if (photonView.IsMine) centralZoneCount++;
    }

    public void ExitCentralRoom()
    {
        if (photonView.IsMine) centralZoneCount = Mathf.Max(0, centralZoneCount - 1);
    }

    public override void OnDisable()
    {
        base.OnDisable();
        if (photonView.IsMine && recorder != null) recorder.TransmitEnabled = false;
        IsPressing = false;
    }
}
