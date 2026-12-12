using System;
using UnityEngine;

namespace Vertigo.Data
{
    [Serializable]
    public class WheelTier
    {
        #region Serialized Fields

        [Min(1)]
        [SerializeField] private int _fromZone = 1;

        [SerializeField] private WheelSO _wheel;

        #endregion

        #region Properties

        public int FromZone
        {
            get { return _fromZone; }
        }

        public WheelSO Wheel
        {
            get { return _wheel; }
        }

        #endregion
    }
}
