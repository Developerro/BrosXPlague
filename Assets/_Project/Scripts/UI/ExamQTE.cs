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

        public bool IsRunning { get; private set; }

        private GameConfig config;
        private Action<bool> onFinished; // devolve o resultado pra quem abriu
        private float needleAngle;
        private float arcStart;
        private float currentSpeed;
        private int hits;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            panel.SetActive(false);
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
        }

        // O multiplicador vem da dificuldade da partida (Passo 4)
        public void Open(Action<bool> onFinishedCallback, float speedMultiplier = 1f)
        {
            onFinished = onFinishedCallback;
            needleAngle = 0f;
            hits = 0;
            currentSpeed = config.needleSpeed * speedMultiplier;

            targetArc.fillAmount = config.targetArcSize / 360f;
            needle.localEulerAngles = Vector3.zero;

            PlaceArcAhead();
            RefreshDots();

            panel.SetActive(true);
            IsRunning = true;
        }

        private void Update()
        {
            if (!IsRunning) return;

            // Z negativo gira no sentido horario
            needleAngle = Mathf.Repeat(needleAngle + currentSpeed * Time.deltaTime, 360f);
            needle.localEulerAngles = new Vector3(0f, 0f, -needleAngle);

            if (!Input.GetKeyDown(KeyCode.Space)) return;

            if (IsNeedleInsideArc())
                RegisterHit();
            else
                Finish(false);
        }

        // Acertou: acende uma bolinha, acelera e muda a faixa de lugar
        private void RegisterHit()
        {
            hits++;
            RefreshDots();

            if (hits >= config.qteRequiredHits)
            {
                Finish(true);
                return;
            }

            currentSpeed *= 1f + config.qteSpeedUpPerHit;
            PlaceArcAhead();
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

        // Fecha e avisa o resultado
        private void Finish(bool success)
        {
            IsRunning = false;
            panel.SetActive(false);

            Action<bool> callback = onFinished;
            onFinished = null;
            callback?.Invoke(success);
        }

        // Temporario: teste pelo Inspector
        [ContextMenu("Test Open")]
        private void TestOpen()
        {
            Open(success => Debug.Log($"[ExamQTE] {(success ? "ACERTOU" : "ERROU")}"));
        }
    }
}