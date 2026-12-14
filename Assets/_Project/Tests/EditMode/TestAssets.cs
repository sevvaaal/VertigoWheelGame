using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Vertigo.Data;

namespace Vertigo.Tests.EditMode
{
    // Builds data assets in memory for tests, filling their private fields the same way the Inspector does.
    public sealed class TestAssets
    {
        #region Fields

        private readonly List<Object> _created = new List<Object>();
        private RewardCategorySO _defaultCategory;

        #endregion

        #region Public Methods

        public RewardCategorySO CreateRewardCategory()
        {
            return Track(ScriptableObject.CreateInstance<RewardCategorySO>());
        }

        // For tests that do not care about the category: every type gets the same one, so it is valid.
        public RewardTypeSO CreateRewardType()
        {
            if (!_defaultCategory)
            {
                _defaultCategory = CreateRewardCategory();
            }

            return CreateRewardType(_defaultCategory);
        }

        // Null leaves the type without a category, which is invalid.
        public RewardTypeSO CreateRewardType(RewardCategorySO category)
        {
            return CreateRewardType(category, true);
        }

        // The icon is a made-up address: valid for the data checks, but nothing can load it.
        public RewardTypeSO CreateRewardType(RewardCategorySO category, bool hasIcon)
        {
            RewardTypeSO rewardType = Track(ScriptableObject.CreateInstance<RewardTypeSO>());

            SerializedObject serialized = new SerializedObject(rewardType);
            serialized.FindProperty("_category").objectReferenceValue = category;
            serialized.FindProperty("_icon.m_AssetGUID").stringValue = hasIcon ? System.Guid.NewGuid().ToString("N") : string.Empty;
            serialized.FindProperty("_icon.m_SubObjectName").stringValue = hasIcon ? "Icon" : string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return rewardType;
        }

        public WheelSO CreateWheel(int rewardCount, params int[] bombSlots)
        {
            return CreateWheel(CreateRewardType(), rewardCount, bombSlots);
        }

        public WheelSO CreateWheel(RewardTypeSO rewardType, int rewardCount, params int[] bombSlots)
        {
            WheelSO wheel = Track(ScriptableObject.CreateInstance<WheelSO>());

            SerializedObject serialized = new SerializedObject(wheel);
            SerializedProperty rewards = serialized.FindProperty("_rewards");
            rewards.arraySize = rewardCount;
            for (int rewardIndex = 0; rewardIndex < rewardCount; rewardIndex++)
            {
                SerializedProperty reward = rewards.GetArrayElementAtIndex(rewardIndex);
                reward.FindPropertyRelative("_type").objectReferenceValue = rewardType;
                reward.FindPropertyRelative("_amount").intValue = 1;
            }

            SerializedProperty slots = serialized.FindProperty("_bombSlots");
            slots.arraySize = bombSlots.Length;
            for (int slotIndex = 0; slotIndex < bombSlots.Length; slotIndex++)
            {
                slots.GetArrayElementAtIndex(slotIndex).intValue = bombSlots[slotIndex];
            }

            // The art is made up too, so it has a hole for every slice.
            serialized.FindProperty("_holeCount").intValue = Mathf.Max(1, rewardCount + bombSlots.Length);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return wheel;
        }

        // tiers: pairs of (from zone, wheel), e.g. (1, bronze), (10, betterBronze).
        public ZoneTypeSO CreateZoneType(int interval, int requiredBombCount, params (int FromZone, WheelSO Wheel)[] tiers)
        {
            ZoneTypeSO zoneType = Track(ScriptableObject.CreateInstance<ZoneTypeSO>());

            SerializedObject serialized = new SerializedObject(zoneType);
            serialized.FindProperty("_interval").intValue = interval;
            serialized.FindProperty("_requiredBombCount").intValue = requiredBombCount;

            SerializedProperty wheelTiers = serialized.FindProperty("_wheelTiers");
            wheelTiers.arraySize = tiers.Length;
            for (int tierIndex = 0; tierIndex < tiers.Length; tierIndex++)
            {
                SerializedProperty tier = wheelTiers.GetArrayElementAtIndex(tierIndex);
                tier.FindPropertyRelative("_fromZone").intValue = tiers[tierIndex].FromZone;
                tier.FindPropertyRelative("_wheel").objectReferenceValue = tiers[tierIndex].Wheel;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return zoneType;
        }

        // Only the leave rule is set, for tests that care about nothing else of the zone type.
        public ZoneTypeSO CreateZoneType(bool allowsLeave)
        {
            ZoneTypeSO zoneType = Track(ScriptableObject.CreateInstance<ZoneTypeSO>());

            SerializedObject serialized = new SerializedObject(zoneType);
            serialized.FindProperty("_allowsLeave").boolValue = allowsLeave;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return zoneType;
        }

        public void DestroyAll()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
            _defaultCategory = null;
        }

        #endregion

        #region Private Methods

        private T Track<T>(T asset) where T : Object
        {
            // Some test assets are invalid on purpose, so their OnValidate errors are expected, not failures.
            // Set here because the test framework resets it at the start of every test, after SetUp.
            LogAssert.ignoreFailingMessages = true;
            _created.Add(asset);
            return asset;
        }

        #endregion
    }
}
