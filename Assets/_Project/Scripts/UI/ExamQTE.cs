using System;
using UnityEngine;
using UnityEngine.UI;
using Plague.Core;

namespace Plague.UI
{
    // Minigame do exame: acertar a faixa com Espaco, varias vezes seguidas
    // Acertar o meio (faixa certeira) completa na hora
    public class ExamQTE : MonoBehaviour
    {
        public static ExamQTE Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private Image targetArc;
        [SerializeField] private Image perfectArc; // faixa certeira, no meio da targetArc
        [SerializeField] private RectTransform needle;

        [Header("Progresso")]
        [SerializeField] private Image[] progressDots;
        [SerializeField] private Image[] dotGlows; // brilho de cada bolinha, na mesma ordem
        [SerializeField] private Color dotOffColor = new Color(1f, 1f, 1f, 0.25f);
        [SerializeField] private Color dotOnColor = Color.white;
        [SerializeField] private float glowMaxScale = 2.2f; // o brilho cresce ate isso enquanto some
        [SerializeField, Range(0f, 1f)] private float glowStrength = 0.7f; // opacidade no comeco do brilho
        [SerializeField] private float dotPopScale = 1.4f; // a bolinha estoura e volta

        [Header("Erro")]
        [SerializeField] private RectTransform shakeTarget;
        [SerializeField] private Image background;
        [SerializeField] private Color failColor = new Color(0.8f, 0.15f, 0.15f, 1f);
        [SerializeField] private float shakeStrength = 12f; // em pixels

        public bool IsRunning { get; private set; }

        // Aberto, ou acabou de fechar neste frame: o Espaco nao vira golpe
        public bool BlocksInput => IsRunning || Time.frameCount == closedFrame;

        private GameConfig config;
        private Action<bool> onFinished; // devolve o resultado pra quem abriu
        private float needleAngle;
        private float arcStart;
        private float currentSpeed;
        private int hits;
        private float failTimer;
        private float successTimer;
        private float[] glowTimers;
        private int closedFrame = -1;
        private Vector2 shakeOrigin;
        private Color backgroundColor;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            shakeOrigin = shakeTarget.anchoredPosition;
            backgroundColor = background.color;
            glowTimers = new float[progressDots.Length];
            panel.SetActive(false);
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
        }

        // O multiplicador vem da dificuldade da partida
        public void Open(Action<bool> onFinishedCallback, float speedMultiplier = 1f)
        {
            onFinished = onFinishedCallback;
            needleAngle = 0f;
            hits = 0;
            failTimer = 0f;
            successTimer = 0f;
            ResetGlows();
            currentSpeed = config.needleSpeed * speedMultiplier;

            targetArc.fillAmount = config.targetArcSize / 360f;
            perfectArc.fillAmount = config.perfectArcSize / 360f;
            needle.localEulerAngles = Vector3.zero;

            PlaceArcAhead();
            RefreshDots();

            panel.SetActive(true);
            IsRunning = true;
        }

        // Fecha sem resultado (ex: o paciente acordou e voltou a correr)
        public void Cancel()
        {
            if (!IsRunning || failTimer > 0f || successTimer > 0f) return;

            onFinished = null;
            Close();
        }

        private void Update()
        {
            if (!IsRunning) return;

            UpdateGlows();

            if (failTimer > 0f)
            {
                UpdateFailFeedback();
                return;
            }

            if (successTimer > 0f)
            {
                UpdateSuccessHold();
                return;
            }

            // Z negativo gira no sentido horario
            needleAngle = Mathf.Repeat(needleAngle + currentSpeed * Time.deltaTime, 360f);
            needle.localEulerAngles = new Vector3(0f, 0f, -needleAngle);

            if (!Input.GetKeyDown(KeyCode.Space)) return;

            if (IsNeedleInsidePerfect())
                RegisterPerfect();
            else if (IsNeedleInsideArc())
                RegisterHit();
            else
                Fail();
        }

        // Certeiro: completa na hora e todas as bolinhas que faltavam brilham juntas
        private void RegisterPerfect()
        {
            for (int i = hits; i < config.qteRequiredHits; i++)
                Glow(i);

            hits = config.qteRequiredHits;
            RefreshDots();
            Complete();
        }

        // Acertou: acende uma bolinha com brilho, acelera e muda a faixa de lugar
        private void RegisterHit()
        {
            Glow(hits);
            hits++;
            RefreshDots();

            if (hits >= config.qteRequiredHits)
            {
                Complete();
                return;
            }

            currentSpeed *= 1f + config.qteSpeedUpPerHit;
            PlaceArcAhead();
        }

        // Resultado sai na hora; o painel fica aberto um instante pra ver o brilho
        private void Complete()
        {
            SendResult(true);
            successTimer = config.qteSuccessHoldDuration;
        }

        private void UpdateSuccessHold()
        {
            successTimer -= Time.deltaTime;
            if (successTimer <= 0f)
                Close();
        }

        // ---------- Brilho das bolinhas ----------

        private void Glow(int index)
        {
            if (index < 0 || index >= glowTimers.Length) return;
            glowTimers[index] = config.qteGlowDuration;
        }

        // Brilho cresce e some; a bolinha estoura e volta ao tamanho
        private void UpdateGlows()
        {
            for (int i = 0; i < glowTimers.Length; i++)
            {
                if (glowTimers[i] <= 0f) continue;

                glowTimers[i] = Mathf.Max(0f, glowTimers[i] - Time.deltaTime);
                float t = 1f - glowTimers[i] / config.qteGlowDuration; // 0 no comeco, 1 no fim

                SetGlow(i, (1f - t) * glowStrength, Mathf.Lerp(1f, glowMaxScale, t));
                progressDots[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(dotPopScale, 1f, t);
            }
        }

        private void ResetGlows()
        {
            for (int i = 0; i < glowTimers.Length; i++)
            {
                glowTimers[i] = 0f;
                SetGlow(i, 0f, 1f);
                progressDots[i].rectTransform.localScale = Vector3.one;
            }
        }

        private void SetGlow(int index, float alpha, float scale)
        {
            if (dotGlows == null || index >= dotGlows.Length || dotGlows[index] == null) return;

            Image glow = dotGlows[index];
            Color color = glow.color;
            color.a = alpha;
            glow.color = color;
            glow.rectTransform.localScale = Vector3.one * scale;
        }

        // Errou: o paciente ja foge, mas o QTE segura o Examinador chacoalhando
        private void Fail()
        {
            SendResult(false);

            failTimer = config.qteFailHoldDuration;
            background.color = failColor;
        }

        private void UpdateFailFeedback()
        {
            failTimer -= Time.deltaTime;
            shakeTarget.anchoredPosition = shakeOrigin + UnityEngine.Random.insideUnitCircle * shakeStrength;

            if (failTimer > 0f) return;

            shakeTarget.anchoredPosition = shakeOrigin;
            background.color = backgroundColor;
            Close();
        }

        // Faixa sempre um pouco a frente do ponteiro, pra dar tempo de reagir
        private void PlaceArcAhead()
        {
            arcStart = Mathf.Repeat(needleAngle + UnityEngine.Random.Range(90f, 270f), 360f);
            targetArc.rectTransform.localEulerAngles = new Vector3(0f, 0f, -arcStart);

            // A certeira fica centralizada dentro da faixa
            float perfectStart = arcStart + (config.targetArcSize - config.perfectArcSize) * 0.5f;
            perfectArc.rectTransform.localEulerAngles = new Vector3(0f, 0f, -perfectStart);
        }

        private void RefreshDots()
        {
            for (int i = 0; i < progressDots.Length; i++)
                progressDots[i].color = i < hits ? dotOnColor : dotOffColor;
        }

        // Ponteiro dentro da faixa, considerando a volta dos 360
        private bool IsNeedleInsideArc()
        {
            float offset = Mathf.Repeat(needleAngle - arcStart, 360f);
            return offset <= config.targetArcSize;
        }

        // Ponteiro no meio da faixa, dentro da certeira
        private bool IsNeedleInsidePerfect()
        {
            float offset = Mathf.Repeat(needleAngle - arcStart, 360f);
            float margin = (config.targetArcSize - config.perfectArcSize) * 0.5f;
            return offset >= margin && offset <= margin + config.perfectArcSize;
        }

        // Avisa quem abriu, uma vez so
        private void SendResult(bool success)
        {
            Action<bool> callback = onFinished;
            onFinished = null;
            callback?.Invoke(success);
        }

        private void Close()
        {
            IsRunning = false;
            panel.SetActive(false);
            closedFrame = Time.frameCount;
        }

        // Temporario: teste pelo Inspector
        [ContextMenu("Test Open")]
        private void TestOpen()
        {
            Open(success => Debug.Log($"[ExamQTE] {(success ? "ACERTOU" : "ERROU")}"));
        }
    }
}