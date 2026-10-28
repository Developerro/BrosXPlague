using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Gameplay;
using Plague.Networking;
using Plague.UI;

namespace Plague.Utils
{
    // Atalhos de teste: so funcionam no Editor e em build de desenvolvimento
    // Play direto na cena (sem lobby) cria uma sala offline com os dois papeis
    [DefaultExecutionOrder(-1000)]
    public class DebugShortcuts : MonoBehaviour
    {
        [SerializeField] private KeyCode fakeDeliveryKey = KeyCode.F1;
        [SerializeField] private KeyCode fakeMistakeKey = KeyCode.F2;
        [SerializeField] private KeyCode switchPlayerKey = KeyCode.Tab;
        [SerializeField] private KeyCode togglePanelKey = KeyCode.F12;
        [SerializeField] private bool showPanel = true;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private PlayerNetworkController examiner;
        private PlayerNetworkController carrier;
        private PlayerNetworkController controlled;
        private GUIStyle panelStyle;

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

            if (MatchScore.Instance == null) return;

            // Finge uma entrega certa: pontos, moedas e talvez a loja
            if (Input.GetKeyDown(fakeDeliveryKey))
                MatchScore.Instance.RegisterCorrect();

            // Finge um erro: -1 vida
            if (Input.GetKeyDown(fakeMistakeKey))
                MatchScore.Instance.RegisterMistake(1);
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

            text += "\n";
            if (PhotonNetwork.OfflineMode)
                text += $"[{switchPlayerKey}] trocar boneco\n";
            if (PhotonNetwork.IsMasterClient)
            {
                text += $"[{fakeDeliveryKey}] finge entrega certa\n";
                text += $"[{fakeMistakeKey}] finge erro (-1 vida)\n";
            }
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
