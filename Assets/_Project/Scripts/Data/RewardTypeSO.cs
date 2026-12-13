using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;
using Vertigo.Core;

namespace Vertigo.Data
{
    [CreateAssetMenu(fileName = "RewardType", menuName = "Vertigo/Reward Type")]
    public class RewardTypeSO : ScriptableObject
    {
        #region Serialized Fields

        [FormerlySerializedAs("displayName")]
        [SerializeField] private string _displayName;

        [Tooltip("A sprite in the addressable reward icons atlas. Loaded by the icon provider before the game starts.")]
        [SerializeField] private AssetReferenceAtlasedSprite _icon = new AssetReferenceAtlasedSprite(string.Empty);

        [SerializeField] private RewardCategorySO _category;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            ReferenceValidator.Require(this, _category, nameof(_category));

            if (!HasIcon)
            {
                Debug.LogError($"{name}: no icon assigned.", this);
            }
        }

        #endregion

        #region Properties

        public string DisplayName
        {
            get { return _displayName; }
        }

        public AssetReferenceAtlasedSprite Icon
        {
            get { return _icon; }
        }

        public bool HasIcon
        {
            get { return _icon != null && _icon.RuntimeKeyIsValid(); }
        }

        public RewardCategorySO Category
        {
            get { return _category; }
        }

        #endregion
    }
}
