using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Vertigo.Data
{
    [CreateAssetMenu(fileName = "Wheel", menuName = "Vertigo/Wheel")]
    public class WheelSO : ScriptableObject
    {
        #region Serialized Fields

        [FormerlySerializedAs("baseSprite")]
        [SerializeField] private Sprite _baseSprite;

        [FormerlySerializedAs("indicatorSprite")]
        [SerializeField] private Sprite _indicatorSprite;

        [FormerlySerializedAs("bombIcon")]
        [SerializeField] private Sprite _bombIcon;

        [Tooltip("How many holes the base sprite has. The rewards and bombs together must fill exactly these.")]
        [Min(1)]
        [SerializeField] private int _holeCount = 8;

        [Tooltip("The reward slices, in order around the wheel. Bomb slots are inserted between them.")]
        [SerializeField] private List<Reward> _rewards = new List<Reward>();

        [Tooltip("Positions on the wheel (0 = under the pointer at rest) that hold a bomb.")]
        [SerializeField] private List<int> _bombSlots = new List<int>();

        #endregion

        #region Fields

        [System.NonSerialized] private List<SliceData> _slices;

        #endregion

        #region Properties

        public Sprite BaseSprite
        {
            get { return _baseSprite; }
        }

        public Sprite IndicatorSprite
        {
            get { return _indicatorSprite; }
        }

        public Sprite BombIcon
        {
            get { return _bombIcon; }
        }

        public int BombCount
        {
            get { return _bombSlots.Count; }
        }

        public IReadOnlyList<SliceData> Slices
        {
            get
            {
                if (_slices == null)
                {
                    _slices = BuildSlices();
                }

                return _slices;
            }
        }

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            _slices = null;

            foreach (string error in GetValidationErrors())
            {
                Debug.LogError($"{name}: {error}", this);
            }
        }

        #endregion

        #region Public Methods

        public List<string> GetValidationErrors()
        {
            List<string> errors = new List<string>();
            int sliceCount = _rewards.Count + _bombSlots.Count;

            if (sliceCount == 0)
            {
                errors.Add("the wheel has no slices.");
            }
            else if (sliceCount != _holeCount)
            {
                errors.Add($"{_rewards.Count} rewards and {_bombSlots.Count} bombs make {sliceCount} slices, but the wheel art has {_holeCount} holes.");
            }

            HashSet<int> usedSlots = new HashSet<int>();
            foreach (int slot in _bombSlots)
            {
                if (slot < 0 || slot >= sliceCount)
                {
                    errors.Add($"bomb slot {slot} is outside the wheel (0 to {sliceCount - 1}).");
                }
                else if (!usedSlots.Add(slot))
                {
                    errors.Add($"bomb slot {slot} is listed twice.");
                }
            }

            for (int rewardIndex = 0; rewardIndex < _rewards.Count; rewardIndex++)
            {
                if (_rewards[rewardIndex] == null || !_rewards[rewardIndex].Type)
                {
                    errors.Add($"reward {rewardIndex} has no reward type.");
                }
                else if (!_rewards[rewardIndex].Type.Category)
                {
                    errors.Add($"reward {rewardIndex} ({_rewards[rewardIndex].Type.name}) has no reward category.");
                }
                else if (!_rewards[rewardIndex].Type.HasIcon)
                {
                    errors.Add($"reward {rewardIndex} ({_rewards[rewardIndex].Type.name}) has no icon.");
                }
                else if (_rewards[rewardIndex].Amount < 1)
                {
                    errors.Add($"reward {rewardIndex} ({_rewards[rewardIndex].Type.name}) has an amount below 1.");
                }
            }

            return errors;
        }

        #endregion

        #region Private Methods

        private List<SliceData> BuildSlices()
        {
            int sliceCount = _rewards.Count + _bombSlots.Count;
            List<SliceData> slices = new List<SliceData>(sliceCount);
            int rewardIndex = 0;

            for (int slot = 0; slot < sliceCount; slot++)
            {
                if (_bombSlots.Contains(slot))
                {
                    slices.Add(SliceData.CreateBomb());
                }
                else
                {
                    slices.Add(SliceData.CreateReward(_rewards[rewardIndex]));
                    rewardIndex++;
                }
            }

            return slices;
        }

        #endregion
    }
}
