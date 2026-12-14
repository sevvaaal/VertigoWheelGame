using System.Collections.Generic;
using Vertigo.Data;

namespace Vertigo.Economy
{
    public interface IWallet
    {
        int GetAmount(RewardTypeSO type);

        IReadOnlyDictionary<RewardTypeSO, int> GetAmounts(RewardCategorySO category);

        void Deposit(IReadOnlyDictionary<RewardTypeSO, int> rewards);
    }
}
