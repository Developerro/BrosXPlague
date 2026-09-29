using UnityEngine;
using Plague.Patients;

namespace Plague.Player
{
    // Paciente na carroca: guarda quem e e mantem ele sentado no lugar
    [DefaultExecutionOrder(100)]
    public class CartCargo : MonoBehaviour
    {
        // Carroca do Carregador desta maquina (null se aqui for o Examinador)
        public static CartCargo Local { get; set; }

        [SerializeField] private SpriteRenderer carrierRenderer;
        [SerializeField] private Vector2 seatOffset = new Vector2(0.35f, 0.45f); // com o Carregador olhando pra direita

        public Patient CurrentPatient { get; private set; }
        public bool HasPatient => CurrentPatient != null;

        public void SetPatient(Patient patient)
        {
            CurrentPatient = patient;
        }

        public void ClearPatient()
        {
            CurrentPatient = null;
        }

        // Roda depois da CartVisual, com a carroca ja no lugar
        private void LateUpdate()
        {
            if (CurrentPatient == null) return;

            bool facingLeft = carrierRenderer.flipX;
            float x = facingLeft ? -seatOffset.x : seatOffset.x;

            CurrentPatient.transform.position = transform.position + new Vector3(x, seatOffset.y, 0f);
            CurrentPatient.SetCarriedFacing(facingLeft);
        }
    }
}