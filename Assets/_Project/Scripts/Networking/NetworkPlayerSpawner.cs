using Photon.Pun;
using UnityEngine;

namespace Plague.Networking
{
    public class NetworkPlayerSpawner : MonoBehaviour
    {
        [SerializeField] private string playerPrefabName = "Player";
        [SerializeField] private Transform examinerSpawnPoint;
        [SerializeField] private Transform carrierSpawnPoint;

        private void Start()
        {
            if (!PhotonNetwork.InRoom)
            {
                Debug.LogWarning("[Spawner] Cena aberta fora de uma sala. Nada sera spawnado.");
                return;
            }

            // Host = Examiner, cliente = Carrier.
            bool isExaminer = PhotonNetwork.IsMasterClient;
            Transform spawnPoint = isExaminer ? examinerSpawnPoint : carrierSpawnPoint;

            PhotonNetwork.Instantiate(
                playerPrefabName,
                spawnPoint.position,
                Quaternion.identity
            );
        }
    }
}