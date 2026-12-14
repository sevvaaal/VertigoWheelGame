using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Vertigo.Core;
using Vertigo.Data;

namespace Vertigo.UI
{
    public class SliceView : MonoBehaviour
    {
        #region Serialized Fields

        [FormerlySerializedAs("iconImage")]
        [SerializeField] private Image _iconImage;

        [FormerlySerializedAs("amountText")]
        [SerializeField] private TMP_Text _amountText;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            ReferenceValidator.Require(this, _iconImage, nameof(_iconImage));
            ReferenceValidator.Require(this, _amountText, nameof(_amountText));
        }

        #endregion

        #region Public Methods

        public void Setup(SliceData slice, Sprite icon, int amount)
        {
            _iconImage.sprite = icon;
            _amountText.text = slice.IsBomb ? string.Empty : NumberFormatter.FormatMultiplier(amount);
        }

        #endregion
    }
}
