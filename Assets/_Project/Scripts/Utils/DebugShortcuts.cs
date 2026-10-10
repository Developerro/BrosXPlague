using UnityEngine;
using Plague.Gameplay;

namespace Plague.Utils
{
    // Atalhos de teste: so funcionam no Editor e em build de desenvolvimento
    public class DebugShortcuts : MonoBehaviour
    {
        [SerializeField] private KeyCode fakeDeliveryKey = KeyCode.F1;
        [SerializeField] private KeyCode fakeMistakeKey = KeyCode.F2;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            if (MatchScore.Instance == null) return;

            // Finge uma entrega certa: pontos, moedas e talvez a loja
            if (Input.GetKeyDown(fakeDeliveryKey))
                MatchScore.Instance.RegisterCorrect();

            // Finge um erro: -1 vida
            if (Input.GetKeyDown(fakeMistakeKey))
                MatchScore.Instance.RegisterMistake(1);
        }
#endif
    }
}