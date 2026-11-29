using Photon.Pun;
using UnityEngine;

public class PlayerAnimationController : MonoBehaviourPun
{
    [SerializeField] Animator animator;
    [SerializeField] NewPlayerMovement movement;

    static readonly int SpeedHash = Animator.StringToHash("speed");
    static readonly int GroundedHash = Animator.StringToHash("isJumping");

    float _airTime;

    void Update()
    {
        if (!photonView.IsMine) return;

        bool grounded = !movement.IsGrounded;

        animator.SetFloat(SpeedHash, movement.HorizontalSpeed);
        animator.SetBool(GroundedHash, grounded);
    }
}