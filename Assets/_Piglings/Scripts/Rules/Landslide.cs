using System.Collections.Generic;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Rules
{
    /// <summary>
    /// The oak's LANDSLIDE (#164): the first wolfbot a chain knocks off past the golden line takes the nearest ones with him. Once a chain, so it
    /// can't feed itself (his victims are usually past the line too). Who is near is the Simulation's to know: it answers LandslideStarted inside
    /// the publish. Their fall is credited to his ball, one deeper than he is. Construct after ChainTracker, so his line bonus is paid first.
    /// </summary>
    public sealed class Landslide
    {
        private readonly EventBus _bus;
        private readonly NightState _state;
        private readonly ChainTracker _chains;
        private readonly HashSet<GameId> _slid = new HashSet<GameId>();
        private int _robots;
        private float _reach;

        public Landslide(EventBus bus, NightState state, ChainTracker chains, int robots = 0, float reach = 0f)
        {
            _bus = bus; _state = state; _chains = chains; _robots = robots; _reach = reach;
            _bus.Subscribe<RobotHitPastLine>(OnHitPastLine);
            _bus.Subscribe<ChainClosed>(OnChainClosed);
        }

        public void Dispose()
        {
            _bus.Unsubscribe<RobotHitPastLine>(OnHitPastLine);
            _bus.Unsubscribe<ChainClosed>(OnChainClosed);
        }

        /// <summary>Another build was hung. Before the night only.</summary>
        public void Prepare(int robots, float reach)
        {
            if (_state.Phase != NightPhase.Dusk) return;
            _robots = robots;
            _reach = reach;
        }

        private void OnHitPastLine(RobotHitPastLine e)
        {
            if (_robots <= 0 || _reach <= 0f || _state.Ended || !_chains.IsOpen(e.Chain)) return;
            int depth = _chains.DepthOf(e.Chain, e.Robot);
            if (depth < 0 || !_slid.Add(e.Chain.Id)) return;
            int before = _chains.DroppedIn(e.Chain);
            _bus.Publish(new LandslideStarted(e.Chain, e.Robot, depth, e.X, e.Y, _robots, _reach));
            // Nobody was near: the chain still has its landslide.
            if (_chains.DroppedIn(e.Chain) == before) _slid.Remove(e.Chain.Id);
        }

        private void OnChainClosed(ChainClosed e) => _slid.Remove(e.Chain.Id);
    }
}
