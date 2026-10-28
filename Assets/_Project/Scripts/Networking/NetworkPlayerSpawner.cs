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

            // Teste offline: nascem os dois papeis
            if (PhotonNetwork.OfflineMode)
            {
                Spawn(PlayerRole.Examiner);
                Spawn(PlayerRole.Carrier);
                return;
            }

            // Nasce no ponto do papel escolhido no lobby
            Spawn(PlayerRoleProperty.GetOrFallback(PhotonNetwork.LocalPlayer));
        }

        // O papel vai junto no spawn, o PlayerNetworkController le de la
        private void Spawn(PlayerRole role)
        {
            Transform spawnPoint = role == PlayerRole.Examiner ? examinerSpawnPoint : carrierSpawnPoint;

            PhotonNetwork.Instantiate(
                playerPrefabName,
                spawnPoint.position,
                Quaternion.identity,
                0,
                new object[] { (int)role }
            );
        }
    }
}