using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Plague.Gameplay;

namespace Plague.UI
{
    [System.Serializable]
    public class ShopOfferView
    {
        public Button button;
        public Image icon;
        public TMP_Text title;
        public TMP_Text description;
        public TMP_Text votes;
    }

    // Menu da escolha de buff: mostra as ofertas, as pilhas e os votos dos dois
    public class ShopUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private ShopOfferView[] offerViews;
        [SerializeField] private Button skipButton;
        [SerializeField] private TMP_Text skipVotesText;

        private void Awake()
        {
            panel.SetActive(false);
        }

        private void Start()
        {
            for (int i = 0; i < offerViews.Length; i++)
            {
                int index = i; // cada botao lembra o proprio numero
                offerViews[i].button.onClick.AddListener(() => ShopManager.Instance.Vote(index));
            }
            skipButton.onClick.AddListener(() => ShopManager.Instance.Vote(ShopManager.SkipChoice));

            ShopManager.Instance.OnShopOpened += HandleOpened;
            ShopManager.Instance.OnVotesChanged += Refresh;
            ShopManager.Instance.OnShopClosed += HandleClosed;
        }

        private void OnDestroy()
        {
            if (ShopManager.Instance == null) return;
            ShopManager.Instance.OnShopOpened -= HandleOpened;
            ShopManager.Instance.OnVotesChanged -= Refresh;
            ShopManager.Instance.OnShopClosed -= HandleClosed;
        }

        private void HandleOpened()
        {
            panel.SetActive(true);
            Refresh();
        }

        private void HandleClosed()
        {
            panel.SetActive(false);
        }

        // Redesenha ofertas, pilhas e quem votou em que
        private void Refresh()
        {
            ShopManager shop = ShopManager.Instance;
            BuffOffer[] offers = shop.CurrentOffers;

            for (int i = 0; i < offerViews.Length; i++)
            {
                ShopOfferView view = offerViews[i];
                bool hasOffer = i < offers.Length;

                view.button.gameObject.SetActive(hasOffer);
                if (!hasOffer) continue;

                BuffOffer offer = offers[i];

                // So mostra a pilha em quem empilha: "Fila maior (1/3)"
                int max = shop.MaxStacks(offer.type);
                view.title.text = max > 1
                    ? $"{offer.title} ({ShopManager.Stacks(offer.type) + 1}/{max})"
                    : offer.title;
                view.description.text = offer.description;
                view.icon.sprite = offer.icon;
                view.icon.enabled = offer.icon != null; // sem sprite nao mostra quadrado branco
                view.votes.text = VotesFor(i);
            }

            skipVotesText.text = VotesFor(ShopManager.SkipChoice);
        }

        // "Você", "Parceiro" ou os dois
        private static string VotesFor(int choice)
        {
            string result = "";

            foreach (Photon.Realtime.Player player in PhotonNetwork.PlayerList)
            {
                if (ShopManager.Instance.GetVote(player.ActorNumber) != choice) continue;

                string who = player.IsLocal ? "Você" : "Parceiro";
                result = result.Length == 0 ? who : $"{result} + {who}";
            }
            return result;
        }
    }
}