using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Plague.Networking;

namespace Plague.UI
{
    public class LobbyUI : MonoBehaviour
    {
        [SerializeField] private TMP_InputField roomCodeInput;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private TMP_Text statusText;

        private void Start()
        {
            hostButton.onClick.AddListener(OnHostClicked);
            joinButton.onClick.AddListener(OnJoinClicked);

            ConnectionManager.Instance.OnStatusChanged += HandleStatus;
            ConnectionManager.Instance.OnConnectionFailed += HandleFailure;
        }

        private void OnDestroy()
        {
            if (ConnectionManager.Instance == null) return;
            ConnectionManager.Instance.OnStatusChanged -= HandleStatus;
            ConnectionManager.Instance.OnConnectionFailed -= HandleFailure;
        }

        private void OnHostClicked()
        {
            SetButtonsEnabled(false);
            ConnectionManager.Instance.HostRoom(roomCodeInput.text);
        }

        private void OnJoinClicked()
        {
            SetButtonsEnabled(false);
            ConnectionManager.Instance.JoinRoom(roomCodeInput.text);
        }

        private void HandleStatus(string message)
        {
            statusText.text = message;
        }

        private void HandleFailure(string message)
        {
            statusText.text = message;
            SetButtonsEnabled(true);
        }

        private void SetButtonsEnabled(bool value)
        {
            hostButton.interactable = value;
            joinButton.interactable = value;
        }
    }
}