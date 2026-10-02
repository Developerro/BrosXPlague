using UnityEngine;
using Plague.Core;
using Plague.Interaction;
using Plague.UI;

namespace Plague.Player
{
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private KeyCode attackKey = KeyCode.Space;

        private PlayerMotor motor;
        private InteractionDetector detector;
        private ExaminerAttack attack;
        private bool isLocked;

        // Travado, partida acabou, ou QTE aberto: nao anda nem interage
        private bool CanPlay => !isLocked
            && GameManager.Instance != null
            && GameManager.Instance.State == GameState.Running
            && (ExamQTE.Instance == null || !ExamQTE.Instance.BlocksInput);

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            detector = GetComponent<InteractionDetector>();
            attack = GetComponent<ExaminerAttack>();
        }

        // Trava movimento e interacao (ex: durante o QTE)
        public void SetLocked(bool locked)
        {
            isLocked = locked;
            if (locked)
                motor.SetMoveInput(Vector2.zero);
        }

        private void Update()
        {
            if (!CanPlay)
            {
                motor.SetMoveInput(Vector2.zero);
                return;
            }

            Vector2 direction = Vector2.zero;

            if (Input.GetKey(KeyCode.W)) direction.y += 1f;
            if (Input.GetKey(KeyCode.S)) direction.y -= 1f;
            if (Input.GetKey(KeyCode.A)) direction.x -= 1f;
            if (Input.GetKey(KeyCode.D)) direction.x += 1f;

            motor.SetMoveInput(direction.normalized);

            if (Input.GetKeyDown(interactKey) && detector != null)
                detector.TryInteract();

            // So faz efeito no Examinador
            if (Input.GetKeyDown(attackKey) && attack != null)
                attack.TryAttack();
        }
    }
}