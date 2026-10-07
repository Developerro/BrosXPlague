using TMPro;
using UnityEngine;
using Plague.Gameplay;

namespace Plague.UI
{
    public class ScoreHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text livesText;
        [SerializeField] private TMP_Text coinsText;

        private void Start()
        {
            MatchScore.Instance.OnChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (MatchScore.Instance != null)
                MatchScore.Instance.OnChanged -= Refresh;
        }

        private void Refresh()
        {
            scoreText.text = $"Pontos: {MatchScore.Instance.Score}";
            livesText.text = $"Vidas: {MatchScore.Instance.Lives}";
            coinsText.text = $"Moedas: {MatchScore.Instance.Coins}";
        }
    }
}