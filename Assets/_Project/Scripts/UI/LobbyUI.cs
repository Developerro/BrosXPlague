using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using Plague.Core;
using Plague.Networking;

namespace Plague.UI
{
    public class LobbyUI : MonoBehaviour
    {
        [Header("Title")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;

        [Header("Connect")]
        [SerializeField] private GameObject connectPanel;
        [SerializeField] private TMP_InputField roomCodeInput;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;

        [Header("Roles")]
        [SerializeField] private GameObject rolePanel;
        [SerializeField] private Button examinerButton;
        [SerializeField] private TMP_Text examinerLabel;
        [SerializeField] private Button carrierButton;
        [SerializeField] private TMP_Text carrierLabel;
        [SerializeField] private Button startButton;

        [Header("Status")]
        [SerializeField] private TMP_Text statusText;

        private bool showTitle = true;

        private void Start()
        {
            playButton.onClick.AddListener(OnPlayClicked);
            quitButton.onClick.AddListener(OnQuitClicked);
            // Na WebGL o Application.Quit nao faz nada
            quitButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);

            hostButton.onClick.AddListener(OnHostClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
            examinerButton.onClick.AddListener(() => ToggleRole(PlayerRole.Examiner));
            carrierButton.onClick.AddListener(() => ToggleRole(PlayerRole.Carrier));
            startButton.onClick.AddListener(OnStartClicked);

            ConnectionManager.Instance.OnStatusChanged += HandleStatus;
            ConnectionManager.Instance.OnConnectionFailed += HandleFailure;
            ConnectionManager.Instance.OnRoomUpdated += RefreshRoles;

            RefreshRoles();
        }

        private void OnDestroy()
        {
            if (ConnectionManager.Instance == null) return;
            ConnectionManager.Instance.OnStatusChanged -= HandleStatus;
            ConnectionManager.Instance.OnConnectionFailed -= HandleFailure;
            ConnectionManager.Instance.OnRoomUpdated -= RefreshRoles;
        }

        // ---------- Tela inicial ----------

        private void OnPlayClicked()
        {
            showTitle = false;
            RefreshRoles();
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Tela de codigo ----------

        private void OnHostClicked()
        {
            SetConnectButtonsEnabled(false);
            ConnectionManager.Instance.HostRoom(roomCodeInput.text);
        }

        private void OnJoinClicked()
        {
            SetConnectButtonsEnabled(false);
            ConnectionManager.Instance.JoinRoom(roomCodeInput.text);
        }

        private void SetConnectButtonsEnabled(bool value)
        {
            hostButton.interactable = value;
            joinButton.interactable = value;
        }

        // ---------- Tela de papeis ----------

        // Clicou no proprio papel: desmarca. Clicou num papel livre: pega
        private void ToggleRole(PlayerRole role)
        {
            bool alreadyMine = PlayerRoleProperty.TryGet(PhotonNetwork.LocalPlayer, out PlayerRole current)
                && current == role;

            if (alreadyMine)
                PlayerRoleProperty.ClearLocal();
            else
                PlayerRoleProperty.SetLocal(role);
        }

        private void OnStartClicked() => ConnectionManager.Instance.StartGame();

        // Redesenha tudo com o estado atual da sala
        private void RefreshRoles()
        {
            bool inRoom = PhotonNetwork.InRoom;
            // Voltando da partida ja dentro da sala: pula a tela inicial
            bool onTitle = showTitle && !inRoom;
            titlePanel.SetActive(onTitle);
            statusText.gameObject.SetActive(!onTitle);
            connectPanel.SetActive(!inRoom && !onTitle);
            rolePanel.SetActive(inRoom);
            if (!inRoom) return;

            UpdateRoleButton(examinerButton, examinerLabel, "Examinador", FindPlayerWithRole(PlayerRole.Examiner));
            UpdateRoleButton(carrierButton, carrierLabel, "Carregador", FindPlayerWithRole(PlayerRole.Carrier));

            startButton.gameObject.SetActive(PhotonNetwork.IsMasterClient);
            startButton.interactable = ConnectionManager.Instance.CanStartGame();
        }

        // Livre ou seu: clicavel. Do parceiro: bloqueado
        private void UpdateRoleButton(Button button, TMP_Text label, string roleName, Photon.Realtime.Player owner)
        {
            if (owner == null)
            {
                label.text = roleName;
                button.interactable = true;
            }
            else if (owner.IsLocal)
            {
                label.text = $"{roleName} (você)";
                button.interactable = true;
            }
            else
            {
                label.text = $"{roleName} (parceiro)";
                button.interactable = false;
            }
        }

        private static Photon.Realtime.Player FindPlayerWithRole(PlayerRole role)
        {
            foreach (Photon.Realtime.Player player in PhotonNetwork.PlayerList)
            {
                if (PlayerRoleProperty.TryGet(player, out PlayerRole playerRole) && playerRole == role)
                    return player;
            }
            return null;
        }

        // ---------- Status ----------

        private void HandleStatus(string message)
        {
            statusText.text = message;
        }

        private void HandleFailure(string message)
        {
            statusText.text = message;
            SetConnectButtonsEnabled(true);
            RefreshRoles();
        }
    }
}