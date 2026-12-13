using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Vertigo.Content;
using Vertigo.Data;
using Vertigo.UI;

namespace Vertigo.Tests.EditMode
{
    // The presenter only orders the effects; fake views record what was played, with what, and when.
    public class SpinResultPresenterTests
    {
        #region Types

        private sealed class FakeWheelView : IWheelView
        {
            public readonly List<string> Played = new List<string>();
            public Vector3 SlicePosition = new Vector3(10f, 20f, 0f);

            public Vector3 GetSlicePosition(int sliceIndex)
            {
                return SlicePosition;
            }

            public IEnumerator PlayWinEffectCoroutine(int sliceIndex)
            {
                Played.Add($"win {sliceIndex}");
                yield return null;
            }

            public IEnumerator PlayBombShakeCoroutine()
            {
                Played.Add("bomb");
                yield return null;
            }
        }

        private sealed class FakeRewardListView : IRewardListView
        {
            public Transform Target;

            public Transform GetFlyTarget(RewardTypeSO type)
            {
                return Target;
            }
        }

        private sealed class FakeIconProvider : IIconProvider
        {
            public readonly Sprite Icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.zero);
            public RewardTypeSO RequestedType;

            public Sprite GetIcon(RewardTypeSO rewardType)
            {
                RequestedType = rewardType;
                return Icon;
            }
        }

        private sealed class FakeRewardFlyEffect : IRewardFlyEffect
        {
            public readonly List<string> Played;
            public Sprite Icon;
            public Vector3 From;
            public Transform Target;

            public FakeRewardFlyEffect(List<string> played)
            {
                Played = played;
            }

            public IEnumerator FlyCoroutine(Sprite icon, Vector3 fromWorldPosition, Transform target)
            {
                Played.Add("fly");
                Icon = icon;
                From = fromWorldPosition;
                Target = target;
                yield return null;
            }
        }

        #endregion

        #region Constants

        private const int WINNING_SLICE = 3;

        #endregion

        #region Fields

        private TestAssets _assets;
        private GameObject _presenterObject;
        private GameObject _rowObject;
        private SpinResultPresenter _presenter;
        private FakeWheelView _wheelView;
        private FakeRewardListView _rewardList;
        private FakeRewardFlyEffect _rewardFly;
        private FakeIconProvider _iconProvider;

        #endregion

        #region Setup

        [SetUp]
        public void CreatePresenter()
        {
            _assets = new TestAssets();
            _rowObject = new GameObject("Row");
            _wheelView = new FakeWheelView();
            _rewardList = new FakeRewardListView { Target = _rowObject.transform };
            _rewardFly = new FakeRewardFlyEffect(_wheelView.Played);
            _iconProvider = new FakeIconProvider();

            _presenterObject = new GameObject("Presenter");
            _presenter = _presenterObject.AddComponent<SpinResultPresenter>();
            _presenter.Construct(_wheelView, _rewardList, _rewardFly, _iconProvider);
        }

        [TearDown]
        public void DestroyPresenter()
        {
            Object.DestroyImmediate(_presenterObject);
            Object.DestroyImmediate(_rowObject);
            Object.DestroyImmediate(_iconProvider.Icon);
            _assets.DestroyAll();
        }

        #endregion

        #region Tests

        [Test]
        public void PlayReward_FlashesTheSlice_ThenFliesItsIconFromThatSliceToItsRow()
        {
            RewardTypeSO rewardType = _assets.CreateRewardType();

            RunToEnd(_presenter.PlayRewardCoroutine(WINNING_SLICE, rewardType));

            CollectionAssert.AreEqual(new[] { $"win {WINNING_SLICE}", "fly" }, _wheelView.Played);
            Assert.AreEqual(rewardType, _iconProvider.RequestedType);
            Assert.AreEqual(_iconProvider.Icon, _rewardFly.Icon);
            Assert.AreEqual(_wheelView.SlicePosition, _rewardFly.From);
            Assert.AreEqual(_rowObject.transform, _rewardFly.Target);
        }

        [Test]
        public void PlayReward_DoesNotFlyBeforeTheFlashHasFinished()
        {
            IEnumerator presentation = _presenter.PlayRewardCoroutine(WINNING_SLICE, _assets.CreateRewardType());

            Assert.IsTrue(presentation.MoveNext());

            Assert.IsInstanceOf<IEnumerator>(presentation.Current, "The presenter should hand the flash over to be waited on.");
            CollectionAssert.DoesNotContain(_wheelView.Played, "fly");
        }

        [Test]
        public void PlayBomb_ShakesTheWheel_AndNothingFlies()
        {
            RunToEnd(_presenter.PlayBombCoroutine());

            CollectionAssert.AreEqual(new[] { "bomb" }, _wheelView.Played);
        }

        #endregion

        #region Helpers

        // Runs a coroutine the way Unity does, including the coroutines it waits on.
        private static void RunToEnd(IEnumerator coroutine)
        {
            while (coroutine.MoveNext())
            {
                if (coroutine.Current is IEnumerator awaited)
                {
                    RunToEnd(awaited);
                }
            }
        }

        #endregion
    }
}
