using Photon.Pun;
using UnityEngine;

public class PlayerOnlineBootstraper : MonoBehaviour
{
    [SerializeField] private HandsHolder hands;
    [SerializeField] private ThrowController throwController;
    [SerializeField] private Interactor interactor;
    [SerializeField] private PlayerLook playerLook;
    [SerializeField] private NewPlayerMovement movement;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Camera cam;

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
            if (cam.TryGetComponent(out AudioListener listener)) listener.enabled = false;
        }
    }
}
