using UnityEngine;

namespace Plague.Player
{
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private Rigidbody2D body;
        private Vector2 lastPosition;
        private float logTimer;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            if (animator == null)
                animator = GetComponent<Animator>();

            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            lastPosition = transform.position;
        }

        private void Update()
        {
            // Fonte A: variacao de posicao (funciona no remoto, movido pela rede)
            Vector2 currentPosition = transform.position;
            Vector2 positionVelocity = (currentPosition - lastPosition) / Mathf.Max(Time.deltaTime, 0.0001f);
            lastPosition = currentPosition;

            // Fonte B: velocidade do corpo (funciona no local, movido por fisica)
            Vector2 bodyVelocity = body != null ? body.linearVelocity : Vector2.zero;

            // Usa a maior das duas: cobre os dois casos sem precisar saber qual e qual
            Vector2 velocity = positionVelocity.magnitude >= bodyVelocity.magnitude
                ? positionVelocity
                : bodyVelocity;

            animator.SetFloat(SpeedHash, velocity.magnitude);

            if (Mathf.Abs(velocity.x) > 0.05f)
                spriteRenderer.flipX = velocity.x < 0f;

            // DIAGNOSTICO TEMPORARIO - remover depois
            logTimer += Time.deltaTime;
            if (logTimer >= 0.5f)
            {
                logTimer = 0f;
                Debug.Log($"[Anim] {gameObject.name} | pos={positionVelocity.magnitude:F2} | body={bodyVelocity.magnitude:F2} | estado={animator.GetCurrentAnimatorClipInfo(0)[0].clip.name}");
            }
        }
    }
}