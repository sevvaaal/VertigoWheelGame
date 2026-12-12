using UnityEngine;

namespace Vertigo.UI
{
    // The math behind the wheel's spin, kept apart from the tweens so it can be tested.
    public static class SpinMotion
    {
        #region Constants

        private const float FULL_TURN_DEGREES = 360f;
        private const int SLOPE_SAMPLES = 500;

        #endregion

        #region Public Methods

        // Degrees to turn (negative is clockwise) so the slice ends under the pointer after the given full turns.
        public static float GetSpinDelta(float fromAngle, int sliceIndex, int sliceCount, int fullTurns)
        {
            float targetAngle = sliceIndex * FULL_TURN_DEGREES / sliceCount;
            float remainder = Mathf.Repeat(fromAngle - targetAngle, FULL_TURN_DEGREES);
            return -(fullTurns * FULL_TURN_DEGREES + remainder);
        }

        // The steepest part of a 0-to-1 ease curve: 1 is linear, OutCubic starts at 3.
        public static float GetMaxSlope(AnimationCurve curve)
        {
            float maxSlope = 0f;
            float previous = curve.Evaluate(0f);
            for (int sample = 1; sample <= SLOPE_SAMPLES; sample++)
            {
                float current = curve.Evaluate((float)sample / SLOPE_SAMPLES);
                maxSlope = Mathf.Max(maxSlope, (current - previous) * SLOPE_SAMPLES);
                previous = current;
            }

            return maxSlope;
        }

        // The highest speed a tween reaches when it eases over these degrees with this curve.
        public static float GetPeakDegreesPerSecond(AnimationCurve curve, float degrees, float duration)
        {
            return GetMaxSlope(curve) * Mathf.Abs(degrees) / duration;
        }

        #endregion
    }
}
