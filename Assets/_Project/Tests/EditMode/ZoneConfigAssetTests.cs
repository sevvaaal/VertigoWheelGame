using NUnit.Framework;
using UnityEditor;
using Vertigo.Data;

namespace Vertigo.Tests.EditMode
{
    // Checks the game's real data, so a wheel edited into breaking a rule fails the tests, not the player's game.
    public class ZoneConfigAssetTests
    {
        #region Constants

        private const string ZONE_CONFIG_PATH = "Assets/_Project/Data/ZoneConfig.asset";
        private const string REWARD_TYPE_FOLDER = "Assets/_Project/Data/Rewards";

        #endregion

        #region Tests

        // Covers reward types that no wheel uses yet, which the zone config's validation never reaches.
        [Test]
        public void ProjectRewardTypes_EachHasACategory()
        {
            string[] rewardTypeGuids = AssetDatabase.FindAssets($"t:{nameof(RewardTypeSO)}", new[] { REWARD_TYPE_FOLDER });
            Assert.IsNotEmpty(rewardTypeGuids, $"No reward types in {REWARD_TYPE_FOLDER}.");

            foreach (string rewardTypeGuid in rewardTypeGuids)
            {
                string rewardTypePath = AssetDatabase.GUIDToAssetPath(rewardTypeGuid);
                RewardTypeSO rewardType = AssetDatabase.LoadAssetAtPath<RewardTypeSO>(rewardTypePath);
                Assert.IsNotNull(rewardType.Category, $"{rewardTypePath} has no reward category.");
            }
        }

        [Test]
        public void ProjectZoneConfig_HasNoValidationErrors()
        {
            ZoneConfigSO config = AssetDatabase.LoadAssetAtPath<ZoneConfigSO>(ZONE_CONFIG_PATH);

            Assert.IsNotNull(config, $"No zone config at {ZONE_CONFIG_PATH}.");
            CollectionAssert.IsEmpty(config.GetValidationErrors());
        }

        [Test]
        public void ProjectZoneConfig_NormalZonesGetBetterWheelsLater()
        {
            ZoneConfigSO config = AssetDatabase.LoadAssetAtPath<ZoneConfigSO>(ZONE_CONFIG_PATH);
            ZoneTypeSO normal = config.DefaultZoneType;

            Assert.AreNotEqual(normal.GetWheel(1), normal.GetWheel(10));
            Assert.AreNotEqual(normal.GetWheel(10), normal.GetWheel(20));
        }

        // The validation only checks that wheels match their zone type's bomb count; this pins the counts themselves.
        [Test]
        public void ProjectZoneConfig_OnlyNormalZonesHaveABomb()
        {
            ZoneConfigSO config = AssetDatabase.LoadAssetAtPath<ZoneConfigSO>(ZONE_CONFIG_PATH);

            Assert.AreEqual(1, config.DefaultZoneType.RequiredBombCount);
            foreach (ZoneTypeSO specialZoneType in config.SpecialZoneTypes)
            {
                Assert.AreEqual(0, specialZoneType.RequiredBombCount, $"{specialZoneType.name} must have no bomb.");
            }
        }

        // The case rule: the player may leave only on a safe or a super zone, never on a normal one.
        [Test]
        public void ProjectZoneConfig_OnlySafeAndSuperZonesAllowLeave()
        {
            ZoneConfigSO config = AssetDatabase.LoadAssetAtPath<ZoneConfigSO>(ZONE_CONFIG_PATH);

            Assert.IsFalse(config.DefaultZoneType.AllowsLeave, "Normal zones must not allow leaving.");
            foreach (ZoneTypeSO specialZoneType in config.SpecialZoneTypes)
            {
                Assert.IsTrue(specialZoneType.AllowsLeave, $"{specialZoneType.name} must allow leaving.");
            }
        }

        #endregion
    }
}
