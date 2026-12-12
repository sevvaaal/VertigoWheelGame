using System;
using System.Collections.Generic;
using Vertigo.Core;
using Vertigo.Data;

namespace Vertigo.Economy
{
    // Everything the player has taken home, across runs, kept apart by each reward type's category.
    public sealed class Wallet : IWallet
    {
        #region Constants

        private static readonly IReadOnlyDictionary<RewardTypeSO, int> NO_AMOUNTS = new Dictionary<RewardTypeSO, int>();

        #endregion

        #region Fields

        private readonly IEventBus _eventBus;
        private readonly Dictionary<RewardCategorySO, Dictionary<RewardTypeSO, int>> _amountsByCategory =
            new Dictionary<RewardCategorySO, Dictionary<RewardTypeSO, int>>();

        #endregion

        #region Constructor

        public Wallet(IEventBus eventBus)
        {
            if (eventBus == null)
            {
                throw new ArgumentNullException(nameof(eventBus));
            }

            _eventBus = eventBus;
        }

        #endregion

        #region Public Methods

        public int GetAmount(RewardTypeSO type)
        {
            if (!_amountsByCategory.TryGetValue(GetCategory(type), out Dictionary<RewardTypeSO, int> amounts))
            {
                return 0;
            }

            amounts.TryGetValue(type, out int amount);
            return amount;
        }

        public IReadOnlyDictionary<RewardTypeSO, int> GetAmounts(RewardCategorySO category)
        {
            if (!category)
            {
                throw new ArgumentNullException(nameof(category));
            }

            return _amountsByCategory.TryGetValue(category, out Dictionary<RewardTypeSO, int> amounts) ? amounts : NO_AMOUNTS;
        }

        public void Deposit(IReadOnlyDictionary<RewardTypeSO, int> rewards)
        {
            foreach (KeyValuePair<RewardTypeSO, int> reward in rewards)
            {
                if (reward.Value <= 0)
                {
                    continue;
                }

                Dictionary<RewardTypeSO, int> amounts = GetOrCreateAmounts(GetCategory(reward.Key));
                amounts.TryGetValue(reward.Key, out int current);
                amounts[reward.Key] = current + reward.Value;

                _eventBus.Publish(new WalletChangedEvent(reward.Key, amounts[reward.Key]));
            }
        }

        #endregion

        #region Private Methods

        private static RewardCategorySO GetCategory(RewardTypeSO type)
        {
            if (!type)
            {
                throw new ArgumentNullException(nameof(type));
            }

            if (!type.Category)
            {
                throw new ArgumentException($"Reward type {type.name} has no category.", nameof(type));
            }

            return type.Category;
        }

        private Dictionary<RewardTypeSO, int> GetOrCreateAmounts(RewardCategorySO category)
        {
            if (!_amountsByCategory.TryGetValue(category, out Dictionary<RewardTypeSO, int> amounts))
            {
                amounts = new Dictionary<RewardTypeSO, int>();
                _amountsByCategory[category] = amounts;
            }

            return amounts;
        }

        #endregion
    }
}
