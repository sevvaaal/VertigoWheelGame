using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Vertigo.Core;
using Vertigo.Gameplay;

namespace Vertigo.UI
{
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public abstract class ButtonView : MonoBehaviour
    {
        #region Serialized Fields

        [FormerlySerializedAs("button")]
        [SerializeField] private Button _button;

        // Fades the button and its label together, so "not available right now" is obvious.
        [SerializeField] private CanvasGroup _canvasGroup;

        [FormerlySerializedAs("unavailableAlpha")]
        [Range(0f, 1f)]
        [SerializeField] private float _unavailableAlpha = 0.4f;

        #endregion

        #region Fields

        private IEventBus _eventBus;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            _button = GetComponent<Button>();
            _canvasGroup = GetComponent<CanvasGroup>();
            ReferenceValidator.Require(this, _canvasGroup, nameof(_canvasGroup));
        }

        private void Awake()
        {
            _button.onClick.AddListener(HandleClicked);
        }

        private void OnDestroy()
        {
            if (_button)
            {
                _button.onClick.RemoveListener(HandleClicked);
            }

            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<GameStateChangedEvent>(HandleStateChanged);
            }
        }

        #endregion

        #region Public Methods

        public void Construct(IEventBus eventBus)
        {
            _eventBus = eventBus;
            _eventBus.Subscribe<GameStateChangedEvent>(HandleStateChanged);

            // Off until the first state arrives, which only happens once the game has started.
            SetAvailable(false);
        }

        #endregion

        #region Abstract Methods

        protected abstract void PublishClick(IEventBus eventBus);

        protected abstract bool IsAvailable(GameStateChangedEvent stateChanged);

        #endregion

        #region Private Methods

        private void HandleClicked()
        {
            PublishClick(_eventBus);
        }

        private void HandleStateChanged(GameStateChangedEvent stateChanged)
        {
            SetAvailable(IsAvailable(stateChanged));
        }

        private void SetAvailable(bool isAvailable)
        {
            _button.interactable = isAvailable;
            _canvasGroup.alpha = isAvailable ? 1f : _unavailableAlpha;
        }

        #endregion
    }
}
