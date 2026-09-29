using UnityEngine;
using Plague.Interaction;

namespace Plague.Player
{
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private KeyCode interactKey = KeyCode.E;

        private PlayerMotor motor;
        private InteractionDetector detector;
        private bool isLocked;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            detector = GetComponent<InteractionDetector>();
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
            if (isLocked) return;

            Vector2 direction = Vector2.zero;

            if (Input.GetKey(KeyCode.W)) direction.y += 1f;
            if (Input.GetKey(KeyCode.S)) direction.y -= 1f;
            if (Input.GetKey(KeyCode.A)) direction.x -= 1f;
            if (Input.GetKey(KeyCode.D)) direction.x += 1f;

            motor.SetMoveInput(direction.normalized);

            if (Input.GetKeyDown(interactKey) && detector != null)
                detector.TryInteract();
        }
    }
}