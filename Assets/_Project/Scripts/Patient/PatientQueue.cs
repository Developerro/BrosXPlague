using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using Plague.Core;

namespace Plague.Patients
{
    public class PatientQueue : MonoBehaviour
    {
        public static PatientQueue Instance { get; private set; }

        [SerializeField] private Patient patientPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform[] slots;

        private readonly List<Patient> patients = new List<Patient>(); // ordem da fila, so no host
        private GameConfig config;
        private float spawnTimer;

        public int Capacity => Mathf.Min(config.queueMaxCapacity, slots.Length);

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
        }

        // So o host spawna
        private void Update()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            if (GameManager.Instance.State != GameState.Running) return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;
            spawnTimer = config.patientSpawnInterval;

            SpawnPatient();
        }

        private void SpawnPatient()
        {
            if (!HasRoom)
            {
                // Temporario: aqui entra a fuga depois
                Debug.Log("[PatientQueue] Fila cheia.");
                return;
            }

            int archetype = Random.Range(0, patientPrefab.ArchetypeCount);
            bool infected = Random.value < config.infectionChance;

            GameObject instance = PhotonNetwork.InstantiateRoomObject(
                patientPrefab.name,
                spawnPoint.position,
                Quaternion.identity,
                0,
                new object[] { archetype, infected }
            );

            AddToEnd(instance.GetComponent<Patient>());
        }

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