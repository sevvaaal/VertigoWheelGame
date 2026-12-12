using System;
using System.Collections;
using UnityEngine;
using Vertigo.Data;
using Vertigo.Gameplay;

namespace Vertigo.UI
{
    public class SpinResultPresenter : MonoBehaviour, ISpinResultPresenter
    {
        #region Fields

        private IWheelView _wheelView;
        private IRewardListView _rewardList;
        private IRewardFlyEffect _rewardFly;

        #endregion

        #region Public Methods

        public void Construct(IWheelView wheelView, IRewardListView rewardList, IRewardFlyEffect rewardFly)
        {
            _wheelView = wheelView ?? throw new ArgumentNullException(nameof(wheelView));
            _rewardList = rewardList ?? throw new ArgumentNullException(nameof(rewardList));
            _rewardFly = rewardFly ?? throw new ArgumentNullException(nameof(rewardFly));
        }

        // The winning slice flashes, then its icon flies into its row in the rewards panel.
        public IEnumerator PlayRewardCoroutine(int sliceIndex, RewardTypeSO rewardType)
        {
            Vector3 iconStart = _wheelView.GetSlicePosition(sliceIndex);
            yield return _wheelView.PlayWinEffectCoroutine(sliceIndex);

            Transform flyTarget = _rewardList.GetFlyTarget(rewardType);
            yield return _rewardFly.FlyCoroutine(rewardType.Icon, iconStart, flyTarget);
        }

        public IEnumerator PlayBombCoroutine()
        {
            yield return _wheelView.PlayBombShakeCoroutine();
        }

        #endregion
    }
}
