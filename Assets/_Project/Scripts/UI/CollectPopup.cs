using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Vertigo.Content;
using Vertigo.Core;
using Vertigo.Data;
using Vertigo.Gameplay;

namespace Vertigo.UI
{
    public class CollectPopup : PopupView
    {
        #region Serialized Fields

        [FormerlySerializedAs("rowContainer")]
        [SerializeField] private Transform _rowContainer;

        [FormerlySerializedAs("rowPrefab")]
        [SerializeField] private RewardRowView _rowPrefab;

        #endregion

        #region Fields

        private readonly List<RewardRowView> _rows = new List<RewardRowView>();
        private RewardRowPool _rowPool;
        private IIconProvider _iconProvider;

        #endregion

        #region Unity Methods

        protected override void OnValidate()
        {
            base.OnValidate();
            ReferenceValidator.Require(this, _rowContainer, nameof(_rowContainer));
            ReferenceValidator.Require(this, _rowPrefab, nameof(_rowPrefab));
        }

        #endregion

        #region Public Methods

        public void Construct(IEventBus eventBus, IIconProvider iconProvider)
        {
            _iconProvider = iconProvider;
            Construct(eventBus);
        }

        #endregion

        #region Overrides

        protected override bool ShouldShow(GameState state)
        {
            return state == GameState.Collected;
        }

        protected override void Initialize()
        {
            _rowPool = new RewardRowPool(_rowPrefab, _rowContainer);
        }

        protected override void Subscribe()
        {
            base.Subscribe();
            EventBus.Subscribe<RewardsCollectedEvent>(HandleRewardsCollected);
        }

        protected override void Unsubscribe()
        {
            EventBus.Unsubscribe<RewardsCollectedEvent>(HandleRewardsCollected);
            base.Unsubscribe();
        }

        #endregion

        #region Private Methods

        // Arrives just before the state turns to Collected, so the rows are ready when the popup appears.
        private void HandleRewardsCollected(RewardsCollectedEvent rewardsCollected)
        {
            ClearRows();

            foreach (KeyValuePair<RewardTypeSO, int> reward in rewardsCollected.Rewards)
            {
                RewardRowView row = _rowPool.Get(_iconProvider.GetIcon(reward.Key));
                row.SetAmount(reward.Value);
                _rows.Add(row);
            }
        }

        private void ClearRows()
        {
            foreach (RewardRowView row in _rows)
            {
                _rowPool.Release(row);
            }

            _rows.Clear();
        }

        #endregion
    }
}
