using UnityEngine;
using Plague.Core;

namespace Plague.Gameplay
{
    // Dificuldade pela pontuacao: igual nas duas maquinas, porque o placar e sincronizado
    public static class Difficulty
    {
        private static GameConfig Config => GameManager.Instance.Config;

        // 0 = comeco facil, 1 = maximo
        public static float Level
        {
            get
            {
                if (GameManager.Instance == null || MatchScore.Instance == null) return 0f;

                float t = Mathf.InverseLerp(Config.difficultyStartScore, Config.difficultyMaxScore, MatchScore.Instance.Score);

                // Ao quadrado: sobe devagar no comeco e aperta no final
                return t * t;
            }
        }

        public static float SpawnInterval => Mathf.Lerp(Config.spawnIntervalStart, Config.spawnIntervalEnd, Level);
        public static float FleeSpeed => Mathf.Lerp(Config.fleeSpeedStart, Config.fleeSpeedEnd, Level);
        public static float PanicChance => Mathf.Lerp(Config.panicChanceStart, Config.panicChanceEnd, Level);
        public static float QteSpeedMultiplier => 1f + Config.qteMaxDifficultyBonus * Level;
    }
}