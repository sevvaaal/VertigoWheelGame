using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Vertigo.Data;

namespace Vertigo.Tests.EditMode
{
    // Reward icons must reach the player only through Addressables: one copy, in the icon atlas's bundle.
    public class RewardIconAssetTests
    {
        #region Constants

        private const string REWARD_TYPE_FOLDER = "Assets/_Project/Data/Rewards";
        private const string ICON_FOLDER = "Assets/_Project/Addressables/RewardIcons";
        private const string ICON_ATLAS_PATH = "Assets/_Project/Addressables/RewardIconsAtlas.spriteatlasv2";
        private const string UI_ATLAS_PATH = "Assets/_Project/Art/UIAtlas.spriteatlasv2";

        #endregion

        #region Tests

        [Test]
        public void IconAtlas_IsAddressable()
        {
            Assert.IsNotNull(AddressableAssetSettingsDefaultObject.Settings, "The project has no Addressables settings.");

            string atlasGuid = AssetDatabase.AssetPathToGUID(ICON_ATLAS_PATH);
            Assert.IsNotEmpty(atlasGuid, $"No atlas at {ICON_ATLAS_PATH}.");
            Assert.IsNotNull(AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(atlasGuid),
                $"{ICON_ATLAS_PATH} is not addressable.");
        }

        [Test]
        public void ProjectRewardTypes_EachIconIsASpriteOfTheIconAtlas()
        {
            string atlasGuid = AssetDatabase.AssetPathToGUID(ICON_ATLAS_PATH);
            HashSet<string> iconSpriteNames = new HashSet<string>(LoadIconSprites().Select(GetName));

            foreach (RewardTypeSO rewardType in LoadProjectRewardTypes())
            {
                Assert.IsTrue(rewardType.HasIcon, $"{rewardType.name} has no icon.");
                Assert.AreEqual(atlasGuid, rewardType.Icon.AssetGUID, $"{rewardType.name}'s icon is not in the icon atlas.");
                Assert.IsTrue(iconSpriteNames.Contains(rewardType.Icon.SubObjectName),
                    $"{rewardType.name}'s icon, {rewardType.Icon.SubObjectName}, is not a sprite in {ICON_FOLDER}.");
            }
        }

        [Test]
        public void IconAtlas_PacksTheIconFolder_AndTheUIAtlasDoesNot()
        {
            string iconFolderGuid = AssetDatabase.AssetPathToGUID(ICON_FOLDER);

            CollectionAssert.Contains(GetPackableGuids(ICON_ATLAS_PATH), iconFolderGuid);
            foreach (string packablePath in GetPackableGuids(UI_ATLAS_PATH).Select(AssetDatabase.GUIDToAssetPath))
            {
                Assert.IsFalse(ICON_FOLDER.StartsWith(packablePath + "/") || packablePath.StartsWith(ICON_FOLDER),
                    $"{UI_ATLAS_PATH} also packs the reward icons through {packablePath}, so they would ship twice.");
            }
        }

        [Test]
        public void BuildScenes_DoNotReferenceRewardIcons()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes.Where(IsEnabled).ToArray();
            Assert.IsNotEmpty(scenes, "No scenes in the build settings.");

            foreach (EditorBuildSettingsScene scene in scenes)
            {
                string[] iconDependencies = AssetDatabase.GetDependencies(scene.path, true)
                    .Where(IsInIconFolder)
                    .ToArray();

                CollectionAssert.IsEmpty(iconDependencies,
                    $"{scene.path} references reward icons directly, so they would ship in the player as well as in the bundle.");
            }
        }

        #endregion

        #region Private Methods

        private static IEnumerable<RewardTypeSO> LoadProjectRewardTypes()
        {
            string[] rewardTypeGuids = AssetDatabase.FindAssets($"t:{nameof(RewardTypeSO)}", new[] { REWARD_TYPE_FOLDER });
            Assert.IsNotEmpty(rewardTypeGuids, $"No reward types in {REWARD_TYPE_FOLDER}.");

            return rewardTypeGuids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<RewardTypeSO>);
        }

        private static IEnumerable<Sprite> LoadIconSprites()
        {
            return AssetDatabase.FindAssets("t:Sprite", new[] { ICON_FOLDER })
                .Select(AssetDatabase.GUIDToAssetPath)
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath)
                .OfType<Sprite>();
        }

        private static string[] GetPackableGuids(string atlasPath)
        {
            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            Assert.IsNotNull(atlas, $"No sprite atlas at {atlasPath}.");

            return atlas.GetPackables()
                .Select(AssetDatabase.GetAssetPath)
                .Select(AssetDatabase.AssetPathToGUID)
                .ToArray();
        }

        private static string GetName(Sprite sprite)
        {
            return sprite.name;
        }

        private static bool IsEnabled(EditorBuildSettingsScene scene)
        {
            return scene.enabled;
        }

        private static bool IsInIconFolder(string assetPath)
        {
            return assetPath.StartsWith(ICON_FOLDER + "/");
        }

        #endregion
    }
}
