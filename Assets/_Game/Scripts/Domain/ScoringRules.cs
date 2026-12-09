using System;

namespace PB.Domain
{
    /// <summary>Immutable scoring/combo numbers. Built from the ScoringConfig ScriptableObject (Infrastructure); Domain never sees the SO.</summary>
    public sealed class ScoringRules
    {
        public readonly int PointsPerCell;
        public readonly int[] LineScores;           // index = line count - 1; counts above the length use the last entry
        public readonly int ComboGraceMoves;
        public readonly float[] ComboMultipliers;   // index = ComboCount (clamped)
        public readonly int PerfectClearBonus;

        public ScoringRules(int pointsPerCell, int[] lineScores, int comboGraceMoves, float[] comboMultipliers, int perfectClearBonus)
        {
            if (lineScores == null || lineScores.Length == 0) throw new ArgumentException("LineScores empty");
            if (comboMultipliers == null || comboMultipliers.Length == 0) throw new ArgumentException("ComboMultipliers empty");
            PointsPerCell = pointsPerCell;
            LineScores = (int[])lineScores.Clone();
            ComboGraceMoves = comboGraceMoves;
            ComboMultipliers = (float[])comboMultipliers.Clone();
            PerfectClearBonus = perfectClearBonus;
        }

        /// <summary>GDD §4 starting values.</summary>
        public static ScoringRules Default() => new ScoringRules(1, new[] { 10, 30, 60, 100, 150, 210 }, 2, new[] { 1f, 1f, 1.25f, 1.5f, 1.75f, 2f }, 500);

        public int LineScore(int lines) => lines <= 0 ? 0 : LineScores[Math.Min(lines, LineScores.Length) - 1];
        public float Multiplier(int comboCount) => ComboMultipliers[Math.Max(0, Math.Min(comboCount, ComboMultipliers.Length - 1))];
    }
}
