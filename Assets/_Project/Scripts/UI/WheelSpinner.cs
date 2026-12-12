using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using Vertigo.Core;
using Vertigo.Gameplay;

namespace Vertigo.UI
{
    // Only rotates the wheel to the slice it is given. Which slice wins is decided by SpinResolver.
    public class WheelSpinner : MonoBehaviour, IWheelSpinner
    {
        #region Constants

        private const float FULL_TURN_DEGREES = 360f;

        // Under half of a 45 degree slice per frame even at 30 fps; faster, the slices strobe and the wheel seems to jump.
        public const float MAX_PEAK_DEGREES_PER_SECOND = 650f;

        #endregion

        #region Serialized Fields

        [FormerlySerializedAs("wheel")]
        [SerializeField] private RectTransform _wheel;

        [Header("Wind-up")]
        [Tooltip("Degrees the wheel pulls back against the spin before it starts.")]
        [Min(0f)]
        [SerializeField] private float _windUpAngle = 12f;

        [Min(0f)]
        [SerializeField] private float _windUpDuration = 0.25f;

        [Header("Spin")]
        [FormerlySerializedAs("fullTurns")]
        [Min(1)]
        [SerializeField] private int _fullTurns = 3;

        [FormerlySerializedAs("spinDuration")]
        [Min(0.1f)]
        [SerializeField] private float _spinDuration = 3.5f;

        [Tooltip("Progress over time, both from 0 to 1. A short speed-up, then a long slow-down; keep the steepest part gentle.")]
        [SerializeField] private AnimationCurve _spinCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f),
            new Keyframe(0.15f, 0.1125f, 1.5f, 1.5f),
            new Keyframe(1f, 1f, 0f, 0f));

        [Header("Settle")]
        [Tooltip("Degrees the wheel runs past the slice before it settles back onto it.")]
        [Min(0f)]
        [SerializeField] private float _settleOvershoot = 3f;

        [Min(0f)]
        [SerializeField] private float _settleDuration = 0.3f;

        #endregion

        #region Fields

        private IEventBus _eventBus;
        private Sequence _spinSequence;
        private float _angle;

        #endregion

        #region Properties

        // The fastest the wheel can turn with these settings: the main spin covers at most one turn more than its full turns.
        public float PeakDegreesPerSecond
        {
            get
            {
                float longestSpin = (_fullTurns + 1) * FULL_TURN_DEGREES + _settleOvershoot;
                return SpinMotion.GetPeakDegreesPerSecond(_spinCurve, longestSpin, _spinDuration);
            }
        }

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            ReferenceValidator.Require(this, _wheel, nameof(_wheel));

            if (PeakDegreesPerSecond > MAX_PEAK_DEGREES_PER_SECOND)
            {
                Debug.LogWarning($"{name}: the spin peaks at {PeakDegreesPerSecond:0} degrees per second, above {MAX_PEAK_DEGREES_PER_SECOND:0}. " +
                    "Use fewer full turns, a longer duration or a gentler curve.", this);
            }
        }

        private void OnDestroy()
        {
            _spinSequence?.Kill();
        }

        #endregion

        #region Public Methods

        public void Construct(IEventBus eventBus)
        {
            _eventBus = eventBus;
            _angle = _wheel.localEulerAngles.z;
        }

        public void SpinTo(int sliceIndex, int sliceCount)
        {
            if (sliceCount <= 0 || sliceIndex < 0 || sliceIndex >= sliceCount)
            {
                throw new ArgumentOutOfRangeException(nameof(sliceIndex), sliceIndex, $"No slice {sliceIndex} on a wheel with {sliceCount} slices.");
            }

            float windUpAngle = _angle + _windUpAngle;
            float landingAngle = windUpAngle + SpinMotion.GetSpinDelta(windUpAngle, sliceIndex, sliceCount, _fullTurns);

            _spinSequence = DOTween.Sequence();
            _spinSequence.Append(TweenAngle(windUpAngle, _windUpDuration).SetEase(Ease.OutSine));
            _spinSequence.Append(TweenAngle(landingAngle - _settleOvershoot, _spinDuration).SetEase(_spinCurve));
            _spinSequence.Append(TweenAngle(landingAngle, _settleDuration).SetEase(Ease.InOutSine));
            _spinSequence.OnComplete(HandleSpinFinished);
        }

        #endregion

        #region Private Methods

        private Tween TweenAngle(float endAngle, float duration)
        {
            return DOTween.To(GetAngle, SetAngle, endAngle, duration);
        }

        private float GetAngle()
        {
            return _angle;
        }

        private void SetAngle(float angle)
        {
            _angle = angle;
            _wheel.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void HandleSpinFinished()
        {
            // Back into 0 to 360, so the angle does not grow without limit over a long session.
            SetAngle(Mathf.Repeat(_angle, FULL_TURN_DEGREES));
            _spinSequence = null;
            _eventBus.Publish(new SpinFinishedEvent());
        }

        #endregion
    }
}
