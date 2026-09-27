using UnityEngine;
using Plague.Core;

namespace Plague.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMotor : MonoBehaviour
    {
        private Rigidbody2D body;
        private Vector2 moveInput;
        private GameConfig config;

        public Vector2 LastFacingDirection { get; private set; } = Vector2.down;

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

        /// Chamado de fora (input local ou rede). Espera vetor normalizado.
        public void SetMoveInput(Vector2 direction)
        {
            moveInput = direction;
            if (direction.sqrMagnitude > 0.01f)
                LastFacingDirection = direction;
        }

        private void FixedUpdate()
        {
            if (config == null) return;

            Vector2 targetVelocity = moveInput * config.playerSpeed;
            body.linearVelocity = Vector2.MoveTowards(
                body.linearVelocity,
                targetVelocity,
                config.playerAcceleration * Time.fixedDeltaTime
            );
        }
    }
}