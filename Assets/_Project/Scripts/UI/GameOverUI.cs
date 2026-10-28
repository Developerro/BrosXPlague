using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Plague.Core;
using Plague.Gameplay;

namespace Plague.UI
{
    // Fim de jogo: pontuacao final e botao de voltar (so o host)
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private Button returnButton;
        [SerializeField] private TMP_Text waitingText;
        [SerializeField] private string lobbySceneName = "01_Lobby";

        private void Awake()
        {
            panel.SetActive(false);
        }

        private void Start()
        {
            returnButton.onClick.AddListener(OnReturnClicked);
            GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(GameState state)
        {
            if (state != GameState.GameOver) return;

            scoreText.text = $"Pontuação: {MatchScore.Instance.Score}";

            // So o host tem o botao; o outro espera
            bool isHost = PhotonNetwork.IsMasterClient;
            returnButton.gameObject.SetActive(isHost);
            waitingText.gameObject.SetActive(!isHost);

            panel.SetActive(true);
        }

        // Leva os dois pra escolha de papeis, na mesma sala
        private void OnReturnClicked()
        {
            if (!PhotonNetwork.IsMasterClient) return;

            returnButton.interactable = false;

            // Teste offline: nao tem lobby, recomeca a mesma cena
            string scene = PhotonNetwork.OfflineMode ? SceneManager.GetActiveScene().name : lobbySceneName;
            PhotonNetwork.LoadLevel(scene);
        }
    }
}