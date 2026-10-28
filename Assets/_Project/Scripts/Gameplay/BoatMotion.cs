using UnityEngine;
using Plague.Core;

namespace Plague.Gameplay
{
    // Barco vivo na agua: balanca sempre e solta esteira e espuma enquanto anda
    public class BoatMotion : MonoBehaviour
    {
        private const float PixelSize = 1f / 32f; // um pixel do jogo

        [SerializeField] private Transform visual; // filho com o sprite, e ele que balanca
        [SerializeField] private ParticleSystem wake; // esteira atras do casco
        [SerializeField] private ParticleSystem bowSpray; // espuma na proa

        private GameConfig config;
        private Vector3 lastPosition;

        private void Start()
        {
            config = GameManager.Instance.Config;
            lastPosition = transform.position;
            SetEmitting(false);
        }

        private void Update()
        {
            if (config == null) return;

            UpdateBob();
            UpdateParticles();
        }

        // Sobe e desce devagar, preso na grade de pixels pra nao borrar
        private void UpdateBob()
        {
            float wave = Mathf.Sin(Time.time * 2f * Mathf.PI / config.boatBobPeriod) * config.boatBobAmplitude;
            float snapped = Mathf.Round(wave / PixelSize) * PixelSize;
            visual.localPosition = new Vector3(0f, snapped, 0f);
        }

        // So solta espuma quando esta andando de verdade
        private void UpdateParticles()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float speed = (transform.position - lastPosition).magnitude / dt;
            lastPosition = transform.position;

            SetEmitting(speed > config.boatWakeMinSpeed);
        }

        private void SetEmitting(bool emitting)
        {
            SetEmission(wake, emitting);
            SetEmission(bowSpray, emitting);
        }

        private static void SetEmission(ParticleSystem system, bool enabled)
        {
            if (system == null) return;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = enabled;
        }
    }
}
