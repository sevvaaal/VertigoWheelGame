using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vertigo.Core;
using Vertigo.Data;
using Vertigo.Economy;
using Vertigo.Gameplay;

namespace Vertigo.Tests.EditMode
{
    // The controller gets its state machine through IGameStateMachine. A fake one shows that every
    // decision is the state machine's: the controller only acts on what the fake answers.
    public class GameControllerTests
    {
        #region Types

        private sealed class FakeStateMachine : IGameStateMachine
        {
            public bool AllowsSpin;
            public bool AllowsLeave;
            public bool AllowsRestart;
            public int SpinAttempts;
            public int LeaveAttempts;
            public int RestartAttempts;
            public int ZonesSet;
            public int StatesPublished;
            public ZoneTypeSO LastZoneType;

            public GameState Current
            {
                get { return GameState.Idle; }
            }

            public bool CanSpin
            {
                get { return AllowsSpin; }
            }

            public bool CanLeave
            {
                get { return AllowsLeave; }
            }

            public bool CanRestart
            {
                get { return AllowsRestart; }
            }

            public bool TryStartSpin()
            {
                SpinAttempts++;
                return AllowsSpin;
            }

            public bool TryLeave()
            {
                LeaveAttempts++;
                return AllowsLeave;
            }

            public bool TryRestart()
            {
                RestartAttempts++;
                return AllowsRestart;
            }

            public void ShowResult()
            {
            }

            public void FinishResult()
            {
            }

            public void Bust()
            {
            }

            public void SetZone(ZoneTypeSO zoneType)
            {
                ZonesSet++;
                LastZoneType = zoneType;
            }

            public void PublishCurrent()
            {
                StatesPublished++;
            }
        }

        private sealed class FixedSpinResolver : ISpinResolver
        {
            public const int SLICE_INDEX = 2;

            public int PickSliceIndex(int sliceCount)
            {
                return SLICE_INDEX;
            }
        }

        // Records the spin and never stops, so no result sequence starts.
        private sealed class RecordingWheelSpinner : IWheelSpinner
        {
            public int SpinCount;
            public int LastSliceIndex = -1;

            public void SpinTo(int sliceIndex, int sliceCount)
            {
                SpinCount++;
                LastSliceIndex = sliceIndex;
            }
        }

        private sealed class EmptyResultPresenter : ISpinResultPresenter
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
        private const int VISIBLE_ZONE_COUNT = 9;

        #endregion

        #region Fields

        private EventBus _eventBus;
        private FakeStateMachine _stateMachine;
        private RecordingWheelSpinner _wheelSpinner;
        private RunProgress _runProgress;
        private GameController _gameController;
        private int _collectCount;

        #endregion

        #region Setup

        [SetUp]
        public void CreateController()
        {
            ZoneConfigSO zoneConfig = AssetDatabase.LoadAssetAtPath<ZoneConfigSO>(ZONE_CONFIG_PATH);
            Assert.IsNotNull(zoneConfig, $"No zone config at {ZONE_CONFIG_PATH}.");

            _eventBus = new EventBus();
            _eventBus.Subscribe<RewardsCollectedEvent>(HandleRewardsCollected);
            _stateMachine = new FakeStateMachine();
            _wheelSpinner = new RecordingWheelSpinner();
            ZoneRules zoneRules = new ZoneRules(zoneConfig.SpecialZoneTypes, zoneConfig.DefaultZoneType, zoneConfig.RewardGrowthPerZone);
            _runProgress = new RunProgress(zoneRules, VISIBLE_ZONE_COUNT);
            _collectCount = 0;

            _gameController = new GameObject("GameController").AddComponent<GameController>();
            _gameController.Construct(_eventBus, _stateMachine, new FixedSpinResolver(), _wheelSpinner, new EmptyResultPresenter(),
                _runProgress, new RunInventory(_eventBus), new Wallet(_eventBus));
        }

        [TearDown]
        public void DestroyController()
        {
            _eventBus.Unsubscribe<RewardsCollectedEvent>(HandleRewardsCollected);
            Object.DestroyImmediate(_gameController.gameObject);
        }

        #endregion

        #region Tests

        [Test]
        public void StartGame_GivesTheStateMachineTheZone_AndHasItPublishTheState()
        {
            _gameController.StartGame();

            Assert.AreEqual(_runProgress.CurrentZoneType, _stateMachine.LastZoneType);
            Assert.AreEqual(1, _stateMachine.StatesPublished);
        }

        [Test]
        public void SpinRequest_RefusedByTheStateMachine_LeavesTheWheelStill()
        {
            _stateMachine.AllowsSpin = false;

            _eventBus.Publish(new SpinRequestedEvent());

            Assert.AreEqual(1, _stateMachine.SpinAttempts);
            Assert.AreEqual(0, _wheelSpinner.SpinCount);
        }

        [Test]
        public void SpinRequest_AllowedByTheStateMachine_TurnsTheWheelToThePickedSlice()
        {
            _stateMachine.AllowsSpin = true;

            _eventBus.Publish(new SpinRequestedEvent());

            Assert.AreEqual(1, _wheelSpinner.SpinCount);
            Assert.AreEqual(FixedSpinResolver.SLICE_INDEX, _wheelSpinner.LastSliceIndex);
        }

        [Test]
        public void LeaveRequest_FollowsTheStateMachine()
        {
            _stateMachine.AllowsLeave = false;
            _eventBus.Publish(new LeaveRequestedEvent());

            Assert.AreEqual(0, _collectCount, "Leave was refused, so nothing should be collected.");
            Assert.AreEqual(0, _stateMachine.LeaveAttempts);

            _stateMachine.AllowsLeave = true;
            _eventBus.Publish(new LeaveRequestedEvent());

            Assert.AreEqual(1, _collectCount);
            Assert.AreEqual(1, _stateMachine.LeaveAttempts);
        }

        [Test]
        public void RestartRequest_FollowsTheStateMachine()
        {
            _stateMachine.AllowsRestart = false;
            _eventBus.Publish(new RestartRequestedEvent());

            Assert.AreEqual(0, _stateMachine.RestartAttempts);
            Assert.AreEqual(0, _stateMachine.ZonesSet, "Restart was refused, so the run should not be reset.");

            _stateMachine.AllowsRestart = true;
            _eventBus.Publish(new RestartRequestedEvent());

            Assert.AreEqual(1, _stateMachine.RestartAttempts);
            Assert.AreEqual(1, _stateMachine.ZonesSet);
        }

        #endregion

        #region Helpers

        private void HandleRewardsCollected(RewardsCollectedEvent rewardsCollected)
        {
            _collectCount++;
        }

        #endregion
    }
}
