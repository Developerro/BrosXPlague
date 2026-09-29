using UnityEngine;
using Plague.Core;

namespace Plague.Player
{
    // Carroca na frente do Carregador, com o cabo virado pra ele
    public class CartVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer carrierRenderer;
        [SerializeField] private SpriteRenderer cartRenderer;

        [Header("Posicao")]
        [SerializeField] private float sideOffset = 0.8f;
        [SerializeField] private float verticalOffset = -0.15f;
        [SerializeField] private bool handlePointsRight = true; // lado do cabo no sprite original

        [Header("Rodas")]
        [SerializeField] private Sprite[] wheelFrames;
        [SerializeField] private float minWheelFps = 6f; // assim que comeca a andar
        [SerializeField] private float maxWheelFps = 18f; // na velocidade maxima

        private GameConfig config;
        private Vector3 lastCarrierPosition;
        private float smoothedSpeed;
        private float frameClock;

        private void Start()
        {
            config = GameManager.Instance.Config;
        }

        private void OnEnable()
        {
            lastCarrierPosition = carrierRenderer.transform.position;
        }

        private void LateUpdate()
        {
            // flipX do Carregador = olhando pra esquerda
            bool facingLeft = carrierRenderer.flipX;
            float side = facingLeft ? -1f : 1f;

            transform.localPosition = new Vector3(side * sideOffset, verticalOffset, 0f);
            cartRenderer.flipX = handlePointsRight ? !facingLeft : facingLeft;

            UpdateWheels();
        }

        // Rodas giram mais rapido quanto mais rapido o Carregador anda
        private void UpdateWheels()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Usa a posicao do Carregador: a carroca pula de lado quando ele vira
            Vector3 carrierPosition = carrierRenderer.transform.position;
            float rawSpeed = (carrierPosition - lastCarrierPosition).magnitude / dt;
            lastCarrierPosition = carrierPosition;

            // Suaviza: a fisica nao move o corpo em todo frame da tela
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, rawSpeed, 1f - Mathf.Exp(-10f * dt));

            if (wheelFrames == null || wheelFrames.Length == 0 || config == null) return;
            if (smoothedSpeed < 0.1f) return; // parado: segura o frame atual

            float t = Mathf.Clamp01(smoothedSpeed / config.cartSpeed);
            float fps = Mathf.Lerp(minWheelFps, maxWheelFps, t);

            frameClock = Mathf.Repeat(frameClock + fps * dt, wheelFrames.Length);
            cartRenderer.sprite = wheelFrames[(int)frameClock];
        }
    }
}