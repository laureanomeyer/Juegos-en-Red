using Photon.Pun;
using UnityEngine;

public class PlayerAnimationController : MonoBehaviourPun
{
    [SerializeField] Animator animator;
    [SerializeField] NewPlayerMovement movement;
    [SerializeField] float speedDamp = 0.1f;
    [Tooltip("Tiempo en el aire antes de pasar a la animación de salto (evita parpadeos en rampas)")]
    [SerializeField] float airTimeToFall = 0.1f;

    static readonly int SpeedHash = Animator.StringToHash("speed");
    static readonly int GroundedHash = Animator.StringToHash("isJumping");

    float _airTime;

    void Update()
    {
        if (!photonView.IsMine) return;

        _airTime = movement.IsGrounded ? 0f : _airTime + Time.deltaTime;
        bool grounded = _airTime < airTimeToFall;

        animator.SetFloat(SpeedHash, movement.HorizontalSpeed, speedDamp, Time.deltaTime);
        animator.SetBool(GroundedHash, grounded);
    }
}