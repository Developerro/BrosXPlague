using Photon.Pun;
using UnityEngine;
using Plague.Core;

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

            // Nasce no ponto do papel escolhido no lobby
            PlayerRole role = PlayerRoleProperty.GetOrFallback(PhotonNetwork.LocalPlayer);
            Transform spawnPoint = role == PlayerRole.Examiner ? examinerSpawnPoint : carrierSpawnPoint;

            PhotonNetwork.Instantiate(
                playerPrefabName,
                spawnPoint.position,
                Quaternion.identity
            );
        }
    }
}