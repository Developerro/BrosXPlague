using UnityEngine;
using Plague.Core;
using Plague.Gameplay;

namespace Plague.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMotor : MonoBehaviour
    {
        private Rigidbody2D body;
        private Vector2 moveInput;
        private GameConfig config;

        public Vector2 LastFacingDirection { get; private set; } = Vector2.down;
        public bool UsesCart { get; set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
        }

        // Chamado de fora (input local ou rede). Espera vetor normalizado
        public void SetMoveInput(Vector2 direction)
        {
            moveInput = direction;
            if (direction.sqrMagnitude > 0.01f)
                LastFacingDirection = direction;
        }

        private void FixedUpdate()
        {
            if (config == null) return;

            Vector2 targetVelocity = moveInput * GetSpeed();

            body.linearVelocity = Vector2.MoveTowards(
                body.linearVelocity,
                targetVelocity,
                GetAcceleration() * Time.fixedDeltaTime
            );
        }

        // Carroca tem velocidade propria; quem anda a pe pode ter o buff de velocidade
        private float GetSpeed()
        {
            if (UsesCart) return config.cartSpeed;

            bool isFast = ShopManager.IsActive(BuffType.ExaminerSpeed);
            return isFast ? config.playerSpeed * config.examinerSpeedMultiplier : config.playerSpeed;
        }

        // Carroca: acelera devagar e freia mais devagar ainda; o buff melhora os dois
        private float GetAcceleration()
        {
            if (!UsesCart) return config.playerAcceleration;

            bool hasInput = moveInput.sqrMagnitude > 0.01f;
            float value = hasInput ? config.cartAcceleration : config.cartDeceleration;

            return ShopManager.IsActive(BuffType.StableCart) ? value * config.stableCartMultiplier : value;
        }
    }
}