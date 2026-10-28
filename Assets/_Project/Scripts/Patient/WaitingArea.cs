using UnityEngine;
using Plague.Core;
using Plague.Gameplay;

namespace Plague.Patients
{
    // Lugares ao lado da fila onde o examinado espera a carroca
    public class WaitingArea : MonoBehaviour
    {
        public static WaitingArea Instance { get; private set; }

        [SerializeField] private Transform[] spots;

        private Patient[] occupants; // so o host usa
        private GameConfig config;

        // O buff Espera maior libera os lugares extras
        public int Capacity
        {
            get
            {
                if (config == null) return spots.Length;

                int capacity = config.waitingAreaCapacity + config.bonusWaitingSpots * ShopManager.Stacks(BuffType.BiggerWaiting);
                return Mathf.Min(capacity, spots.Length);
            }
        }

        // Lugares que existem na cena (o buff nao passa disso)
        public int SlotCount => spots.Length;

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

        private void Start()
        {
            config = GameManager.Instance.Config;
        }

        // So o host chama: coloca no primeiro lugar livre que esteja liberado
        public void Add(Patient patient)
        {
            for (int i = 0; i < Capacity; i++)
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