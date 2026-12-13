#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Vertigo.Content;
using Vertigo.Data;

namespace Vertigo.Tests.PlayMode
{
    // Loads through the real Addressables settings. In the editor that reads the project's assets;
    // the APK reads the built bundle, which is checked on a device.
    public class AddressableIconProviderTests
    {
        #region Constants

        private const string ZONE_CONFIG_PATH = "Assets/_Project/Data/ZoneConfig.asset";

        #endregion

        #region Fields

        private AddressableIconProvider _provider;
        private RewardTypeSO _unloadableType;
        private RewardCategorySO _category;

        #endregion

        #region Setup

        [SetUp]
        public void CreateProvider()
        {
            _provider = new AddressableIconProvider();
        }

        [TearDown]
        public void DisposeProvider()
        {
            _provider.Dispose();

            if (_unloadableType)
            {
                UnityEngine.Object.Destroy(_unloadableType);
                UnityEngine.Object.Destroy(_category);
            }
        }

        #endregion

        #region Tests

        [UnityTest]
        public IEnumerator Load_ProjectZoneConfig_GivesEveryRewardTypeItsIcon()
        {
            ZoneConfigSO zoneConfig = AssetDatabase.LoadAssetAtPath<ZoneConfigSO>(ZONE_CONFIG_PATH);
            Assert.IsNotNull(zoneConfig, $"No zone config at {ZONE_CONFIG_PATH}.");

            yield return _provider.LoadCoroutine(zoneConfig.GetRewardTypes());

            Assert.IsFalse(_provider.HasFailed);
            foreach (RewardTypeSO rewardType in zoneConfig.GetRewardTypes())
            {
                Sprite icon = _provider.GetIcon(rewardType);
                Assert.IsNotNull(icon, $"{rewardType.name} has no icon.");
                StringAssert.StartsWith(rewardType.Icon.SubObjectName, icon.name);
            }
        }

        [UnityTest]
        public IEnumerator Load_IconThatIsNotAddressable_Fails()
        {
            _unloadableType = ScriptableObject.CreateInstance<RewardTypeSO>();
            _unloadableType.name = "Unloadable";
            _category = ScriptableObject.CreateInstance<RewardCategorySO>();
            SerializedObject serialized = new SerializedObject(_unloadableType);
            serialized.FindProperty("_category").objectReferenceValue = _category;
            serialized.FindProperty("_icon.m_AssetGUID").stringValue = Guid.NewGuid().ToString("N");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Addressables logs the unknown key itself, in more than one message; this test only checks that the provider notices.
            LogAssert.ignoreFailingMessages = true;
            yield return _provider.LoadCoroutine(new[] { _unloadableType });

            Assert.IsTrue(_provider.HasFailed);
            Assert.Throws<InvalidOperationException>(GetUnloadableIcon);
        }

        #endregion

        #region Private Methods

        private void GetUnloadableIcon()
        {
            _provider.GetIcon(_unloadableType);
        }

        #endregion
    }
}
#endif
