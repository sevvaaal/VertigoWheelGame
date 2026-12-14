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
            _iconProvider = Require(iconProvider, nameof(iconProvider));
            _wheelView = Require(wheelView, nameof(wheelView));
            _rewardList = Require(rewardList, nameof(rewardList));
            _rewardFly = Require(rewardFly, nameof(rewardFly));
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

        #region Private Methods

        // The views are MonoBehaviours behind interfaces, and C# does not see a destroyed one as null, so Unity is asked too.
        private static T Require<T>(T dependency, string parameterName) where T : class
        {
            if (dependency == null || (dependency is UnityEngine.Object unityObject && !unityObject))
            {
                throw new ArgumentNullException(parameterName);
            }

            return dependency;
        }

        #endregion
    }
}
