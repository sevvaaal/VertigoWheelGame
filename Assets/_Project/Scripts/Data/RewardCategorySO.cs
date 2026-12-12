using UnityEngine;

namespace Vertigo.Data
{
    // What kind of reward a type is (Currency, Item, ...). The wallet keeps each category apart and each wallet
    // panel lists one category, so a new category is a new asset, not a code change.
    [CreateAssetMenu(fileName = "RewardCategory", menuName = "Vertigo/Reward Category")]
    public class RewardCategorySO : ScriptableObject
    {
    }
}
