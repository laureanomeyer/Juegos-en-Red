using Photon.Pun;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerOnlineBootstraper : MonoBehaviour
{
    [SerializeField] private HandsHolder hands;
    [SerializeField] private ThrowController throwController;
    [SerializeField] private Interactor interactor;
    [SerializeField] private PlayerLook playerLook;
    [SerializeField] private NewPlayerMovement movement;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Camera cam;
    [SerializeField] private PlayerInput input;
    [SerializeField] private Recorder recorder;
    [SerializeField] private GameObject[] bodyParts;

    private PhotonView view;

    void Awake()
    {
        view = GetComponent<PhotonView>();

        if (view == null) return;

        if (!view.IsMine)
        {
            hands.enabled = false;
            throwController.enabled = false;
            interactor.enabled = false;
            playerLook.enabled = false;
            movement.enabled = false;
            characterController.enabled = false;
            cam.enabled = false;
            input.enabled = false;
            recorder.enabled = false;
            if (cam.TryGetComponent(out AudioListener listener)) listener.enabled = false;
        }
        else
        {
            foreach (var bodyPart in bodyParts)
            {
                bodyPart.SetActive(false);
            }
        }
    }
}
