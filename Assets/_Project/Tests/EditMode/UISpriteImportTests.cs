using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vertigo.Tests.EditMode
{
    public class UISpriteImportTests
    {
        #region Constants

        private static readonly string[] SPRITE_FOLDERS = { "Assets/_Project/Art", "Assets/_Project/Addressables/RewardIcons" };

        #endregion

        #region Tests

        // A UI Image draws a sprite's whole rectangle, but an atlas packs a tight sprite by its outline,
        // so neighbours land in its transparent corners and show up on screen. Only visible in a build.
        [Test]
        public void UISprites_UseFullRectMeshes()
        {
            string[] texturePaths = AssetDatabase.FindAssets("t:Texture2D", SPRITE_FOLDERS)
                .Select(AssetDatabase.GUIDToAssetPath)
                .ToArray();
            Assert.IsNotEmpty(texturePaths, "No UI textures found.");

            foreach (string texturePath in texturePaths)
            {
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);

                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, $"{texturePath} uses a tight sprite mesh.");
            }
        }

        #endregion
    }
}
