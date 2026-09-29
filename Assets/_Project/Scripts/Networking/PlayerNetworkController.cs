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
        [SerializeField] private GameObject cart;

        public PlayerRole Role { get; private set; }

        private void Start()
        {
            // Papel que o dono deste boneco escolheu no lobby
            Role = PlayerRoleProperty.GetOrFallback(photonView.Owner);

            ApplyRoleVisual();

            if (photonView.IsMine)
                SetupLocalPlayer();
            else
                SetupRemotePlayer();
        }

        private void ApplyRoleVisual()
        {
            if (animator != null)
            {
                animator.runtimeAnimatorController = Role == PlayerRole.Examiner
                    ? examinerController
                    : carrierController;
            }

            // Carroca so aparece no Carregador
            if (cart != null)
                cart.SetActive(Role == PlayerRole.Carrier);
        }

        private void SetupLocalPlayer()
        {
            gameObject.name = $"Player_{Role}_LOCAL";

            bool isCarrier = Role == PlayerRole.Carrier;

            if (TryGetComponent(out InteractionDetector detector))
            {
                detector.SetRole(Role);

                // Carregador: alcance do E medido pela carroca
                if (isCarrier && cart != null)
                    detector.SetOrigin(cart.transform);
            }

            if (isCarrier && TryGetComponent(out PlayerMotor motor))
                motor.UsesCart = true;

            // Carroca desta maquina, pra checar se esta vazia
            CartCargo.Local = isCarrier && cart != null ? cart.GetComponent<CartCargo>() : null;
        }

        // O corpo remoto e movido pela rede, nao por input nem por fisica local
        private void SetupRemotePlayer()
        {
            gameObject.name = $"Player_{Role}_REMOTE";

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