using System;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Plague.Core;

namespace Plague.Networking
{
    public class ConnectionManager : MonoBehaviourPunCallbacks
    {
        public static ConnectionManager Instance { get; private set; }

        [SerializeField] private string gameSceneName = "02_Game";
        [SerializeField] private byte maxPlayersPerRoom = 2;

        private string pendingRoomCode;
        private bool isCreatingRoom;

        public event Action<string> OnStatusChanged;
        public event Action<string> OnConnectionFailed;
        public event Action OnRoomUpdated; // entrou, saiu ou trocou de papel

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // O host manda todos os clientes carregarem a mesma cena
            PhotonNetwork.AutomaticallySyncScene = true;
        }

        // ---------- Chamadas publicas (a UI usa) ----------

        public void HostRoom(string roomCode)
        {
            pendingRoomCode = roomCode.ToUpperInvariant().Trim();
            isCreatingRoom = true;
            Connect();
        }

        public void JoinRoom(string roomCode)
        {
            pendingRoomCode = roomCode.ToUpperInvariant().Trim();
            isCreatingRoom = false;
            Connect();
        }

        // Host so inicia com a sala cheia e um jogador em cada papel
        public bool CanStartGame()
        {
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return false;
            if (PhotonNetwork.CurrentRoom.PlayerCount < maxPlayersPerRoom) return false;

            bool hasExaminer = false;
            bool hasCarrier = false;

            foreach (Photon.Realtime.Player player in PhotonNetwork.PlayerList)
            {
                if (!PlayerRoleProperty.TryGet(player, out PlayerRole role)) return false;
                if (role == PlayerRole.Examiner) hasExaminer = true;
                if (role == PlayerRole.Carrier) hasCarrier = true;
            }

            return hasExaminer && hasCarrier;
        }

        public void StartGame()
        {
            if (!CanStartGame()) return;

            SetStatus("Iniciando partida...");
            PhotonNetwork.CurrentRoom.IsOpen = false;
            PhotonNetwork.LoadLevel(gameSceneName);
        }

        private void Connect()
        {
            if (string.IsNullOrEmpty(pendingRoomCode))
            {
                OnConnectionFailed?.Invoke("Digite um codigo de sala.");
                return;
            }

            SetStatus("Conectando ao servidor...");

            if (PhotonNetwork.IsConnectedAndReady)
            {
                ExecuteRoomAction();
                return;
            }

            PhotonNetwork.ConnectUsingSettings();
        }

        private void ExecuteRoomAction()
        {
            if (isCreatingRoom)
            {
                SetStatus($"Criando sala {pendingRoomCode}...");

                RoomOptions options = new RoomOptions
                {
                    MaxPlayers = maxPlayersPerRoom,
                    IsVisible = false,
                    IsOpen = true
                };

                PhotonNetwork.CreateRoom(pendingRoomCode, options);
            }
            else
            {
                SetStatus($"Entrando na sala {pendingRoomCode}...");
                PhotonNetwork.JoinRoom(pendingRoomCode);
            }
        }

        private void SetStatus(string message)
        {
            Debug.Log($"[Connection] {message}");
            OnStatusChanged?.Invoke(message);
        }

        // ---------- Callbacks do PUN ----------

        public override void OnConnectedToMaster()
        {
            SetStatus("Conectado. Preparando sala...");
            ExecuteRoomAction();
        }

        public override void OnCreatedRoom()
        {
            SetStatus($"Sala {PhotonNetwork.CurrentRoom.Name} criada. Aguardando o outro jogador...");
        }

        public override void OnJoinedRoom()
        {
            // Nao carrega papel de uma partida anterior
            PlayerRoleProperty.ClearLocal();

            SetStatus($"Na sala {PhotonNetwork.CurrentRoom.Name} ({PhotonNetwork.CurrentRoom.PlayerCount}/{maxPlayersPerRoom}). Escolham os papeis.");
            OnRoomUpdated?.Invoke();
        }

        public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
        {
            SetStatus($"Jogador entrou ({PhotonNetwork.CurrentRoom.PlayerCount}/{maxPlayersPerRoom}). Escolham os papeis.");
            OnRoomUpdated?.Invoke();
        }

        public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
        {
            SetStatus("O outro jogador saiu.");
            OnRoomUpdated?.Invoke();
        }

        public override void OnPlayerPropertiesUpdate(Photon.Realtime.Player targetPlayer, Hashtable changedProps)
        {
            OnRoomUpdated?.Invoke();
        }

        public override void OnCreateRoomFailed(short returnCode, string message)
        {
            OnConnectionFailed?.Invoke($"Nao foi possivel criar a sala: {message}");
        }

        public override void OnJoinRoomFailed(short returnCode, string message)
        {
            OnConnectionFailed?.Invoke("Sala nao encontrada. Confira o codigo.");
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            OnConnectionFailed?.Invoke($"Desconectado: {cause}");
        }
    }
}