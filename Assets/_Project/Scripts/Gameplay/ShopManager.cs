using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Patients;

namespace Plague.Gameplay
{
    [System.Serializable]
    public class BuffOffer
    {
        public BuffType type;
        public string title;
        [TextArea] public string description;
        public Sprite icon;
    }

    // Escolha de buff: abre a cada X pontos, pausa o jogo, os dois votam e o buff sai de graca
    [RequireComponent(typeof(PhotonView))]
    public class ShopManager : MonoBehaviourPun
    {
        public const int SkipChoice = -1;
        public const int NoVote = -2;

        public static ShopManager Instance { get; private set; }

        // A ordem tem que ser igual nas duas maquinas (vem da cena)
        [SerializeField]
        private BuffOffer[] catalog =
        {
            new BuffOffer { type = BuffType.StableCart, title = "Carroça firme", description = "A carroça acelera e freia mais rápido." },
            new BuffOffer { type = BuffType.BiggerQueue, title = "Fila maior", description = "+2 lugares na fila." },
            new BuffOffer { type = BuffType.BiggerWaiting, title = "Espera maior", description = "+2 lugares na área de espera." },
            new BuffOffer { type = BuffType.PermanentStun, title = "Tontura eterna", description = "Quem fica tonto só acorda quando for pego." },
            new BuffOffer { type = BuffType.ExtraMaxLife, title = "Vida extra", description = "+1 no máximo de vidas, e já ganha essa vida." },
            new BuffOffer { type = BuffType.ExaminerSpeed, title = "Examinador veloz", description = "O Examinador corre 30% mais rápido." },
            new BuffOffer { type = BuffType.DoubleCart, title = "Duas pessoas na carroça", description = "+1 lugar na carroça." },
            new BuffOffer { type = BuffType.CartRunOver, title = "Carroça atropela", description = "A carroça em velocidade deixa o fugitivo tonto." }
        };

        public event System.Action OnShopOpened;
        public event System.Action OnVotesChanged;
        public event System.Action OnShopClosed;
        public event System.Action<BuffType> OnBuffBought; // os efeitos escutam

        public bool IsOpen { get; private set; }
        public BuffOffer[] CurrentOffers { get; private set; } = new BuffOffer[0];

        private readonly Dictionary<BuffType, int> stacks = new Dictionary<BuffType, int>(); // buff -> quantas vezes pegou
        private readonly Dictionary<int, int> votes = new Dictionary<int, int>(); // jogador -> escolha
        private GameConfig config;
        private int lastMilestone;
        private bool openPending;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Com o jogo pausado, o PUN precisa continuar recebendo os votos
            PhotonNetwork.MinimalTimeScaleToDispatchInFixedUpdate = 0.5f;
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
            MatchScore.Instance.OnChanged += HandleScoreChanged;
        }

        private void OnDestroy()
        {
            if (MatchScore.Instance != null)
                MatchScore.Instance.OnChanged -= HandleScoreChanged;

            // Nunca deixa o jogo pausado ao sair da cena
            Time.timeScale = 1f;
        }

        // Atalho pros efeitos: quantas vezes a dupla pegou esse buff
        public static int Stacks(BuffType type) => Instance != null && Instance.stacks.TryGetValue(type, out int count) ? count : 0;

        public static bool IsActive(BuffType type) => Stacks(type) > 0;

        // Limite de pilhas: os de liga/desliga so uma vez
        public int MaxStacks(BuffType type)
        {
            switch (type)
            {
                case BuffType.StableCart: return config.stableCartMaxStacks;
                case BuffType.BiggerQueue: return config.biggerQueueMaxStacks;
                case BuffType.BiggerWaiting: return config.biggerWaitingMaxStacks;
                case BuffType.ExtraMaxLife: return config.extraLifeMaxStacks;
                case BuffType.ExaminerSpeed: return config.examinerSpeedMaxStacks;
                case BuffType.DoubleCart: return config.doubleCartMaxStacks;
                default: return 1;
            }
        }

        // Pode aparecer no sorteio: nao chegou no limite e, na fila e espera, ainda tem lugar na cena
        private bool CanOffer(BuffType type)
        {
            if (Stacks(type) >= MaxStacks(type)) return false;

            if (type == BuffType.BiggerQueue)
                return PatientQueue.Instance != null && PatientQueue.Instance.Capacity < PatientQueue.Instance.SlotCount;

            if (type == BuffType.BiggerWaiting)
                return WaitingArea.Instance != null && WaitingArea.Instance.Capacity < WaitingArea.Instance.SlotCount;

            return true;
        }

        public int GetVote(int actorNumber) => votes.TryGetValue(actorNumber, out int choice) ? choice : NoVote;

        // ---------- Abrir (host) ----------

        // Passou de mais um multiplo de X pontos: a loja precisa abrir
        private void HandleScoreChanged()
        {
            if (!PhotonNetwork.IsMasterClient || config == null) return;

            int milestone = MatchScore.Instance.Score / config.shopIntervalScore;
            if (milestone <= lastMilestone) return;

            lastMilestone = milestone;
            openPending = true;
        }

        // Debug: abre a loja assim que ninguem estiver examinando
        public void ForceOpen()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            openPending = true;
        }

        // Debug: comecar com pontos nao abre a loja dos marcos ja passados
        public void SkipMilestonesUpTo(int score)
        {
            lastMilestone = Mathf.Max(lastMilestone, score / config.shopIntervalScore);
        }

        // Espera a partida estar rodando e ninguem no meio de um exame
        private void Update()
        {
            if (!PhotonNetwork.IsMasterClient || !openPending) return;
            if (GameManager.Instance.State != GameState.Running) return;
            if (IsAnyoneBeingExamined()) return;

            openPending = false;
            OpenShop();
        }

        private static bool IsAnyoneBeingExamined()
        {
            for (int i = 0; i < Patient.All.Count; i++)
            {
                if (Patient.All[i].IsBeingExamined)
                    return true;
            }
            return false;
        }

        // Sorteia ate 3 buffs que ainda podem empilhar
        private void OpenShop()
        {
            List<int> available = new List<int>();
            for (int i = 0; i < catalog.Length; i++)
            {
                if (CanOffer(catalog[i].type))
                    available.Add(i);
            }

            // Tudo no limite: a escolha nao abre mais
            if (available.Count == 0) return;

            int count = Mathf.Min(3, available.Count);
            int[] picks = new int[count];
            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(0, available.Count);
                picks[i] = available[index];
                available.RemoveAt(index);
            }

            photonView.RPC(nameof(RpcOpenShop), RpcTarget.All, picks);
        }

        [PunRPC]
        private void RpcOpenShop(int[] catalogIndexes)
        {
            CurrentOffers = new BuffOffer[catalogIndexes.Length];
            for (int i = 0; i < catalogIndexes.Length; i++)
                CurrentOffers[i] = catalog[catalogIndexes[i]];

            votes.Clear();
            IsOpen = true;

            GameManager.Instance.SetState(GameState.Shopping);
            Time.timeScale = 0f;

            OnShopOpened?.Invoke();
        }

        // ---------- Votar ----------

        // Chamado pela UI: indice da oferta, ou SkipChoice pra pular
        public void Vote(int choice)
        {
            if (!IsOpen) return;
            photonView.RPC(nameof(RpcVote), RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber, choice);
        }

        [PunRPC]
        private void RpcVote(int actorNumber, int choice)
        {
            if (!IsOpen) return;

            votes[actorNumber] = choice;
            OnVotesChanged?.Invoke();

            if (PhotonNetwork.IsMasterClient)
                TryResolve();
        }

        // Host: os dois votaram no mesmo? pega ou pula
        private void TryResolve()
        {
            if (votes.Count < PhotonNetwork.CurrentRoom.PlayerCount) return;

            int agreed = NoVote;
            foreach (int choice in votes.Values)
            {
                if (agreed == NoVote)
                    agreed = choice;
                else if (choice != agreed)
                    return;
            }

            if (agreed == SkipChoice)
            {
                photonView.RPC(nameof(RpcCloseShop), RpcTarget.All);
                return;
            }

            BuffOffer offer = CurrentOffers[agreed];
            photonView.RPC(nameof(RpcBuy), RpcTarget.All, (int)offer.type);
            photonView.RPC(nameof(RpcCloseShop), RpcTarget.All);
        }

        [PunRPC]
        private void RpcBuy(int type)
        {
            BuffType buff = (BuffType)type;
            stacks[buff] = Stacks(buff) + 1;

            Debug.Log($"[Shop] Pegou: {buff} ({stacks[buff]})");
            OnBuffBought?.Invoke(buff);
        }

        [PunRPC]
        private void RpcCloseShop()
        {
            IsOpen = false;
            votes.Clear();
            CurrentOffers = new BuffOffer[0];

            Time.timeScale = 1f;
            GameManager.Instance.SetState(GameState.Running);

            OnShopClosed?.Invoke();
        }
    }
}