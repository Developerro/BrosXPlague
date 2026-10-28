using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Gameplay;

namespace Plague.Patients
{
    public class PatientQueue : MonoBehaviour
    {
        public static PatientQueue Instance { get; private set; }

        [SerializeField] private Patient patientPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform[] slots;

        private readonly List<Patient> patients = new List<Patient>(); // ordem da fila, so no host
        private readonly List<Patient> panicCandidates = new List<Patient>();
        private GameConfig config;
        private float spawnTimer;
        private float panicTimer;

        // O buff Fila maior libera os slots extras
        public int Capacity
        {
            get
            {
                int capacity = config.queueMaxCapacity + config.bonusQueueSlots * ShopManager.Stacks(BuffType.BiggerQueue);
                return Mathf.Min(capacity, slots.Length);
            }
        }

        // Lugares que existem na cena (o buff nao passa disso)
        public int SlotCount => slots.Length;

        // So vale no host, que e quem controla a ordem
        public bool HasRoom => patients.Count < Capacity;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
            spawnTimer = config.firstSpawnDelay;
            panicTimer = config.panicCheckInterval;
        }

        // So o host controla a fila
        private void Update()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            if (GameManager.Instance.State != GameState.Running) return;

            UpdateSpawn();
            UpdatePanic();
        }

        // ---------- Spawn ----------

        // O intervalo diminui conforme a dificuldade sobe
        private void UpdateSpawn()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;
            spawnTimer = Difficulty.SpawnInterval;

            SpawnPatient();
        }

        private void SpawnPatient()
        {
            int archetype = Random.Range(0, patientPrefab.ArchetypeCount);
            bool infected = Random.value < config.infectionChance;

            GameObject instance = PhotonNetwork.InstantiateRoomObject(
                patientPrefab.name,
                spawnPoint.position,
                Quaternion.identity,
                0,
                new object[] { archetype, infected }
            );

            Patient patient = instance.GetComponent<Patient>();

            // Fila cheia: ja desce do barco correndo
            if (HasRoom)
                AddToEnd(patient);
            else
                patient.StartFlee();
        }

        // ---------- Surto ----------

        // A cada X segundos, chance de um paciente da fila surtar
        private void UpdatePanic()
        {
            panicTimer -= Time.deltaTime;
            if (panicTimer > 0f) return;
            panicTimer = config.panicCheckInterval;

            if (Random.value >= Difficulty.PanicChance) return;

            Patient patient = PickPanicCandidate();
            if (patient != null)
                patient.StartFlee();
        }

        // ---------- Debug (so o host) ----------

        public void ForceSpawn()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            SpawnPatient();
        }

        public void ForcePanic()
        {
            if (!PhotonNetwork.IsMasterClient) return;

            Patient patient = PickPanicCandidate();
            if (patient != null)
                patient.StartFlee();
        }

        // Qualquer um da fila, menos quem esta no meio do QTE
        private Patient PickPanicCandidate()
        {
            panicCandidates.Clear();

            for (int i = 0; i < patients.Count; i++)
            {
                if (!patients[i].IsBeingExamined)
                    panicCandidates.Add(patients[i]);
            }

            if (panicCandidates.Count == 0) return null;
            return panicCandidates[Random.Range(0, panicCandidates.Count)];
        }

        // ---------- Fila ----------

        // So o host chama: coloca no fim da fila
        public void AddToEnd(Patient patient)
        {
            if (!HasRoom || patients.Contains(patient)) return;

            patients.Add(patient);

            int index = patients.Count - 1;
            patient.SetSlot(PatientState.Queued, index, slots[index].position);
        }

        // So o host chama: tira da fila e todo mundo atras avanca
        public void RemovePatient(Patient patient)
        {
            if (!patients.Remove(patient)) return;

            for (int i = 0; i < patients.Count; i++)
                patients[i].SetSlot(PatientState.Queued, i, slots[i].position);
        }
    }
}