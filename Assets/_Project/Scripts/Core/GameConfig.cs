using UnityEngine;

namespace Plague.Core
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Plague/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Movement")]
        public float playerSpeed = 4f;
        public float playerAcceleration = 30f;

        [Header("Interaction")]
        public float interactionRadius = 0.8f;

        [Header("Patient Queue")]
        public int queueMaxCapacity = 6;
        public float firstSpawnDelay = 3f;
        public float patientSpawnInterval = 6f;
        public float patientMoveSpeed = 1.5f;
        [Range(0f, 1f)] public float infectionChance = 0.5f;

        [Header("Examination - duration in seconds")]
        public float lanternDuration = 1f;
        public float thermometerDuration = 2f;
        public float bloodlettingDuration = 3f;

        [Header("Contamination")]
        public float maxContamination = 100f;
        public float infectedReachedCityPenalty = 15f;
        public float healthyQuarantinedPenalty = 5f;
        public float queueOverflowPenalty = 10f;
    }
}