using UnityEngine;
using Vertigo.Data;

namespace Vertigo.Content
{
    public interface IIconProvider
    {
        Sprite GetIcon(RewardTypeSO rewardType);
    }
}
