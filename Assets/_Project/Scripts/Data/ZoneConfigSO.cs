using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Vertigo.Data
{
    [CreateAssetMenu(fileName = "ZoneConfig", menuName = "Vertigo/Zone Config")]
    public class ZoneConfigSO : ScriptableObject
    {
        #region Serialized Fields

        [Tooltip("Checked from top to bottom: the first type whose interval divides the zone wins. " +
                 "Super is above Safe, so zone 30 is a super zone even though it is also divisible by 5.")]
        [SerializeField] private List<ZoneTypeSO> _specialZoneTypes = new List<ZoneTypeSO>();

        [Tooltip("Used for every zone no special type claims.")]
        [SerializeField] private ZoneTypeSO _defaultZoneType;

        [FormerlySerializedAs("rewardGrowthPerZone")]
        [Range(0f, 1f)]
        [SerializeField] private float _rewardGrowthPerZone = 0.1f;

        #endregion

        #region Properties

        public IReadOnlyList<ZoneTypeSO> SpecialZoneTypes
        {
            get { return _specialZoneTypes; }
        }

        public ZoneTypeSO DefaultZoneType
        {
            get { return _defaultZoneType; }
        }

        public float RewardGrowthPerZone
        {
            get { return _rewardGrowthPerZone; }
        }

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            foreach (string error in GetValidationErrors())
            {
                Debug.LogError($"{name}: {error}", this);
            }
        }

        #endregion

        #region Public Methods

        // Only meaningful once GetValidationErrors is empty: it assumes every tier has a wheel and every reward a type.
        public HashSet<RewardTypeSO> GetRewardTypes()
        {
            HashSet<RewardTypeSO> rewardTypes = new HashSet<RewardTypeSO>();
            AddRewardTypes(_defaultZoneType, rewardTypes);

            foreach (ZoneTypeSO zoneType in _specialZoneTypes)
            {
                AddRewardTypes(zoneType, rewardTypes);
            }

            return rewardTypes;
        }

        public List<string> GetValidationErrors()
        {
            List<string> errors = new List<string>();

            if (!_defaultZoneType)
            {
                errors.Add("no default zone type.");
            }
            else
            {
                foreach (string error in _defaultZoneType.GetValidationErrors())
                {
                    errors.Add($"{_defaultZoneType.name}: {error}");
                }
            }

            for (int typeIndex = 0; typeIndex < _specialZoneTypes.Count; typeIndex++)
            {
                if (!_specialZoneTypes[typeIndex])
                {
                    errors.Add($"special zone type {typeIndex} is empty.");
                    continue;
                }

                foreach (string error in _specialZoneTypes[typeIndex].GetValidationErrors())
                {
                    errors.Add($"{_specialZoneTypes[typeIndex].name}: {error}");
                }
            }

            return errors;
        }

        #endregion

        #region Private Methods

        private static void AddRewardTypes(ZoneTypeSO zoneType, HashSet<RewardTypeSO> rewardTypes)
        {
            foreach (WheelTier tier in zoneType.WheelTiers)
            {
                foreach (SliceData slice in tier.Wheel.Slices)
                {
                    if (!slice.IsBomb)
                    {
                        rewardTypes.Add(slice.Reward.Type);
                    }
                }
            }
        }

        #endregion
    }
}
