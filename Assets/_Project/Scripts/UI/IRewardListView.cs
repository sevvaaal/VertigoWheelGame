using UnityEngine;
using Vertigo.Data;

namespace Vertigo.UI
{
    public interface IRewardListView
    {
        Transform GetFlyTarget(RewardTypeSO type);
    }
}
