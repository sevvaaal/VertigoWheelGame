using NUnit.Framework;
using UnityEngine;
using Vertigo.UI;

namespace Vertigo.Tests.EditMode
{
    public class SafeAreaFitterTests
    {
        #region Constants

        private const float TOLERANCE = 0.0001f;
        private static readonly Vector2Int SCREEN_SIZE = new Vector2Int(2400, 1080);

        #endregion

        #region Tests

        [Test]
        public void WholeScreenSafe_FillsTheScreen()
        {
            (Vector2 anchorMin, Vector2 anchorMax) = SafeAreaFitter.GetAnchors(new Rect(0f, 0f, 2400f, 1080f), SCREEN_SIZE);

            AssertClose(Vector2.zero, anchorMin);
            AssertClose(Vector2.one, anchorMax);
        }

        // A camera hole on the left in landscape: the panels move right by its width.
        [Test]
        public void CameraHoleOnTheLeft_MovesTheLeftEdgeIn()
        {
            (Vector2 anchorMin, Vector2 anchorMax) = SafeAreaFitter.GetAnchors(new Rect(120f, 0f, 2280f, 1080f), SCREEN_SIZE);

            AssertClose(new Vector2(0.05f, 0f), anchorMin);
            AssertClose(Vector2.one, anchorMax);
        }

        [Test]
        public void CameraHoleOnTheRight_MovesTheRightEdgeIn()
        {
            (Vector2 anchorMin, Vector2 anchorMax) = SafeAreaFitter.GetAnchors(new Rect(0f, 0f, 2280f, 1080f), SCREEN_SIZE);

            AssertClose(Vector2.zero, anchorMin);
            AssertClose(new Vector2(0.95f, 1f), anchorMax);
        }

        // Nothing to divide by, so the panels keep the whole screen.
        [Test]
        public void ZeroScreen_FillsTheScreen()
        {
            (Vector2 anchorMin, Vector2 anchorMax) = SafeAreaFitter.GetAnchors(Rect.zero, Vector2Int.zero);

            AssertClose(Vector2.zero, anchorMin);
            AssertClose(Vector2.one, anchorMax);
        }

        #endregion

        #region Private Methods

        private static void AssertClose(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, TOLERANCE, "x");
            Assert.AreEqual(expected.y, actual.y, TOLERANCE, "y");
        }

        #endregion
    }
}
