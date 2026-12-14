using System;

namespace Vertigo.Core
{
    // Events are structs, so publishing one does not box it. An event that carries a list still allocates that list.
    public interface IEventBus
    {
        void Subscribe<T>(Action<T> handler) where T : struct, IGameEvent;

        void Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent;

        void Publish<T>(T gameEvent) where T : struct, IGameEvent;
    }
}
