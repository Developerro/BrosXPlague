using System;
using UnityEngine;
using UnityEngine.UI;
using Plague.Core;

namespace Plague.UI
{
    // Minigame do exame: acertar a faixa com Espaco
    public class ExamQTE : MonoBehaviour
    {
        public static ExamQTE Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private Image targetArc;
        [SerializeField] private RectTransform needle;

        public bool IsRunning { get; private set; }

        private GameConfig config;
        private Action<bool> onFinished; // devolve o resultado pra quem abriu
        private float needleAngle;
        private float arcStart;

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

        // Abre o QTE com a faixa numa posicao aleatoria
        public void Open(Action<bool> onFinishedCallback)
        {
            onFinished = onFinishedCallback;
            needleAngle = 0f;

            // Evita a faixa nascer em cima do ponteiro
            arcStart = UnityEngine.Random.Range(60f, 300f);

            targetArc.fillAmount = config.targetArcSize / 360f;
            targetArc.rectTransform.localEulerAngles = new Vector3(0f, 0f, -arcStart);
            needle.localEulerAngles = Vector3.zero;

            panel.SetActive(true);
            IsRunning = true;
        }

        private void Update()
        {
            if (!IsRunning) return;

            // Z negativo gira no sentido horario
            needleAngle = Mathf.Repeat(needleAngle + config.needleSpeed * Time.deltaTime, 360f);
            needle.localEulerAngles = new Vector3(0f, 0f, -needleAngle);

            if (Input.GetKeyDown(KeyCode.Space))
                Finish(IsNeedleInsideArc());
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