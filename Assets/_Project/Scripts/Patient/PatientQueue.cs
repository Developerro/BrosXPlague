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

        private readonly List<Patient> patients = new List<Patient>();
        private GameConfig config;
        private float spawnTimer;

        private int Capacity => Mathf.Min(config.queueMaxCapacity, slots.Length);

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
            if (patients.Count >= Capacity)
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

            // Entra no fim da fila
            Patient patient = instance.GetComponent<Patient>();
            patients.Add(patient);

            int index = patients.Count - 1;
            patient.SetQueueSlot(index, slots[index].position);
        }

        // So o host chama: tira da fila e todo mundo atras avanca
        public void RemovePatient(Patient patient)
        {
            if (!patients.Remove(patient)) return;

            for (int i = 0; i < patients.Count; i++)
                patients[i].SetQueueSlot(i, slots[i].position);
        }
    }
}