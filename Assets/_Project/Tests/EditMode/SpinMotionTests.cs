using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vertigo.UI;

namespace Vertigo.Tests.EditMode
{
    public class SpinMotionTests
    {
        #region Constants

        private const int SLICE_COUNT = 8;
        private const int FULL_TURNS = 3;
        private const float FULL_TURN_DEGREES = 360f;
        private const float TOLERANCE = 0.001f;
        private const string GAME_SCENE_PATH = "Assets/_Project/Scenes/GameScene.unity";

        #endregion

        #region Tests

        [TestCase(0f, 0)]
        [TestCase(0f, 5)]
        [TestCase(12f, 3)]
        [TestCase(225f, 5)]
        [TestCase(359.5f, 7)]
        [TestCase(-90f, 2)]
        public void GetSpinDelta_EndsWithTheSliceUnderThePointer(float fromAngle, int sliceIndex)
        {
            float delta = SpinMotion.GetSpinDelta(fromAngle, sliceIndex, SLICE_COUNT, FULL_TURNS);

            float sliceAngle = sliceIndex * FULL_TURN_DEGREES / SLICE_COUNT;
            Assert.AreEqual(0f, Mathf.DeltaAngle(fromAngle + delta, sliceAngle), TOLERANCE);
        }

        [TestCase(0f, 0)]
        [TestCase(12f, 3)]
        [TestCase(359.5f, 7)]
        public void GetSpinDelta_TurnsClockwise_TheFullTurnsPlusLessThanOneMore(float fromAngle, int sliceIndex)
        {
            float delta = SpinMotion.GetSpinDelta(fromAngle, sliceIndex, SLICE_COUNT, FULL_TURNS);

            Assert.LessOrEqual(delta, -FULL_TURNS * FULL_TURN_DEGREES);
            Assert.Greater(delta, -(FULL_TURNS + 1) * FULL_TURN_DEGREES);
        }

        [Test]
        public void GetMaxSlope_LinearCurve_IsOne()
        {
            Assert.AreEqual(1f, SpinMotion.GetMaxSlope(AnimationCurve.Linear(0f, 0f, 1f, 1f)), 0.01f);
        }

        [Test]
        public void GetMaxSlope_EaseInOutCurve_IsOneAndAHalf()
        {
            Assert.AreEqual(1.5f, SpinMotion.GetMaxSlope(AnimationCurve.EaseInOut(0f, 0f, 1f, 1f)), 0.01f);
        }

        // The spin settings that the player actually sees, read from the scene.
        [Test]
        public void GameSceneWheelSpinner_PeakSpeed_StaysUnderTheStrobeLimit()
        {
            Scene scene = EditorSceneManager.OpenScene(GAME_SCENE_PATH, OpenSceneMode.Additive);
            try
            {
                WheelSpinner spinner = FindWheelSpinner(scene);

                Assert.IsNotNull(spinner, $"No WheelSpinner in {GAME_SCENE_PATH}.");
                Assert.LessOrEqual(spinner.PeakDegreesPerSecond, WheelSpinner.MAX_PEAK_DEGREES_PER_SECOND);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        #endregion

        #region Helpers

        private static WheelSpinner FindWheelSpinner(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                WheelSpinner spinner = root.GetComponentInChildren<WheelSpinner>(true);
                if (spinner)
                {
                    return spinner;
                }
            }

            return null;
        }

        #endregion
    }
}
