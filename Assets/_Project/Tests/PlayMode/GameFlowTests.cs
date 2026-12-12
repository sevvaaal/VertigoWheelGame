#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Vertigo.Core;
using Vertigo.Data;
using Vertigo.Economy;
using Vertigo.Gameplay;

namespace Vertigo.Tests.PlayMode
{
    // The game flow through the real GameController and the real ZoneConfig, wired the way GameBootstrapper wires them.
    // Only the spin pick, the wheel and the effects are faked, so a test chooses the slice and never waits for animations.
    // The config is loaded through the AssetDatabase, so these run in the editor's Play mode only.
    public class GameFlowTests
    {
        #region Fakes

        private sealed class FakeSpinResolver : ISpinResolver
        {
            public int NextSliceIndex { get; set; }

            public int PickSliceIndex(int sliceCount)
            {
                return NextSliceIndex;
            }
        }

        // Stops at once, or never, so a test can send input while the wheel is still turning.
        private sealed class FakeWheelSpinner : IWheelSpinner
        {
            private readonly IEventBus _eventBus;

            public FakeWheelSpinner(IEventBus eventBus)
            {
                _eventBus = eventBus;
            }

            public bool StopsInstantly { get; set; } = true;

            public int LastSliceIndex { get; private set; } = -1;

            public void SpinTo(int sliceIndex, int sliceCount)
            {
                LastSliceIndex = sliceIndex;
                if (StopsInstantly)
                {
                    _eventBus.Publish(new SpinFinishedEvent());
                }
            }
        }

        private sealed class InstantResultPresenter : ISpinResultPresenter
        {
            public IEnumerator PlayRewardCoroutine(int sliceIndex, RewardTypeSO rewardType)
            {
                yield break;
            }

            public IEnumerator PlayBombCoroutine()
            {
                yield break;
            }
        }

        #endregion

        #region Constants

        private const string ZONE_CONFIG_PATH = "Assets/_Project/Data/ZoneConfig.asset";
        private const string SAFE_ZONE_PATH = "Assets/_Project/Data/ZoneTypes/SafeZone.asset";
        private const string SUPER_ZONE_PATH = "Assets/_Project/Data/ZoneTypes/SuperZone.asset";
        private const string REWARD_CATEGORY_FOLDER = "Assets/_Project/Data/RewardCategories";
        private const int VISIBLE_ZONE_COUNT = 9;

        // The fakes finish within a frame or two; the cap only keeps a broken flow from hanging the test run.
        private const int MAX_WAIT_FRAMES = 30;

        #endregion

        #region Fields

        private EventBus _eventBus;
        private GameStateMachine _stateMachine;
        private FakeSpinResolver _spinResolver;
        private FakeWheelSpinner _wheelSpinner;
        private ZoneRules _zoneRules;
        private RunProgress _runProgress;
        private RunInventory _runInventory;
        private Wallet _wallet;
        private GameController _gameController;
        private ZoneTypeSO _safeZoneType;
        private ZoneTypeSO _superZoneType;
        private GameStateChangedEvent _lastStateChange;

        #endregion

        #region Setup

        [UnitySetUp]
        public IEnumerator CreateGameCoroutine()
        {
            ZoneConfigSO zoneConfig = AssetDatabase.LoadAssetAtPath<ZoneConfigSO>(ZONE_CONFIG_PATH);
            Assert.IsNotNull(zoneConfig, $"No zone config at {ZONE_CONFIG_PATH}.");
            _safeZoneType = AssetDatabase.LoadAssetAtPath<ZoneTypeSO>(SAFE_ZONE_PATH);
            Assert.IsNotNull(_safeZoneType, $"No zone type at {SAFE_ZONE_PATH}.");
            _superZoneType = AssetDatabase.LoadAssetAtPath<ZoneTypeSO>(SUPER_ZONE_PATH);
            Assert.IsNotNull(_superZoneType, $"No zone type at {SUPER_ZONE_PATH}.");

            _eventBus = new EventBus();
            _eventBus.Subscribe<GameStateChangedEvent>(HandleStateChanged);
            _stateMachine = new GameStateMachine(_eventBus);
            _spinResolver = new FakeSpinResolver();
            _wheelSpinner = new FakeWheelSpinner(_eventBus);
            _zoneRules = new ZoneRules(zoneConfig.SpecialZoneTypes, zoneConfig.DefaultZoneType, zoneConfig.RewardGrowthPerZone);
            _runProgress = new RunProgress(_zoneRules, VISIBLE_ZONE_COUNT);
            _runInventory = new RunInventory(_eventBus);
            _wallet = new Wallet(_eventBus);

            _gameController = new GameObject("GameController").AddComponent<GameController>();
            _gameController.Construct(_eventBus, _stateMachine, _spinResolver, _wheelSpinner, new InstantResultPresenter(),
                _runProgress, _runInventory, _wallet);

            // Lets the controller's Start run before the first spin, as it does in the scene.
            yield return null;
        }

        [TearDown]
        public void DestroyGame()
        {
            _eventBus.Unsubscribe<GameStateChangedEvent>(HandleStateChanged);

            if (_gameController)
            {
                Object.Destroy(_gameController.gameObject);
            }
        }

        #endregion

        #region Tests

        [UnityTest]
        public IEnumerator RewardSpin_AddsTheChosenSlicesReward_AndMovesToNextZone()
        {
            int rewardIndex = FindRewardSlice();
            Reward expected = _runProgress.GetReward(_runProgress.CurrentWheel.Slices[rewardIndex]);

            yield return SpinCoroutine(rewardIndex);

            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.AreEqual(rewardIndex, _wheelSpinner.LastSliceIndex);
            Assert.AreEqual(expected.Amount, _runInventory.Amounts[expected.Type]);
            Assert.AreEqual(2, _runProgress.CurrentZone);
        }

        [UnityTest]
        public IEnumerator Bomb_LosesRunRewards_AndBlocksSpinAndLeave()
        {
            yield return SpinCoroutine(FindRewardSlice());
            CollectionAssert.IsNotEmpty(_runInventory.Amounts);

            yield return SpinCoroutine(FindBombSlice());

            Assert.AreEqual(GameState.Busted, _stateMachine.Current);
            CollectionAssert.IsEmpty(_runInventory.Amounts);

            _eventBus.Publish(new SpinRequestedEvent());
            _eventBus.Publish(new LeaveRequestedEvent());

            Assert.AreEqual(GameState.Busted, _stateMachine.Current);
            AssertWalletIsEmpty();
        }

        [UnityTest]
        public IEnumerator Restart_AfterBomb_StartsAgainAtZoneOne()
        {
            yield return SpinCoroutine(FindRewardSlice());
            yield return SpinCoroutine(FindBombSlice());

            _eventBus.Publish(new RestartRequestedEvent());

            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.AreEqual(1, _runProgress.CurrentZone);
            CollectionAssert.IsEmpty(_runInventory.Amounts);
        }

        [UnityTest]
        public IEnumerator Leave_OnNormalZone_IsBlocked()
        {
            int rewardIndex = FindRewardSlice();
            Reward won = _runProgress.GetReward(_runProgress.CurrentWheel.Slices[rewardIndex]);
            yield return SpinCoroutine(rewardIndex);
            Assert.IsFalse(_runProgress.CurrentZoneType.AllowsLeave, $"Zone {_runProgress.CurrentZone} should be a normal zone.");

            _eventBus.Publish(new LeaveRequestedEvent());

            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.IsFalse(_lastStateChange.CanLeave);
            Assert.AreEqual(won.Amount, _runInventory.Amounts[won.Type]);
            AssertWalletIsEmpty();
        }

        [UnityTest]
        public IEnumerator Leave_OnSafeZone_MovesRunRewardsIntoWallet()
        {
            yield return ReachNextZoneCoroutine(_safeZoneType);
            Dictionary<RewardTypeSO, int> runRewards = new Dictionary<RewardTypeSO, int>(_runInventory.Amounts);

            _eventBus.Publish(new LeaveRequestedEvent());

            Assert.AreEqual(GameState.Collected, _stateMachine.Current);
            AssertWalletHolds(runRewards);
        }

        [UnityTest]
        public IEnumerator Leave_OnSuperZone_MovesRunRewardsIntoWallet()
        {
            yield return ReachNextZoneCoroutine(_superZoneType);
            Dictionary<RewardTypeSO, int> runRewards = new Dictionary<RewardTypeSO, int>(_runInventory.Amounts);

            _eventBus.Publish(new LeaveRequestedEvent());

            Assert.AreEqual(GameState.Collected, _stateMachine.Current);
            AssertWalletHolds(runRewards);
        }

        // What the Leave button shows comes from the published state, so that is checked on every zone, not only the rule.
        [UnityTest]
        public IEnumerator LeaveAvailability_FollowsTheZoneType_OnEveryZoneUpToTheFirstSuperZone()
        {
            int lastZone = _zoneRules.GetNextZone(_runProgress.CurrentZone, _superZoneType);

            for (int zone = _runProgress.CurrentZone; zone <= lastZone; zone++)
            {
                Assert.AreEqual(zone, _runProgress.CurrentZone);
                bool allowsLeave = _runProgress.CurrentZoneType.AllowsLeave;
                Assert.AreEqual(allowsLeave, _stateMachine.CanLeave, $"Zone {zone}");
                Assert.AreEqual(allowsLeave, _lastStateChange.CanLeave, $"Zone {zone}, published state");

                if (zone < lastZone)
                {
                    yield return SpinCoroutine(FindRewardSlice());
                }
            }
        }

        [UnityTest]
        public IEnumerator PlayAgain_AfterLeave_KeepsWalletAndEmptiesRun()
        {
            yield return ReachNextZoneCoroutine(_safeZoneType);
            Dictionary<RewardTypeSO, int> runRewards = new Dictionary<RewardTypeSO, int>(_runInventory.Amounts);
            _eventBus.Publish(new LeaveRequestedEvent());

            _eventBus.Publish(new RestartRequestedEvent());

            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.AreEqual(1, _runProgress.CurrentZone);
            CollectionAssert.IsEmpty(_runInventory.Amounts);
            AssertWalletHolds(runRewards);
        }

        [UnityTest]
        public IEnumerator Leave_WhileSpinningOnSafeZone_IsIgnored()
        {
            yield return ReachNextZoneCoroutine(_safeZoneType);
            _wheelSpinner.StopsInstantly = false;
            yield return SpinCoroutine(FindRewardSlice());

            _eventBus.Publish(new LeaveRequestedEvent());

            Assert.AreEqual(GameState.Spinning, _stateMachine.Current);
            AssertWalletIsEmpty();
        }

        #endregion

        #region Helpers

        // Requests a spin that lands on sliceIndex and waits until its result has finished playing.
        private IEnumerator SpinCoroutine(int sliceIndex)
        {
            _spinResolver.NextSliceIndex = sliceIndex;
            _eventBus.Publish(new SpinRequestedEvent());

            for (int frame = 0; frame < MAX_WAIT_FRAMES && _stateMachine.Current == GameState.ShowingResult; frame++)
            {
                yield return null;
            }
        }

        // Wins rewards until the run reaches the next zone of this type, so a test never hard-codes the zone numbers.
        private IEnumerator ReachNextZoneCoroutine(ZoneTypeSO zoneType)
        {
            int targetZone = _zoneRules.GetNextZone(_runProgress.CurrentZone, zoneType);

            while (_runProgress.CurrentZone < targetZone && _stateMachine.Current == GameState.Idle)
            {
                yield return SpinCoroutine(FindRewardSlice());
            }

            Assert.AreEqual(targetZone, _runProgress.CurrentZone);
            Assert.AreEqual(zoneType, _runProgress.CurrentZoneType);
            CollectionAssert.IsNotEmpty(_runInventory.Amounts);
        }

        private int FindRewardSlice()
        {
            return FindSlice(false);
        }

        private int FindBombSlice()
        {
            return FindSlice(true);
        }

        private int FindSlice(bool isBomb)
        {
            IReadOnlyList<SliceData> slices = _runProgress.CurrentWheel.Slices;
            for (int i = 0; i < slices.Count; i++)
            {
                if (slices[i].IsBomb == isBomb)
                {
                    return i;
                }
            }

            Assert.Fail($"Zone {_runProgress.CurrentZone}'s wheel has no {(isBomb ? "bomb" : "reward")} slice.");
            return -1;
        }

        private void AssertWalletIsEmpty()
        {
            string[] categoryGuids = AssetDatabase.FindAssets($"t:{nameof(RewardCategorySO)}", new[] { REWARD_CATEGORY_FOLDER });
            Assert.IsNotEmpty(categoryGuids, $"No reward categories in {REWARD_CATEGORY_FOLDER}.");

            foreach (string categoryGuid in categoryGuids)
            {
                string categoryPath = AssetDatabase.GUIDToAssetPath(categoryGuid);
                RewardCategorySO category = AssetDatabase.LoadAssetAtPath<RewardCategorySO>(categoryPath);
                CollectionAssert.IsEmpty(_wallet.GetAmounts(category), category.name);
            }
        }

        private void AssertWalletHolds(IReadOnlyDictionary<RewardTypeSO, int> rewards)
        {
            foreach (KeyValuePair<RewardTypeSO, int> reward in rewards)
            {
                Assert.AreEqual(reward.Value, _wallet.GetAmount(reward.Key), reward.Key.name);
            }
        }

        private void HandleStateChanged(GameStateChangedEvent stateChanged)
        {
            _lastStateChange = stateChanged;
        }

        #endregion
    }
}
#endif
