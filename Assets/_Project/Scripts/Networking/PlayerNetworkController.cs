using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Interaction;
using Plague.Player;

namespace Plague.Networking
{
    [RequireComponent(typeof(PhotonView))]
    public class PlayerNetworkController : MonoBehaviourPun
    {
        [Header("Visual")]
        [SerializeField] private Animator animator;
        [SerializeField] private RuntimeAnimatorController examinerController;
        [SerializeField] private RuntimeAnimatorController carrierController;

        public PlayerRole Role { get; private set; }

        private void Start()
        {
            // O dono do PhotonView e o host? Entao ele e o Examiner.
            Role = photonView.Owner.IsMasterClient ? PlayerRole.Examiner : PlayerRole.Carrier;

            ApplyRoleVisual();

            if (photonView.IsMine)
                SetupLocalPlayer();
            else
                SetupRemotePlayer();
        }

        private void ApplyRoleVisual()
        {
            if (animator == null) return;

            animator.runtimeAnimatorController = Role == PlayerRole.Examiner
                ? examinerController
                : carrierController;
        }

        private void SetupLocalPlayer()
        {
            gameObject.name = $"Player_{Role}_LOCAL";

            if (TryGetComponent(out InteractionDetector detector))
                detector.SetRole(Role);
        }

        private void SetupRemotePlayer()
        {
            gameObject.name = $"Player_{Role}_REMOTE";

            // O corpo remoto e movido pela rede, nao por input nem por fisica local.
            if (TryGetComponent(out PlayerInputReader input))
                input.enabled = false;

            if (TryGetComponent(out PlayerMotor motor))
                motor.enabled = false;

            if (TryGetComponent(out InteractionDetector detector))
                detector.enabled = false;

            if (TryGetComponent(out Rigidbody2D body))
                body.bodyType = RigidbodyType2D.Kinematic;
        }
    }
}