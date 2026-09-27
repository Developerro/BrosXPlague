using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace Plague.Networking
{
    public class ConnectionManager : MonoBehaviourPunCallbacks
    {
        public static ConnectionManager Instance { get; private set; }

        [SerializeField] private string gameSceneName = "02_Game";
        [SerializeField] private byte maxPlayersPerRoom = 2;

        private string pendingRoomCode;
        private bool isCreatingRoom;

        /// Eventos que a UI escuta para atualizar textos e botoes
        public event Action<string> OnStatusChanged;
        public event Action<string> OnConnectionFailed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // O host manda todos os clientes carregarem a mesma cena.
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
                    IsVisible = false,   // sala privada, so entra quem sabe o codigo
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
            int playerCount = PhotonNetwork.CurrentRoom.PlayerCount;
            SetStatus($"Na sala ({playerCount}/{maxPlayersPerRoom}).");

            TryStartGame();
        }

        public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
        {
            SetStatus($"Jogador entrou ({PhotonNetwork.CurrentRoom.PlayerCount}/{maxPlayersPerRoom}).");
            TryStartGame();
        }

        private void TryStartGame()
        {
            // So o host carrega a cena. Com AutomaticallySyncScene = true,
            // o outro cliente e arrastado junto automaticamente.
            if (!PhotonNetwork.IsMasterClient) return;
            if (PhotonNetwork.CurrentRoom.PlayerCount < maxPlayersPerRoom) return;

            SetStatus("Iniciando partida...");
            PhotonNetwork.CurrentRoom.IsOpen = false;
            PhotonNetwork.LoadLevel(gameSceneName);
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