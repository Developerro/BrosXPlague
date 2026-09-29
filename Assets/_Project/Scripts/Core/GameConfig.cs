using UnityEngine;

namespace Plague.Core
{
    // Numeros do jogo, ajustaveis pelo Inspector
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Plague/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Movement")]
        public float playerSpeed = 4f;
        public float playerAcceleration = 30f;

        [Header("Cart")]
        public float cartSpeed = 3.5f;
        public float cartAcceleration = 3f; // baixo = demora pra pegar velocidade
        public float cartDeceleration = 1.5f; // baixo = desliza muito ao soltar

        [Header("Interaction")]
        public float interactionRadius = 0.8f;

        [Header("Patient Queue")]
        public int queueMaxCapacity = 6;
        public float firstSpawnDelay = 3f;
        public float patientSpawnInterval = 6f;
        public float patientMoveSpeed = 1.5f;
        [Range(0f, 1f)] public float infectionChance = 0.5f; // 0.5 = 50%

        [Header("Examination QTE")]
        public float needleSpeed = 220f; // graus/s
        public float targetArcSize = 45f; // graus

        [Header("Contamination")]
        public float maxContamination = 100f;
        public float infectedReachedCityPenalty = 15f;
        public float healthyQuarantinedPenalty = 5f;
        public float queueOverflowPenalty = 10f;
    }
}