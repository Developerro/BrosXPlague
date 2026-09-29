using ExitGames.Client.Photon;
using Photon.Pun;
using UnityEngine;
using Plague.Core;

namespace Plague.Networking
{
    // Le e grava o papel do jogador nas propriedades do Photon
    public static class PlayerRoleProperty
    {
        private const string Key = "role";

        public static void SetLocal(PlayerRole role)
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { Key, (int)role } });
        }

        // null apaga a propriedade
        public static void ClearLocal()
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { Key, null } });
        }

        public static bool TryGet(Photon.Realtime.Player player, out PlayerRole role)
        {
            role = default;

            if (player == null) return false;
            if (!player.CustomProperties.TryGetValue(Key, out object value) || value == null) return false;

            role = (PlayerRole)(int)value;
            return true;
        }

        // Sem papel escolhido, cai na regra antiga (host = Examinador)
        public static PlayerRole GetOrFallback(Photon.Realtime.Player player)
        {
            if (TryGet(player, out PlayerRole role)) return role;

            Debug.LogWarning("[PlayerRoleProperty] Jogador sem papel escolhido. Usando host = Examinador.");
            return player != null && player.IsMasterClient ? PlayerRole.Examiner : PlayerRole.Carrier;
        }
    }
}