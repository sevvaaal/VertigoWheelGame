using Vertigo.Gameplay;

namespace Vertigo.UI
{
    public class BombPopup : PopupView
    {
        #region Overrides

        protected override bool ShouldShow(GameState state)
        {
            return state == GameState.Busted;
        }

        #endregion
    }
}
