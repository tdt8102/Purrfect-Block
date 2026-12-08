namespace PB.Presentation
{
    public enum QualityTier { Low = 0, Medium = 1, High = 2 }

    /// <summary>Global presentation switches. Every squishy motion can be reduced or turned off (Low preset / Reduce Motion).</summary>
    public static class MotionSettings
    {
        public static QualityTier Tier = QualityTier.Medium;
        public static bool ReduceMotion;

        /// <summary>Amplitude multiplier for squash/stretch/bounce.</summary>
        public static float Intensity => ReduceMotion ? 0.3f : 1f;
        public static bool SecondaryMotion => Tier != QualityTier.Low && !ReduceMotion;
        public static bool Jiggle => Tier != QualityTier.Low && !ReduceMotion;
        public static bool IdleBreathing => true;
        public static bool IdleExtras => Tier != QualityTier.Low && !ReduceMotion;
        public static bool Shake => !ReduceMotion;
    }
}
