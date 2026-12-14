using UnityEngine;

namespace Vertigo.UI
{
    // Keeps the panels and buttons out from under a notch or camera hole. Popups stay full screen.
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        #region Serialized Fields

        [SerializeField] private RectTransform _rectTransform;

        #endregion

        #region Fields

        private Rect _appliedSafeArea;
        private Vector2Int _appliedScreenSize;

        #endregion

        #region Unity Methods

        private void OnValidate()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        // Checked every frame because the safe area moves without a resize when the phone turns to the other landscape side.
        private void Update()
        {
            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (safeArea == _appliedSafeArea && screenSize == _appliedScreenSize)
            {
                return;
            }

            _appliedSafeArea = safeArea;
            _appliedScreenSize = screenSize;

            (Vector2 anchorMin, Vector2 anchorMax) = GetAnchors(safeArea, screenSize);
            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
        }

        #endregion

        #region Public Methods

        public static (Vector2 AnchorMin, Vector2 AnchorMax) GetAnchors(Rect safeArea, Vector2Int screenSize)
        {
            if (screenSize.x <= 0 || screenSize.y <= 0)
            {
                return (Vector2.zero, Vector2.one);
            }

            Vector2 size = screenSize;
            Vector2 anchorMin = new Vector2(Mathf.Clamp01(safeArea.xMin / size.x), Mathf.Clamp01(safeArea.yMin / size.y));
            Vector2 anchorMax = new Vector2(Mathf.Clamp01(safeArea.xMax / size.x), Mathf.Clamp01(safeArea.yMax / size.y));
            return (anchorMin, anchorMax);
        }

        #endregion
    }
}
