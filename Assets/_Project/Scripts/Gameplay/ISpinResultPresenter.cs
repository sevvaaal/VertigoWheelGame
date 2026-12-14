using System.Collections;
using Vertigo.Data;

namespace Vertigo.Gameplay
{
    // Coroutines, because the game flow waits for each effect to finish.
    public interface ISpinResultPresenter
    {
        IEnumerator PlayRewardCoroutine(int sliceIndex, RewardTypeSO rewardType);

        IEnumerator PlayBombCoroutine();
    }
}
