using PB.Domain;
using UnityEngine;

namespace PB.Infrastructure
{
    /// <summary>Scoring and combo numbers (GDD §4). Designers edit this asset; Domain only ever sees the immutable ScoringRules built from it.</summary>
    [CreateAssetMenu(menuName = "PB/Scoring Config")]
    public sealed class ScoringConfig : ScriptableObject
    {
        public int PointsPerCell = 1;
        public int[] LineScores = { 10, 30, 60, 100, 150, 210 };
        [Min(0)] public int ComboGraceMoves = 2;
        public float[] ComboMultipliers = { 1f, 1f, 1.25f, 1.5f, 1.75f, 2f };
        public int PerfectClearBonus = 500;

        public ScoringRules ToRules() => new ScoringRules(PointsPerCell, LineScores, ComboGraceMoves, ComboMultipliers, PerfectClearBonus);
    }
}
