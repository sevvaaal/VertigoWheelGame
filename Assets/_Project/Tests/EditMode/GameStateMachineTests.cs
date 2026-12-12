using System;
using NUnit.Framework;
using Vertigo.Core;
using Vertigo.Data;
using Vertigo.Gameplay;

namespace Vertigo.Tests.EditMode
{
    public class GameStateMachineTests
    {
        #region Fields

        private EventBus _eventBus;
        private GameStateMachine _stateMachine;
        private GameStateChangedEvent _lastEvent;
        private int _eventCount;
        private TestAssets _assets;
        private ZoneTypeSO _zoneThatBlocksLeave;
        private ZoneTypeSO _zoneThatAllowsLeave;

        #endregion

        #region Setup

        [SetUp]
        public void CreateStateMachine()
        {
            _eventBus = new EventBus();
            _eventBus.Subscribe<GameStateChangedEvent>(HandleStateChanged);
            _stateMachine = new GameStateMachine(_eventBus);
            _eventCount = 0;

            _assets = new TestAssets();
            _zoneThatBlocksLeave = _assets.CreateZoneType(false);
            _zoneThatAllowsLeave = _assets.CreateZoneType(true);
        }

        [TearDown]
        public void CleanUp()
        {
            _eventBus.Unsubscribe<GameStateChangedEvent>(HandleStateChanged);
            _assets.DestroyAll();
        }

        #endregion

        #region Tests

        [Test]
        public void StartsIdle_CanSpin_LeaveClosedUntilAZoneIsSet()
        {
            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.IsTrue(_stateMachine.CanSpin);
            Assert.IsFalse(_stateMachine.CanLeave);
        }

        [Test]
        public void Idle_OnZoneThatBlocksLeave_CannotLeave()
        {
            _stateMachine.SetZone(_zoneThatBlocksLeave);

            Assert.IsFalse(_stateMachine.CanLeave);
            Assert.IsFalse(_stateMachine.TryLeave());
            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.AreEqual(0, _eventCount);
        }

        [Test]
        public void Idle_OnZoneThatAllowsLeave_CanLeave()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);

            Assert.IsTrue(_stateMachine.CanLeave);
            Assert.IsTrue(_stateMachine.TryLeave());
            Assert.AreEqual(GameState.Collected, _stateMachine.Current);
        }

        [Test]
        public void WhileSpinning_CannotSpinOrLeave_EvenOnZoneThatAllowsLeave()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.TryStartSpin();

            Assert.IsFalse(_stateMachine.CanSpin);
            Assert.IsFalse(_stateMachine.CanLeave);
            Assert.IsFalse(_stateMachine.TryLeave());
        }

        [Test]
        public void WhileShowingResult_CannotSpinOrLeave_EvenOnZoneThatAllowsLeave()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.TryStartSpin();
            _stateMachine.ShowResult();

            Assert.IsFalse(_stateMachine.CanSpin);
            Assert.IsFalse(_stateMachine.CanLeave);
        }

        [Test]
        public void RewardFlow_ReturnsToIdle()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.TryStartSpin();
            _stateMachine.ShowResult();
            _stateMachine.FinishResult();

            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.IsTrue(_stateMachine.CanSpin);
            Assert.IsTrue(_stateMachine.CanLeave);
        }

        [Test]
        public void RewardFlow_IntoZoneThatBlocksLeave_PublishesLeaveClosed()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.TryStartSpin();
            _stateMachine.ShowResult();

            _stateMachine.SetZone(_zoneThatBlocksLeave);
            _stateMachine.FinishResult();

            Assert.AreEqual(GameState.Idle, _lastEvent.Current);
            Assert.IsTrue(_lastEvent.CanSpin);
            Assert.IsFalse(_lastEvent.CanLeave);
        }

        [Test]
        public void RewardFlow_IntoZoneThatAllowsLeave_PublishesLeaveOpen()
        {
            _stateMachine.SetZone(_zoneThatBlocksLeave);
            _stateMachine.TryStartSpin();
            _stateMachine.ShowResult();

            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.FinishResult();

            Assert.AreEqual(GameState.Idle, _lastEvent.Current);
            Assert.IsTrue(_lastEvent.CanLeave);
        }

        [Test]
        public void BombFlow_BlocksSpinAndLeaveUntilRestart()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.TryStartSpin();
            _stateMachine.ShowResult();
            _stateMachine.Bust();

            Assert.AreEqual(GameState.Busted, _stateMachine.Current);
            Assert.IsFalse(_stateMachine.TryStartSpin());
            Assert.IsFalse(_stateMachine.TryLeave());

            Assert.IsTrue(_stateMachine.TryRestart());

            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
            Assert.IsTrue(_stateMachine.CanSpin);
        }

        [Test]
        public void AfterLeave_SpinIsBlockedUntilRestart()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            Assert.IsTrue(_stateMachine.TryLeave());

            Assert.AreEqual(GameState.Collected, _stateMachine.Current);
            Assert.IsFalse(_stateMachine.CanSpin);
            Assert.IsFalse(_stateMachine.TryStartSpin());

            Assert.IsTrue(_stateMachine.TryRestart());

            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
        }

        [Test]
        public void CanRestart_OnlyAfterBustOrLeave()
        {
            Assert.IsFalse(_stateMachine.CanRestart);

            _stateMachine.TryStartSpin();
            _stateMachine.ShowResult();
            Assert.IsFalse(_stateMachine.CanRestart);

            _stateMachine.Bust();
            Assert.IsTrue(_stateMachine.CanRestart);
        }

        [Test]
        public void TryRestart_WhileIdle_ReturnsFalse()
        {
            Assert.IsFalse(_stateMachine.TryRestart());
            Assert.AreEqual(GameState.Idle, _stateMachine.Current);
        }

        [Test]
        public void TryStartSpin_WhileSpinning_ReturnsFalse()
        {
            Assert.IsTrue(_stateMachine.TryStartSpin());
            Assert.IsFalse(_stateMachine.TryStartSpin());
        }

        [Test]
        public void Bust_WhileIdle_Throws()
        {
            Assert.Throws<InvalidOperationException>(BustWhileIdle);
        }

        [Test]
        public void SetZone_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(SetNullZone);
        }

        [Test]
        public void StateChange_PublishesPreviousAndCurrent()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.TryStartSpin();

            Assert.AreEqual(1, _eventCount);
            Assert.AreEqual(GameState.Idle, _lastEvent.Previous);
            Assert.AreEqual(GameState.Spinning, _lastEvent.Current);
            Assert.IsFalse(_lastEvent.CanSpin);
            Assert.IsFalse(_lastEvent.CanLeave);
            Assert.IsFalse(_lastEvent.CanRestart);
        }

        [Test]
        public void Bust_PublishesRestartOpen()
        {
            _stateMachine.TryStartSpin();
            _stateMachine.ShowResult();
            _stateMachine.Bust();

            Assert.AreEqual(GameState.Busted, _lastEvent.Current);
            Assert.IsTrue(_lastEvent.CanRestart);
            Assert.IsFalse(_lastEvent.CanSpin);
        }

        [Test]
        public void Restart_PublishesRestartClosedAndSpinOpen()
        {
            _stateMachine.SetZone(_zoneThatAllowsLeave);
            _stateMachine.TryLeave();
            Assert.IsTrue(_lastEvent.CanRestart);

            _stateMachine.TryRestart();

            Assert.AreEqual(GameState.Idle, _lastEvent.Current);
            Assert.IsFalse(_lastEvent.CanRestart);
            Assert.IsTrue(_lastEvent.CanSpin);
        }

        #endregion

        #region Helpers

        private void HandleStateChanged(GameStateChangedEvent gameEvent)
        {
            _eventCount++;
            _lastEvent = gameEvent;
        }

        private void BustWhileIdle()
        {
            _stateMachine.Bust();
        }

        private void SetNullZone()
        {
            _stateMachine.SetZone(null);
        }

        #endregion
    }
}
