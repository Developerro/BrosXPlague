using System.Collections.Generic;
using UnityEngine;
using Plague.Core;
using Plague.Gameplay;
using Plague.Patients;

namespace Plague.Player
{
    // Pacientes na carroca: guarda quem esta sentado e mantem cada um no seu lugar
    [DefaultExecutionOrder(100)]
    public class CartCargo : MonoBehaviour
    {
        // Carroca do Carregador desta maquina (null se aqui for o Examinador)
        public static CartCargo Local { get; set; }

        [SerializeField] private SpriteRenderer carrierRenderer;
        [SerializeField] private Vector2 seatOffset = new Vector2(0.35f, 0.45f); // com o Carregador olhando pra direita
        [SerializeField] private Vector2 seatSpacing = new Vector2(-0.3f, 0f); // distancia de um lugar pro proximo

        private readonly List<Patient> patients = new List<Patient>(); // ordem em que subiram

        public IReadOnlyList<Patient> Patients => patients;
        public int Count => patients.Count;
        public bool HasPatient => patients.Count > 0;
        public bool IsFull => patients.Count >= Capacity;
        public Patient Last => patients.Count > 0 ? patients[patients.Count - 1] : null;

        // O buff Duas pessoas na carroca libera lugares extras
        public int Capacity
        {
            get
            {
                GameConfig config = GameManager.Instance != null ? GameManager.Instance.Config : null;
                if (config == null) return 1;

                return 1 + config.extraCartSeats * ShopManager.Stacks(BuffType.DoubleCart);
            }
        }

        public bool Contains(Patient patient) => patients.Contains(patient);

        public void Add(Patient patient)
        {
            if (!patients.Contains(patient))
                patients.Add(patient);
        }

        public void Remove(Patient patient)
        {
            patients.Remove(patient);
        }

        // Primeiro que ainda nao foi examinado (pra devolver na fila)
        public Patient FirstUnassessed()
        {
            for (int i = 0; i < patients.Count; i++)
            {
                if (patients[i].Diagnosis == TagState.Unassessed)
                    return patients[i];
            }
            return null;
        }

        // Roda depois da CartVisual, com a carroca ja no lugar
        private void LateUpdate()
        {
            if (patients.Count == 0) return;

            bool facingLeft = carrierRenderer.flipX;
            float side = facingLeft ? -1f : 1f;

            for (int i = 0; i < patients.Count; i++)
            {
                Vector2 seat = seatOffset + seatSpacing * i;
                patients[i].transform.position = transform.position + new Vector3(seat.x * side, seat.y, 0f);
                patients[i].SetCarriedFacing(facingLeft);
            }
        }
    }
}
