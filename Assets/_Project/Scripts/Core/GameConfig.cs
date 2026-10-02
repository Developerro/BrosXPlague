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

        [Header("Flee")]
        public float fleeSpeed = 3f; // um pouco mais lento que a carroca

        [Header("Containment")]
        public float attackRadius = 1.2f; // alcance do tapa
        public float attackCooldown = 0.6f; // espera entre um tapa e outro
        public float stunDuration = 6f; // tempo tonto

        [Header("Examination QTE")]
        public float needleSpeed = 220f; // graus/s
        public float targetArcSize = 45f; // graus
        public int qteRequiredHits = 3; // acertos seguidos pra concluir
        public float qteSpeedUpPerHit = 0.3f; // 0.3 = +30% a cada acerto
        public float qteFailHoldDuration = 2f; // Examinador travado depois de errar

        [Header("Score")]
        public int maxLives = 5; // vidas no comeco
        public int livesCap = 5; // maximo de vidas que da pra ter
        public int pointsPerCorrectDelivery = 75;
        public int pointsPerBonusLife = 750; // a cada X pontos, +1 vida
        public int livesLostInfectedInCity = 2; // doente na Cidade
        public int livesLostHealthyInQuarantine = 1; // saudavel na Quarentena
    }
}