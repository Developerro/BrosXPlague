using UnityEngine;

namespace Plague.Core
{
    // Numeros do jogo, ajustaveis pelo Inspector
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Plague/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Intro")]
        public float introBoatDuration = 7f; // barco navegando ate atracar, com close
        public float introZoomDuration = 1.5f; // camera afastando ate a visao do jogo
        public float introCloseUpSize = 4.5f; // zoom do close (orthographic size)
        public float introDockOvershoot = 0.3f; // tranco ao atracar: quanto passa do ponto (unidades), 0 = para seco
        public float boatBobAmplitude = 0.07f; // balanco do barco na agua (unidades)
        public float boatBobPeriod = 2.2f; // segundos pra subir e descer uma vez
        public float boatWakeMinSpeed = 0.3f; // abaixo disso nao solta esteira nem espuma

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
        public float patientMoveSpeed = 1.5f;
        [Range(0f, 1f)] public float infectionChance = 0.5f; // 0.5 = 50%

        [Header("Waiting Area")]
        public int waitingAreaCapacity = 4; // lugares sem o buff

        [Header("Panic")]
        public float panicCheckInterval = 10f; // de quanto em quanto tempo sorteia

        [Header("Containment")]
        public float attackRadius = 1.2f; // alcance do tapa
        public float attackCooldown = 0.6f; // espera entre um tapa e outro
        public float stunDuration = 6f; // tempo tonto

        [Header("Examination QTE")]
        public float needleSpeed = 220f; // graus/s
        public float targetArcSize = 55f; // graus
        public float perfectArcSize = 8f; // graus, no meio da faixa: acertar aqui completa o exame na hora
        public float qteSuccessHoldDuration = 0.45f; // painel aberto depois do ultimo acerto, pra ver o brilho
        public float qteGlowDuration = 0.4f; // brilho de cada bolinha acesa
        public int qteRequiredHits = 3; // acertos seguidos pra concluir
        public float qteSpeedUpPerHit = 0.3f; // 0.3 = +30% a cada acerto
        public float qteFailHoldDuration = 1.5f; // Examinador travado depois de errar

        [Header("Difficulty")]
        public int difficultyStartScore = 525; // comeca a subir (7 entregas)
        public int difficultyMaxScore = 2250; // chega no maximo (30 entregas)
        public float spawnIntervalStart = 12f;
        public float spawnIntervalEnd = 2.5f;
        public float fleeSpeedStart = 1.8f;
        public float fleeSpeedEnd = 3f; // um pouco mais lento que a carroca
        [Range(0f, 1f)] public float panicChanceStart = 0.05f;
        [Range(0f, 1f)] public float panicChanceEnd = 0.25f;
        public float qteMaxDifficultyBonus = 0.3f; // QTE ate +30% mais rapido

        [Header("Score")]
        public int maxLives = 5; // vidas no comeco
        public int livesCap = 5; // maximo de vidas que da pra ter
        public int pointsPerCorrectDelivery = 75;
        public int pointsPerBonusLife = 750; // a cada X pontos, +1 vida
        public int livesLostInfectedInCity = 2; // doente na Cidade
        public int livesLostHealthyInQuarantine = 1; // saudavel na Quarentena

        [Header("Shop")]
        public int shopIntervalScore = 750; // a escolha de buff abre a cada X pontos

        [Header("Buffs (valor por pilha)")]
        public float stableCartMultiplier = 2f; // Carroca firme: 2 = +100% de aceleracao por pilha
        public float examinerSpeedMultiplier = 1.3f; // Examinador veloz: 1.3 = +30% por pilha
        public int bonusQueueSlots = 2; // Fila maior
        public int bonusWaitingSpots = 2; // Espera maior
        public int extraMaxLives = 1; // Vida extra
        public int extraCartSeats = 1; // Duas pessoas na carroca
        public float runOverMinSpeed = 2f; // Carroca atropela: velocidade minima
        public float runOverRadius = 0.6f; // Carroca atropela: alcance a partir da carroca
        public float runOverCooldown = 0.5f; // Carroca atropela: espera entre um atropelo e outro

        [Header("Buffs (limite de pilhas)")]
        public int stableCartMaxStacks = 3;
        public int examinerSpeedMaxStacks = 3;
        public int biggerQueueMaxStacks = 3; // tambem para quando acabam os lugares da cena
        public int biggerWaitingMaxStacks = 3; // tambem para quando acabam os lugares da cena
        public int extraLifeMaxStacks = 3;
        public int doubleCartMaxStacks = 2;
    }
}