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

        [Tooltip("Shown instead of the game when it cannot start. Outside the game screen, which stays hidden.")]
        [SerializeField] private GameObject _errorScreen;

        #endregion

        #region Fields

        private AddressableIconProvider _iconProvider;
        private Tween _revealTween;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            foreach ((Object reference, string fieldName) in GetRequiredReferences())
            {
                ReferenceValidator.Require(this, reference, fieldName);
            }
        }

        private void Awake()
        {
            Application.targetFrameRate = TARGET_FRAME_RATE;

            // A broken setup (missing reference, wrong bomb count, missing wheel, empty zone bar...) must never reach the player.
            if (!IsSetupValid())
            {
                ShowErrorScreen();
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
                ShowErrorScreen();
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

        // The game screen stays hidden and takes no input, so nothing of a game that never started can be seen or pressed.
        private void ShowErrorScreen()
        {
            if (_gameScreen)
            {
                SetScreenVisible(false);
            }

            if (_errorScreen)
            {
                _errorScreen.SetActive(true);
            }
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

        private (Object reference, string fieldName)[] GetRequiredReferences()
        {
            return new (Object, string)[]
            {
                (_zoneConfig, nameof(_zoneConfig)),
                (_gameController, nameof(_gameController)),
                (_wheelSpinner, nameof(_wheelSpinner)),
                (_wheelView, nameof(_wheelView)),
                (_zoneBar, nameof(_zoneBar)),
                (_resultPresenter, nameof(_resultPresenter)),
                (_rewardFly, nameof(_rewardFly)),
                (_spinButton, nameof(_spinButton)),
                (_leaveButton, nameof(_leaveButton)),
                (_bombPopup, nameof(_bombPopup)),
                (_restartButton, nameof(_restartButton)),
                (_collectPopup, nameof(_collectPopup)),
                (_playAgainButton, nameof(_playAgainButton)),
                (_rewardList, nameof(_rewardList)),
                (_walletView, nameof(_walletView)),
                (_gameScreen, nameof(_gameScreen)),
                (_errorScreen, nameof(_errorScreen)),
            };
        }

        private bool IsSetupValid()
        {
            bool referencesAssigned = true;
            foreach ((Object reference, string fieldName) in GetRequiredReferences())
            {
                if (!reference)
                {
                    Debug.LogError($"{name}: game not started, '{fieldName}' is not assigned.", this);
                    referencesAssigned = false;
                }
            }

            if (!referencesAssigned)
            {
                return false;
            }

            if (_zoneBar.CellCount < 1)
            {
                Debug.LogError($"{name}: the zone bar needs at least one zone cell.", this);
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
