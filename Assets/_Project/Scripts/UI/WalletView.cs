using System.Collections.Generic;
using UnityEngine;
using Vertigo.Content;
using Vertigo.Core;
using Vertigo.Data;
using Vertigo.Economy;

namespace Vertigo.UI
{
    public class WalletView : MonoBehaviour
    {
        #region Serialized Fields

        [Tooltip("Only reward types of this category are listed; the wallet still keeps every other category.")]
        [SerializeField] private RewardCategorySO _shownCategory;

        [SerializeField] private Transform _rowContainer;
        [SerializeField] private RewardRowView _rowPrefab;

        #endregion

        #region Fields

        private readonly Dictionary<RewardTypeSO, RewardRowView> _rows = new Dictionary<RewardTypeSO, RewardRowView>();
        private RewardRowPool _rowPool;
        private IEventBus _eventBus;
        private IIconProvider _iconProvider;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            ReferenceValidator.Require(this, _shownCategory, nameof(_shownCategory));
            ReferenceValidator.Require(this, _rowContainer, nameof(_rowContainer));
            ReferenceValidator.Require(this, _rowPrefab, nameof(_rowPrefab));
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<WalletChangedEvent>(HandleWalletChanged);
            }
        }

        #endregion

        #region Public Methods

        public void Construct(IEventBus eventBus, IIconProvider iconProvider)
        {
            _iconProvider = iconProvider;
            // Created here rather than in Awake, so the pool exists before the first event even if the panel starts inactive.
            _rowPool = new RewardRowPool(_rowPrefab, _rowContainer);
            _eventBus = eventBus;
            _eventBus.Subscribe<WalletChangedEvent>(HandleWalletChanged);
        }

        #endregion

        #region Private Methods

        private void HandleWalletChanged(WalletChangedEvent walletChanged)
        {
            if (walletChanged.Type.Category != _shownCategory)
            {
                return;
            }

            if (!_rows.TryGetValue(walletChanged.Type, out RewardRowView row))
            {
                row = _rowPool.Get(_iconProvider.GetIcon(walletChanged.Type));
                _rows[walletChanged.Type] = row;
            }

            row.SetAmount(walletChanged.Total);
        }

        #endregion
    }
}
