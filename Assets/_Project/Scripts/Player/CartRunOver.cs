using UnityEngine;
using Plague.Core;
using Plague.Gameplay;
using Plague.Patients;

namespace Plague.Player
{
    // Buff Carroca atropela: a carroca em velocidade deixa o fugitivo tonto, igual ao tapa
    [RequireComponent(typeof(Rigidbody2D))]
    public class CartRunOver : MonoBehaviour
    {
        [SerializeField] private Transform cart;

        private Rigidbody2D body;
        private GameConfig config;
        private float cooldownTimer;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
        }

        // So fica ligado no Carregador local (o PlayerNetworkController decide)
        private void Update()
        {
            if (config == null || cart == null) return;
            if (!ShopManager.IsActive(BuffType.CartRunOver)) return;

            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.deltaTime;
                return;
            }

            if (body.linearVelocity.magnitude < config.runOverMinSpeed) return;

            Patient target = FindTarget();
            if (target == null) return;

            // O host valida e atordoa, pelo mesmo caminho do tapa
            target.RequestStun();
            cooldownTimer = config.runOverCooldown;
        }

        // Fugitivo correndo mais perto da carroca, dentro do alcance
        private Patient FindTarget()
        {
            Patient best = null;
            float bestDistance = config.runOverRadius * config.runOverRadius;

            for (int i = 0; i < Patient.All.Count; i++)
            {
                Patient patient = Patient.All[i];
                if (patient.State != PatientState.Fleeing || patient.IsStunned) continue;

                float distance = (patient.transform.position - cart.position).sqrMagnitude;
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
            if (cart == null) return;

            Gizmos.color = Color.magenta;
            float radius = config != null ? config.runOverRadius : 0.6f;
            Gizmos.DrawWireSphere(cart.position, radius);
        }
    }
}
