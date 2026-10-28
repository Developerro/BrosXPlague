using Photon.Pun;
using UnityEngine;
using UnityEngine.U2D;
using Plague.Core;

namespace Plague.Gameplay
{
    // Abertura: close no barco chegando, a camera afasta e a partida comeca
    // Cada maquina toca a sua; o host decide quando a partida comeca pros dois
    [DefaultExecutionOrder(-50)] // segura a partida antes do Start do GameManager
    [RequireComponent(typeof(PhotonView))]
    public class IntroCutscene : MonoBehaviourPun
    {
        [SerializeField] private bool playIntro = true; // desligue pra testar mais rapido
        [SerializeField] private Transform boat;
        [SerializeField] private SpriteRenderer boatRenderer;
        [SerializeField] private Transform boatStart; // fora da tela, na agua a direita
        [SerializeField] private Transform boatDock; // encostado na ponte
        [SerializeField] private Camera targetCamera;
        [SerializeField] private PixelPerfectCamera pixelPerfect;
        [SerializeField] private Rect cameraLimits = new Rect(-20f, -10f, 50f, 20f); // borda do mapa, o close nao mostra fora

        private GameConfig config;
        private Vector3 homePosition;
        private float homeSize;
        private Vector3 closeUpPosition;
        private float timer;
        private bool isPlaying;

        private void Start()
        {
            config = GameManager.Instance.Config;

            // Sem intro: o barco ja esta parado e o GameManager comeca direto
            if (!playIntro)
            {
                boat.position = boatDock.position;
                return;
            }

            GameManager.Instance.SetState(GameState.Preparing);

            // O Pixel Perfect trava o zoom; desliga durante a intro
            homePosition = targetCamera.transform.position;
            homeSize = pixelPerfect.refResolutionY / (2f * pixelPerfect.assetsPPU);
            pixelPerfect.enabled = false;

            boat.position = boatStart.position;
            isPlaying = true;
        }

        private void Update()
        {
            if (!isPlaying) return;

            // Qualquer tecla pula a intro desta tela
            if (Input.anyKeyDown)
            {
                Finish();
                return;
            }

            timer += Time.deltaTime;

            if (timer < config.introBoatDuration)
                UpdateArrival(timer / config.introBoatDuration);
            else
                UpdateZoomOut((timer - config.introBoatDuration) / config.introZoomDuration);
        }

        // Barco navega devagar, passa um pouco do ponto e volta (tranco), com a camera colada nele
        private void UpdateArrival(float t)
        {
            boat.position = ArrivalPosition(t);

            closeUpPosition = BoatFocus();
            SetCamera(closeUpPosition, config.introCloseUpSize);
        }

        // Barco parado; a camera volta pra visao do jogo
        private void UpdateZoomOut(float t)
        {
            boat.position = boatDock.position;

            if (t >= 1f)
            {
                Finish();
                return;
            }

            float eased = Mathf.SmoothStep(0f, 1f, t);
            SetCamera(
                Vector3.Lerp(closeUpPosition, homePosition, eased),
                Mathf.Lerp(config.introCloseUpSize, homeSize, eased)
            );
        }

        // 85% do tempo navegando ate um pouco depois do ponto, o resto voltando pro ponto
        private Vector3 ArrivalPosition(float t)
        {
            const float sailPart = 0.85f;

            Vector3 direction = (boatDock.position - boatStart.position).normalized;
            Vector3 pastDock = boatDock.position + direction * config.introDockOvershoot;

            if (t < sailPart)
            {
                // Seno: ja vem andando e vai perdendo velocidade aos poucos
                float sail = Mathf.Sin(t / sailPart * Mathf.PI * 0.5f);
                return Vector3.Lerp(boatStart.position, pastDock, sail);
            }

            float settle = Mathf.SmoothStep(0f, 1f, (t - sailPart) / (1f - sailPart));
            return Vector3.Lerp(pastDock, boatDock.position, settle);
        }

        private Vector3 BoatFocus()
        {
            Vector3 center = boatRenderer.bounds.center;
            return new Vector3(center.x, center.y, homePosition.z);
        }

        // Mantem a visao dentro do mapa
        private void SetCamera(Vector3 position, float size)
        {
            float halfHeight = size;
            float halfWidth = size * targetCamera.aspect;

            position.x = Mathf.Clamp(position.x, cameraLimits.xMin + halfWidth, cameraLimits.xMax - halfWidth);
            position.y = Mathf.Clamp(position.y, cameraLimits.yMin + halfHeight, cameraLimits.yMax - halfHeight);

            targetCamera.transform.position = position;
            targetCamera.orthographicSize = size;
        }

        // Acabou (ou pulou): volta a camera e, no host, comeca a partida pros dois
        private void Finish()
        {
            EndView();

            if (PhotonNetwork.IsMasterClient)
                photonView.RPC(nameof(RpcStartMatch), RpcTarget.All);
        }

        private void EndView()
        {
            if (!isPlaying) return;
            isPlaying = false;

            boat.position = boatDock.position;
            targetCamera.transform.position = homePosition;
            pixelPerfect.enabled = true;
        }

        // O host terminou: quem ainda estava vendo a intro pula pro jogo
        [PunRPC]
        private void RpcStartMatch()
        {
            EndView();

            if (GameManager.Instance.State == GameState.Preparing)
                GameManager.Instance.SetState(GameState.Running);
        }
    }
}
