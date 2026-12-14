using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vertigo.Data;

namespace Vertigo.Tests.EditMode
{
    public class WheelSpriteTests
    {
        #region Constants

        private const byte OPAQUE_ALPHA = 200;
        private const int DARK_CHANNEL_SUM = 40;
        private const float MAX_OFFSET_PIXELS = 1f;

        #endregion

        #region Tests

        // The wheel turns around the middle of its sprite. If the art is off that middle,
        // the whole wheel wobbles while it spins and the icons sit off their holes.
        [Test]
        public void WheelBaseSprites_AreCentredOnTheirHoles()
        {
            WheelSO[] wheels = AssetDatabase.FindAssets("t:WheelSO")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<WheelSO>)
                .ToArray();
            Assert.IsNotEmpty(wheels, "No wheels found.");

            foreach (WheelSO wheel in wheels)
            {
                Sprite sprite = wheel.BaseSprite;
                Assert.IsNotNull(sprite, $"{wheel.name} has no base sprite.");

                Vector2 holesCentre = FindHolesCentre(AssetDatabase.GetAssetPath(sprite));
                Vector2 offset = sprite.rect.center - holesCentre;

                Assert.LessOrEqual(Mathf.Abs(offset.x), MAX_OFFSET_PIXELS, $"{sprite.name} is {offset.x:0.0} px off the wheel's centre horizontally.");
                Assert.LessOrEqual(Mathf.Abs(offset.y), MAX_OFFSET_PIXELS, $"{sprite.name} is {offset.y:0.0} px off the wheel's centre vertically.");
            }
        }

        #endregion

        #region Private Methods

        // The holes are the only dark, opaque pixels on a wheel, spread evenly around its centre.
        private static Vector2 FindHolesCentre(string texturePath)
        {
            Texture2D texture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(texturePath)), $"Could not read {texturePath}.");

                Color32[] pixels = texture.GetPixels32();
                int width = texture.width;
                Vector2 sum = Vector2.zero;
                int count = 0;

                for (int index = 0; index < pixels.Length; index++)
                {
                    Color32 pixel = pixels[index];
                    if (pixel.a > OPAQUE_ALPHA && pixel.r + pixel.g + pixel.b < DARK_CHANNEL_SUM)
                    {
                        sum += new Vector2(index % width + 0.5f, index / width + 0.5f);
                        count++;
                    }
                }

                Assert.Greater(count, 0, $"{texturePath} has no holes to measure.");
                return sum / count;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        #endregion
    }
}
