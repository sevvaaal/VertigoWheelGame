using System;
using System.Collections;
using UnityEngine;
using Vertigo.Content;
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
        private IIconProvider _iconProvider;

        #endregion

        #region Public Methods

        public void Construct(IWheelView wheelView, IRewardListView rewardList, IRewardFlyEffect rewardFly,
            IIconProvider iconProvider)
        {
            _iconProvider = iconProvider ?? throw new ArgumentNullException(nameof(iconProvider));
            _wheelView = wheelView ?? throw new ArgumentNullException(nameof(wheelView));
            _rewardList = rewardList ?? throw new ArgumentNullException(nameof(rewardList));
            _rewardFly = rewardFly ?? throw new ArgumentNullException(nameof(rewardFly));
        }

        public IEnumerator PlayRewardCoroutine(int sliceIndex, RewardTypeSO rewardType)
        {
            Vector3 iconStart = _wheelView.GetSlicePosition(sliceIndex);
            yield return _wheelView.PlayWinEffectCoroutine(sliceIndex);

            Transform flyTarget = _rewardList.GetFlyTarget(rewardType);
            yield return _rewardFly.FlyCoroutine(_iconProvider.GetIcon(rewardType), iconStart, flyTarget);
        }

        public IEnumerator PlayBombCoroutine()
        {
            yield return _wheelView.PlayBombShakeCoroutine();
        }

        #endregion
    }
}
