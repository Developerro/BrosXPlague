using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Networking;
using Plague.Patients;

namespace Plague.Player
{
    // Tapa do Examinador: atordoa o fugitivo mais perto
    [RequireComponent(typeof(PhotonView))]
    public class ExaminerAttack : MonoBehaviourPun
    {
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        [SerializeField] private Animator animator;

        private PlayerNetworkController networkController;
        private GameConfig config;
        private float cooldownTimer;

        private void Awake()
        {
            networkController = GetComponent<PlayerNetworkController>();
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
        }

        private void Update()
        {
            if (cooldownTimer > 0f)
                cooldownTimer -= Time.deltaTime;
        }

        // Chamado pelo PlayerInputReader quando aperta Espaco
        public void TryAttack()
        {
            if (!photonView.IsMine || config == null) return;
            if (networkController == null || networkController.Role != PlayerRole.Examiner) return;
            if (cooldownTimer > 0f) return;

            cooldownTimer = config.attackCooldown;

            // Os dois veem o golpe, acertando ou nao
            photonView.RPC(nameof(RpcPlayAttack), RpcTarget.All);

            Patient target = FindTarget();
            if (target != null)
                target.RequestStun();
        }

        [PunRPC]
        private void RpcPlayAttack()
        {
            if (animator != null)
                animator.SetTrigger(AttackHash);
        }

        // Fugitivo mais perto, dentro do alcance, que ainda nao esta tonto
        private Patient FindTarget()
        {
            Patient best = null;
            float bestDistance = config.attackRadius * config.attackRadius;

            for (int i = 0; i < Patient.All.Count; i++)
            {
                Patient patient = Patient.All[i];
                if (patient.State != PatientState.Fleeing || patient.IsStunned) continue;

                float distance = (patient.transform.position - transform.position).sqrMagnitude;
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = patient;
                }
            }
            return best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            float radius = config != null ? config.attackRadius : 1.2f;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}