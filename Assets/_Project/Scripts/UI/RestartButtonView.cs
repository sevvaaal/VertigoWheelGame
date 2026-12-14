using Vertigo.Core;
using Vertigo.Gameplay;

namespace Vertigo.UI
{
    // Restart on the bomb popup and Play Again on the collect popup: both start a new run.
    public class RestartButtonView : ButtonView
    {
        #region Overrides

        protected override void PublishClick(IEventBus eventBus)
        {
            eventBus.Publish(new RestartRequestedEvent());
        }

        protected override bool IsAvailable(GameStateChangedEvent stateChanged)
        {
            return stateChanged.CanRestart;
        }

        #endregion
    }
}
