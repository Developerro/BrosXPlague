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

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            detector = GetComponent<InteractionDetector>();
        }

        private void Update()
        {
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