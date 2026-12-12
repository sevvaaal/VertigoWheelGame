using UnityEngine;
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

        [FormerlySerializedAs("icon")]
        [SerializeField] private Sprite _icon;

        [SerializeField] private RewardCategorySO _category;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            ReferenceValidator.Require(this, _category, nameof(_category));
        }

        #endregion

        #region Properties

        public string DisplayName
        {
            get { return _displayName; }
        }

        public Sprite Icon
        {
            get { return _icon; }
        }

        public RewardCategorySO Category
        {
            get { return _category; }
        }

        #endregion
    }
}
