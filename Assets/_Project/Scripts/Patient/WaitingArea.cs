using UnityEngine;
using Plague.Core;

namespace Plague.Patients
{
    // Lugares ao lado da fila onde o examinado espera a carroca
    public class WaitingArea : MonoBehaviour
    {
        public static WaitingArea Instance { get; private set; }

        [SerializeField] private Transform[] spots;

        private Patient[] occupants; // so o host usa

        public int Capacity => spots.Length;

        // Vale nas duas maquinas: conta pelo estado sincronizado dos pacientes
        public bool HasRoom => Patient.CountInState(PatientState.Waiting) < Capacity;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            occupants = new Patient[spots.Length];
        }

        // So o host chama: coloca no primeiro lugar livre
        public void Add(Patient patient)
        {
            for (int i = 0; i < occupants.Length; i++)
            {
                if (occupants[i] != null) continue;

                occupants[i] = patient;
                patient.SetSlot(PatientState.Waiting, i, spots[i].position);
                return;
            }
        }

        // So o host chama: libera o lugar
        public void Remove(Patient patient)
        {
            for (int i = 0; i < occupants.Length; i++)
            {
                if (occupants[i] == patient)
                    occupants[i] = null;
            }
        }
    }
}