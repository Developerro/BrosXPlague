using System;
using Photon.Pun;
using UnityEngine;
using Plague.Core;

namespace Plague.Gameplay
{
    // Pontos, vidas e moedas da partida: o host decide, os dois recebem
    [RequireComponent(typeof(PhotonView))]
    public class MatchScore : MonoBehaviourPun
    {
        public static MatchScore Instance { get; private set; }

        public int Score { get; private set; }
        public int Lives { get; private set; }
        public int Coins { get; private set; }

        // Debug: errar nao tira vida (so vale no host, que decide)
        public bool InfiniteLives { get; set; }

        // Maximo de vidas: sobe com o buff Vida extra
        public int LivesCap => config.livesCap + (ShopManager.IsActive(BuffType.ExtraMaxLife) ? config.extraMaxLives : 0);

        public event Action OnChanged; // o HUD escuta

        private GameConfig config;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        // Os dois comecam iguais, sem precisar de rede
        private void Start()
        {
            config = GameManager.Instance.Config;
            Score = 0;
            Lives = config.maxLives;
            Coins = 0;
            OnChanged?.Invoke();

            if (ShopManager.Instance != null)
                ShopManager.Instance.OnBuffBought += HandleBuffBought;
        }

        private void OnDestroy()
        {
            if (ShopManager.Instance != null)
                ShopManager.Instance.OnBuffBought -= HandleBuffBought;
        }

        // So o host chama: soma pontos e moedas, e da vida extra a cada X pontos
        public void RegisterCorrect()
        {
            if (!PhotonNetwork.IsMasterClient) return;

            int newScore = Score + config.pointsPerCorrectDelivery;
            int newLives = Lives;

            bool reachedBonus = newScore / config.pointsPerBonusLife > Score / config.pointsPerBonusLife;
            if (reachedBonus)
                newLives = Mathf.Min(LivesCap, Lives + 1);

            SendScore(newScore, newLives, Coins + config.coinsPerCorrectDelivery);
        }

        // So o host chama
        public void RegisterMistake(int livesLost)
        {
            if (!PhotonNetwork.IsMasterClient || InfiniteLives) return;
            SendScore(Score, Mathf.Max(0, Lives - livesLost), Coins);
        }

        // Debug, so o host: define os valores de uma vez
        public void DebugSetValues(int score, int lives, int coins)
        {
            if (!PhotonNetwork.IsMasterClient) return;
            SendScore(score, Mathf.Clamp(lives, 1, LivesCap), coins);
        }

        // So o host chama: desconta se tiver moeda suficiente
        public bool TrySpendCoins(int amount)
        {
            if (!PhotonNetwork.IsMasterClient || Coins < amount) return false;

            SendScore(Score, Lives, Coins - amount);
            return true;
        }

        // Host: comprou Vida extra, ja ganha a vida
        private void HandleBuffBought(BuffType buff)
        {
            if (buff != BuffType.ExtraMaxLife || !PhotonNetwork.IsMasterClient) return;
            SendScore(Score, Mathf.Min(LivesCap, Lives + config.extraMaxLives), Coins);
        }

        private void SendScore(int score, int lives, int coins)
        {
            photonView.RPC(nameof(RpcSetScore), RpcTarget.All, score, lives, coins);
        }

        [PunRPC]
        private void RpcSetScore(int score, int lives, int coins)
        {
            Score = score;
            Lives = lives;
            Coins = coins;
            OnChanged?.Invoke();

            // Acabaram as vidas: cada tela encerra a partida sozinha
            if (Lives <= 0 && GameManager.Instance.State == GameState.Running)
                GameManager.Instance.SetState(GameState.GameOver);
        }
    }
}