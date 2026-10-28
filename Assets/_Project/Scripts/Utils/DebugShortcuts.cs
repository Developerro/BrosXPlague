using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Gameplay;
using Plague.Networking;
using Plague.Patients;
using Plague.UI;

namespace Plague.Utils
{
    // Atalhos de teste: so funcionam no Editor e em build de desenvolvimento
    // Play direto na cena (sem lobby) cria uma sala offline com os dois papeis
    [DefaultExecutionOrder(-1000)]
    public class DebugShortcuts : MonoBehaviour
    {
        [Header("Keys")]
        [SerializeField] private KeyCode fakeDeliveryKey = KeyCode.F1;
        [SerializeField] private KeyCode fakeMistakeKey = KeyCode.F2;
        [SerializeField] private KeyCode spawnPatientKey = KeyCode.F3;
        [SerializeField] private KeyCode panicKey = KeyCode.F4;
        [SerializeField] private KeyCode openShopKey = KeyCode.F5;
        [SerializeField] private KeyCode slowerKey = KeyCode.F6;
        [SerializeField] private KeyCode fasterKey = KeyCode.F7;
        [SerializeField] private KeyCode infiniteLivesKey = KeyCode.F8;
        [SerializeField] private KeyCode switchPlayerKey = KeyCode.Tab;
        [SerializeField] private KeyCode togglePanelKey = KeyCode.F12;

        [Header("Start values (-1 = padrao do jogo)")]
        [SerializeField] private int startScore = -1;
        [SerializeField] private int startLives = -1;
        [SerializeField] private int startCoins = -1;

        [Header("Cheats")]
        [SerializeField] private bool infiniteLives;
        [SerializeField] private bool showPanel = true;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static readonly float[] speeds = { 0.25f, 0.5f, 1f, 2f, 4f };

        private PlayerNetworkController examiner;
        private PlayerNetworkController carrier;
        private PlayerNetworkController controlled;
        private GUIStyle panelStyle;
        private int speedIndex = 2; // 1x
        private bool startValuesApplied;

        private void Awake()
        {
            if (PhotonNetwork.InRoom) return;

            // Offline o PUN entra na sala na hora, antes dos Start da cena
            Debug.Log("[Debug] Cena aberta sem lobby. Criando sala offline.");
            PhotonNetwork.OfflineMode = true;
            PhotonNetwork.CreateRoom("OfflineTest");
        }

        private void Update()
        {
            if (Input.GetKeyDown(togglePanelKey))
                showPanel = !showPanel;

            if (PhotonNetwork.OfflineMode)
                UpdateOfflinePlayers();

            UpdateSpeed();

            if (MatchScore.Instance == null || !PhotonNetwork.IsMasterClient) return;

            // Todos os Start ja rodaram: aplica os valores iniciais uma vez
            if (!startValuesApplied)
                ApplyStartValues();

            if (Input.GetKeyDown(infiniteLivesKey))
                infiniteLives = !infiniteLives;

            MatchScore.Instance.InfiniteLives = infiniteLives;

            // Finge uma entrega certa: pontos, moedas e talvez a loja
            if (Input.GetKeyDown(fakeDeliveryKey))
                MatchScore.Instance.RegisterCorrect();

            // Finge um erro: -1 vida
            if (Input.GetKeyDown(fakeMistakeKey))
                MatchScore.Instance.RegisterMistake(1);

            if (Input.GetKeyDown(spawnPatientKey) && PatientQueue.Instance != null)
                PatientQueue.Instance.ForceSpawn();

            if (Input.GetKeyDown(panicKey) && PatientQueue.Instance != null)
                PatientQueue.Instance.ForcePanic();

            if (Input.GetKeyDown(openShopKey) && ShopManager.Instance != null)
                ShopManager.Instance.ForceOpen();
        }

        private void ApplyStartValues()
        {
            startValuesApplied = true;
            if (startScore < 0 && startLives < 0 && startCoins < 0) return;

            MatchScore score = MatchScore.Instance;
            int newScore = startScore >= 0 ? startScore : score.Score;

            // Comecar com pontos nao abre a loja na hora (use o atalho pra isso)
            if (ShopManager.Instance != null)
                ShopManager.Instance.SkipMilestonesUpTo(newScore);

            score.DebugSetValues(
                newScore,
                startLives >= 0 ? startLives : score.Lives,
                startCoins >= 0 ? startCoins : score.Coins
            );
        }

        // ---------- Velocidade ----------

        private void UpdateSpeed()
        {
            if (Input.GetKeyDown(slowerKey))
                speedIndex = Mathf.Max(0, speedIndex - 1);

            if (Input.GetKeyDown(fasterKey))
                speedIndex = Mathf.Min(speeds.Length - 1, speedIndex + 1);

            // A loja pausa e volta pra 1x ao fechar; so mexe com a partida rodando
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Running)
                Time.timeScale = speeds[speedIndex];
        }

        // ---------- Dois bonecos no offline ----------

        private void UpdateOfflinePlayers()
        {
            // Os bonecos nascem no Start do spawner; comeca controlando o Examinador
            if (controlled == null)
            {
                if (!FindPlayers()) return;
                SetControlled(examiner);
            }

            if (Input.GetKeyDown(switchPlayerKey) && !IsExamOpen())
                SetControlled(controlled == examiner ? carrier : examiner);
        }

        private bool FindPlayers()
        {
            foreach (PlayerNetworkController player in FindObjectsByType<PlayerNetworkController>(FindObjectsSortMode.None))
            {
                if (player.Role == PlayerRole.Examiner) examiner = player;
                else carrier = player;
            }
            return examiner != null && carrier != null;
        }

        private void SetControlled(PlayerNetworkController player)
        {
            controlled = player;
            examiner.SetControlled(player == examiner);
            carrier.SetControlled(player == carrier);
        }

        // Nao troca no meio do QTE, senao o Examinador fica travado
        private static bool IsExamOpen()
        {
            return ExamQTE.Instance != null && ExamQTE.Instance.BlocksInput;
        }

        // ---------- Painel na tela ----------

        private void OnGUI()
        {
            if (!showPanel) return;

            if (panelStyle == null)
            {
                panelStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 14,
                    richText = true,
                    padding = new RectOffset(10, 10, 8, 8)
                };
            }

            string text = BuildPanelText();
            Vector2 size = panelStyle.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(10f, 10f, size.x, size.y), text, panelStyle);
        }

        private string BuildPanelText()
        {
            string mode = PhotonNetwork.OfflineMode ? "OFFLINE" : (PhotonNetwork.IsMasterClient ? "HOST" : "CLIENTE");
            string text = $"<b>DEBUG</b> ({mode})\n";

            if (controlled != null)
                text += $"Controlando: <color=yellow>{RoleName(controlled.Role)}</color>\n";

            if (MatchScore.Instance != null)
            {
                string lives = infiniteLives ? "<color=cyan>infinitas</color>" : MatchScore.Instance.Lives.ToString();
                text += $"Pontos {MatchScore.Instance.Score}  Vidas {lives}  Moedas {MatchScore.Instance.Coins}\n";
                text += $"Dificuldade {Difficulty.Level * 100f:0}%  Velocidade {speeds[speedIndex]}x\n";
            }

            text += "\n";
            if (PhotonNetwork.OfflineMode)
                text += $"[{switchPlayerKey}] trocar boneco\n";
            if (PhotonNetwork.IsMasterClient)
            {
                text += $"[{fakeDeliveryKey}] finge entrega certa\n";
                text += $"[{fakeMistakeKey}] finge erro (-1 vida)\n";
                text += $"[{spawnPatientKey}] spawnar paciente\n";
                text += $"[{panicKey}] paciente da fila surta\n";
                text += $"[{openShopKey}] abrir loja\n";
                text += $"[{infiniteLivesKey}] vidas infinitas: {(infiniteLives ? "<color=cyan>LIGADO</color>" : "desligado")}\n";
            }
            text += $"[{slowerKey}/{fasterKey}] velocidade -/+\n";
            text += $"[{togglePanelKey}] esconder painel";

            return text;
        }

        private static string RoleName(PlayerRole role)
        {
            return role == PlayerRole.Examiner ? "Examinador" : "Carregador";
        }
#endif
    }
}
