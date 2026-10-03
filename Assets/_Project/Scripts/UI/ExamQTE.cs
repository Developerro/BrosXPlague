using System;
using UnityEngine;
using UnityEngine.UI;
using Plague.Core;

namespace Plague.UI
{
    // Minigame do exame: acertar a faixa com Espaco, varias vezes seguidas
    public class ExamQTE : MonoBehaviour
    {
        public static ExamQTE Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private Image targetArc;
        [SerializeField] private RectTransform needle;

        [Header("Progresso")]
        [SerializeField] private Image[] progressDots;
        [SerializeField] private Color dotOffColor = new Color(1f, 1f, 1f, 0.25f);
        [SerializeField] private Color dotOnColor = Color.white;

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
            currentSpeed = config.needleSpeed * speedMultiplier;

            targetArc.fillAmount = config.targetArcSize / 360f;
            needle.localEulerAngles = Vector3.zero;

            PlaceArcAhead();
            RefreshDots();

            panel.SetActive(true);
            IsRunning = true;
        }

        // Fecha sem resultado (ex: o paciente acordou e voltou a correr)
        public void Cancel()
        {
            if (!IsRunning || failTimer > 0f) return;

            onFinished = null;
            Close();
        }

        private void Update()
        {
            if (!IsRunning) return;

            if (failTimer > 0f)
            {
                UpdateFailFeedback();
                return;
            }

            // Z negativo gira no sentido horario
            needleAngle = Mathf.Repeat(needleAngle + currentSpeed * Time.deltaTime, 360f);
            needle.localEulerAngles = new Vector3(0f, 0f, -needleAngle);

            if (!Input.GetKeyDown(KeyCode.Space)) return;

            if (IsNeedleInsideArc())
                RegisterHit();
            else
                Fail();
        }

        // Acertou: acende uma bolinha, acelera e muda a faixa de lugar
        private void RegisterHit()
        {
            hits++;
            RefreshDots();

            if (hits >= config.qteRequiredHits)
            {
                SendResult(true);
                Close();
                return;
            }

            currentSpeed *= 1f + config.qteSpeedUpPerHit;
            PlaceArcAhead();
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