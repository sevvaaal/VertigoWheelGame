using Vertigo.Data;

namespace Vertigo.Gameplay
{
    public interface IGameStateMachine
    {
        GameState Current { get; }

        bool CanSpin { get; }

        bool CanLeave { get; }

        bool CanRestart { get; }

        // Player input: a request in the wrong state returns false and changes nothing.
        bool TryStartSpin();

        bool TryLeave();

        bool TryRestart();

        // Game flow: a call in the wrong state is a bug and throws.
        void ShowResult();

        void FinishResult();

        void Bust();

        void SetZone(ZoneTypeSO zoneType);

        void PublishCurrent();
    }
}
