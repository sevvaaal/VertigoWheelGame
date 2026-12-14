using UnityEngine;

namespace Vertigo.Core
{
    // A missing Inspector reference becomes an error in the editor that selects the object, instead of a crash in Play mode.
    public static class ReferenceValidator
    {
        #region Public Methods

        public static void Require(Object owner, Object reference, string fieldName)
        {
            if (!reference)
            {
                Debug.LogError($"{owner.name} ({owner.GetType().Name}): '{fieldName}' is not assigned.", owner);
            }
        }

        #endregion
    }
}
