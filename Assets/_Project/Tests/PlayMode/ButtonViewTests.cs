#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Vertigo.Core;
using Vertigo.Gameplay;
using Vertigo.UI;

namespace Vertigo.Tests.PlayMode
{
    // Each button is built the way the scene holds it, so its own Awake hooks up the click.
    public class ButtonViewTests
    {
        #region Constants

        private const float UNAVAILABLE_ALPHA = 0.4f;

        #endregion

        #region Fields

        private EventBus _eventBus;
        private GameObject _buttonObject;
        private int _requestCount;

        #endregion

        #region Setup

        [SetUp]
        public void CreateEventBus()
        {
            _eventBus = new EventBus();
            _requestCount = 0;
        }

        [TearDown]
        public void DestroyButton()
        {
            if (_buttonObject)
            {
                Object.Destroy(_buttonObject);
            }
        }

        #endregion

        #region Tests

        [Test]
        public void RestartButton_IsOnOnlyWhenRestartIsAllowed_AndRequestsARestart()
        {
            AssertButtonFollowsState<RestartButtonView, RestartRequestedEvent>(
                CreateState(false, false, true),
                CreateState(true, true, false));
        }

        [Test]
        public void SpinButton_IsOnOnlyWhenSpinIsAllowed_AndRequestsASpin()
        {
            AssertButtonFollowsState<SpinButtonView, SpinRequestedEvent>(
                CreateState(true, false, false),
                CreateState(false, true, true));
        }

        [Test]
        public void LeaveButton_IsOnOnlyWhenLeaveIsAllowed_AndRequestsALeave()
        {
            AssertButtonFollowsState<LeaveButtonView, LeaveRequestedEvent>(
                CreateState(false, true, false),
                CreateState(true, false, true));
        }

        #endregion

        #region Helpers

        private void AssertButtonFollowsState<TView, TRequest>(GameStateChangedEvent allowed, GameStateChangedEvent refused)
            where TView : ButtonView
            where TRequest : struct, IGameEvent
        {
            TView view = CreateButton<TView>();
            Button button = view.GetComponent<Button>();
            CanvasGroup canvasGroup = view.GetComponent<CanvasGroup>();

            AssertAvailable(button, canvasGroup, false, "before the game has started");

            _eventBus.Publish(allowed);
            AssertAvailable(button, canvasGroup, true, "when the state allows it");

            _eventBus.Publish(refused);
            AssertAvailable(button, canvasGroup, false, "when the state does not allow it");

            _eventBus.Subscribe<TRequest>(CountRequest);
            button.onClick.Invoke();
            _eventBus.Unsubscribe<TRequest>(CountRequest);

            Assert.AreEqual(1, _requestCount, $"A click should publish one {typeof(TRequest).Name}.");
        }

        // Built inactive and filled in first, as Awake needs the references the Inspector would hold.
        private TView CreateButton<TView>() where TView : ButtonView
        {
            _buttonObject = new GameObject(typeof(TView).Name);
            _buttonObject.SetActive(false);
            TView view = _buttonObject.AddComponent<TView>();

            SerializedObject serialized = new SerializedObject(view);
            serialized.FindProperty("_button").objectReferenceValue = _buttonObject.GetComponent<Button>();
            serialized.FindProperty("_canvasGroup").objectReferenceValue = _buttonObject.GetComponent<CanvasGroup>();
            serialized.FindProperty("_unavailableAlpha").floatValue = UNAVAILABLE_ALPHA;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _buttonObject.SetActive(true);
            view.Construct(_eventBus);
            return view;
        }

        private static GameStateChangedEvent CreateState(bool canSpin, bool canLeave, bool canRestart)
        {
            return new GameStateChangedEvent(GameState.Idle, GameState.Idle, canSpin, canLeave, canRestart);
        }

        private static void AssertAvailable(Button button, CanvasGroup canvasGroup, bool expected, string when)
        {
            Assert.AreEqual(expected, button.interactable, $"{button.name} interactable {when}.");
            Assert.AreEqual(expected ? 1f : UNAVAILABLE_ALPHA, canvasGroup.alpha, 0.001f, $"{button.name} alpha {when}.");
        }

        private void CountRequest<TRequest>(TRequest request) where TRequest : struct, IGameEvent
        {
            _requestCount++;
        }

        #endregion
    }
}
#endif
