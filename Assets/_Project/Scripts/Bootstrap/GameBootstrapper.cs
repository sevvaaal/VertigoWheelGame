using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Vertigo.Content;
using Vertigo.Core;
using Vertigo.Data;
using Vertigo.Economy;
using Vertigo.Gameplay;
using Vertigo.UI;

namespace Vertigo.Bootstrap
{
    // Runs before every other script, so everything is connected before anyone's Start.
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrapper : MonoBehaviour
    {
        #region Constants

        // Android runs at 30 fps unless asked otherwise, and the spinning wheel visibly judders at 30.
        private const int TARGET_FRAME_RATE = 60;

        #endregion

        #region Serialized Fields

        [SerializeField] private ZoneConfigSO _zoneConfig;
        [SerializeField] private GameController _gameController;

        [Header("Views")]
        [SerializeField] private WheelSpinner _wheelSpinner;
        [SerializeField] private WheelView _wheelView;
        [SerializeField] private ZoneBarView _zoneBar;
        [SerializeField] private SpinResultPresenter _resultPresenter;
        [SerializeField] private RewardFlyEffect _rewardFly;
        [SerializeField] private SpinButtonView _spinButton;
        [SerializeField] private LeaveButtonView _leaveButton;
        [SerializeField] private BombPopup _bombPopup;
        [SerializeField] private RestartButtonView _restartButton;
        [SerializeField] private CollectPopup _collectPopup;
        [SerializeField] private RestartButtonView _playAgainButton;
        [SerializeField] private RewardListView _rewardList;
        [SerializeField] private WalletView _walletView;

        [Header("Screen")]
        [Tooltip("Hidden until the game starts, so the views never show before their first state.")]
        [SerializeField] private CanvasGroup _gameScreen;
        [SerializeField, Min(0f)] private float _revealDuration = 0.25f;

        #endregion

        #region Fields

        private AddressableIconProvider _iconProvider;
        private Tween _revealTween;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            ReferenceValidator.Require(this, _zoneConfig, nameof(_zoneConfig));
            ReferenceValidator.Require(this, _gameController, nameof(_gameController));
            ReferenceValidator.Require(this, _wheelSpinner, nameof(_wheelSpinner));
            ReferenceValidator.Require(this, _wheelView, nameof(_wheelView));
            ReferenceValidator.Require(this, _zoneBar, nameof(_zoneBar));
            ReferenceValidator.Require(this, _resultPresenter, nameof(_resultPresenter));
            ReferenceValidator.Require(this, _rewardFly, nameof(_rewardFly));
            ReferenceValidator.Require(this, _spinButton, nameof(_spinButton));
            ReferenceValidator.Require(this, _leaveButton, nameof(_leaveButton));
            ReferenceValidator.Require(this, _bombPopup, nameof(_bombPopup));
            ReferenceValidator.Require(this, _restartButton, nameof(_restartButton));
            ReferenceValidator.Require(this, _collectPopup, nameof(_collectPopup));
            ReferenceValidator.Require(this, _playAgainButton, nameof(_playAgainButton));
            ReferenceValidator.Require(this, _rewardList, nameof(_rewardList));
            ReferenceValidator.Require(this, _walletView, nameof(_walletView));
            ReferenceValidator.Require(this, _gameScreen, nameof(_gameScreen));
        }

        private void Awake()
        {
            Application.targetFrameRate = TARGET_FRAME_RATE;

            // A broken setup (wrong bomb count, missing wheel, empty zone bar...) must never reach the player: stop before anything starts.
            if (!IsSetupValid())
            {
                StopGame();
                return;
            }

            SetScreenVisible(false);
            _iconProvider = new AddressableIconProvider();
            EventBus eventBus = new EventBus();
            GameStateMachine stateMachine = new GameStateMachine(eventBus);
            SpinResolver spinResolver = new SpinResolver(new UnityRandomSource());
            ZoneRules zoneRules = new ZoneRules(_zoneConfig.SpecialZoneTypes, _zoneConfig.DefaultZoneType, _zoneConfig.RewardGrowthPerZone);
            RunProgress runProgress = new RunProgress(zoneRules, _zoneBar.CellCount);
            RunInventory runInventory = new RunInventory(eventBus);
            Wallet wallet = new Wallet(eventBus);

            _wheelSpinner.Construct(eventBus);
            _wheelView.Construct(eventBus, _iconProvider);
            _zoneBar.Construct(eventBus);
            _spinButton.Construct(eventBus);
            _leaveButton.Construct(eventBus);
            _restartButton.Construct(eventBus);
            _playAgainButton.Construct(eventBus);
            _bombPopup.Construct(eventBus);
            _collectPopup.Construct(eventBus, _iconProvider);
            _rewardList.Construct(eventBus, _iconProvider);
            _walletView.Construct(eventBus, _iconProvider);
            _resultPresenter.Construct(_wheelView, _rewardList, _rewardFly, _iconProvider);
            _gameController.Construct(eventBus, stateMachine, spinResolver, _wheelSpinner, _resultPresenter,
                runProgress, runInventory, wallet);
        }

        // The wheel shows reward icons from its first frame, so the game only starts once all of them are loaded.
        private IEnumerator Start()
        {
            if (_iconProvider == null)
            {
                yield break;
            }

            yield return _iconProvider.LoadCoroutine(_zoneConfig.GetRewardTypes());

            if (_iconProvider.HasFailed)
            {
                Debug.LogError($"{name}: game not started, reward icons are missing.", this);
                StopGame();
                SetScreenVisible(true);
                yield break;
            }

            _gameController.StartGame();
            RevealScreen();
        }

        private void OnDestroy()
        {
            _revealTween?.Kill();
            _iconProvider?.Dispose();
        }

        #endregion

        #region Private Methods

        private void StopGame()
        {
            _gameController.gameObject.SetActive(false);
            _spinButton.gameObject.SetActive(false);
            _leaveButton.gameObject.SetActive(false);
        }

        private void SetScreenVisible(bool isVisible)
        {
            _gameScreen.alpha = isVisible ? 1f : 0f;
            _gameScreen.interactable = isVisible;
            _gameScreen.blocksRaycasts = isVisible;
        }

        private void RevealScreen()
        {
            _gameScreen.interactable = true;
            _gameScreen.blocksRaycasts = true;
            _revealTween = _gameScreen.DOFade(1f, _revealDuration);
        }

        private bool IsSetupValid()
        {
            if (!_gameScreen)
            {
                Debug.LogError($"{name}: no game screen assigned.", this);
                return false;
            }

            if (!_zoneBar || _zoneBar.CellCount < 1)
            {
                Debug.LogError($"{name}: the zone bar needs at least one zone cell.", this);
                return false;
            }

            if (!_zoneConfig)
            {
                Debug.LogError($"{name}: no zone config assigned.", this);
                return false;
            }

            List<string> errors = _zoneConfig.GetValidationErrors();
            foreach (string error in errors)
            {
                Debug.LogError($"Game not started, {_zoneConfig.name}: {error}", _zoneConfig);
            }

            return errors.Count == 0;
        }

        #endregion
    }
}
