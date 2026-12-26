using System;
using System.Collections.Generic;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Rules
{
    /// <summary>
    /// What brought tonight's points, into NightState.PointsBySource (#154): the stone, the falling wolfbots, or a peg type. For the
    /// night's summary; nothing in the game depends on it.
    ///  - A wolfbot's points go to what knocked it loose: the stone itself, another wolfbot's ball (NightState.FromWolfbots), the Bomb that threw
    ///    it, or the Splitter whose piece hit it. Its warning line bonus goes the same way.
    ///  - A peg's own score and mult go to the peg type. A plain hold's points go to whatever touched it.
    ///  - A chain is worth score × mult × hour. Each source is credited with its score, and with its mult on the whole chain's score, so a
    ///    Bouncy peg that only adds mult gets what that mult was worth. The parts always add up to the chain's result.
    /// The end-of-night sweep isn't a throw's doing: it is in nobody's share.
    /// </summary>
    public sealed class PointsTally
    {

        private const string Weapon = "";      // inside a chain: its own stone, named when the chain closes

        private sealed class Part { public int Score; public double Mult; }
        private sealed class Chain { public string Weapon; public readonly SortedDictionary<string, Part> Parts = new SortedDictionary<string, Part>(StringComparer.Ordinal); }

        private readonly EventBus _bus;
        private readonly NightState _state;
        private readonly Dictionary<GameId, Chain> _chains = new Dictionary<GameId, Chain>();
        private readonly Dictionary<GameId, string> _explosions = new Dictionary<GameId, string>(), _pieces = new Dictionary<GameId, string>();
        private readonly Dictionary<GameId, string> _knockedBy = new Dictionary<GameId, string>();     // robot → source
        private readonly Dictionary<GameId, ChainGained> _waiting = new Dictionary<GameId, ChainGained>();

        public PointsTally(EventBus bus, NightState state)
        {
            _bus = bus; _state = state;
            _bus.Subscribe<ThrowReleased>(OnThrow);
            _bus.Subscribe<StonePieceLaunched>(OnPiece);
            _bus.Subscribe<BombExploded>(OnBomb);
            _bus.Subscribe<WallReacted>(OnWall);
            _bus.Subscribe<RobotLostGrip>(OnLostGrip);
            _bus.Subscribe<ChainGained>(OnGained);
            _bus.Subscribe<ChainScored>(OnScored);
        }

        public void Dispose()
        {
            _bus.Unsubscribe<ThrowReleased>(OnThrow);
            _bus.Unsubscribe<StonePieceLaunched>(OnPiece);
            _bus.Unsubscribe<BombExploded>(OnBomb);
            _bus.Unsubscribe<WallReacted>(OnWall);
            _bus.Unsubscribe<RobotLostGrip>(OnLostGrip);
            _bus.Unsubscribe<ChainGained>(OnGained);
            _bus.Unsubscribe<ChainScored>(OnScored);
        }

        private void OnThrow(ThrowReleased e) => Of(e.Chain).Weapon = e.Weapon;
        private void OnPiece(StonePieceLaunched e) => _pieces[e.Piece] = PegAt(e.Socket) ?? Weapon;
        private void OnBomb(BombExploded e) => _explosions[e.Explosion] = e.PegId;
        // What a wall did with its peg (#149: fire, splinters, bricks) knocks in the peg's name.
        private void OnWall(WallReacted e) => _explosions[e.Source] = e.PegId;

        // ChainTracker hears this first and publishes the wolfbot's points from inside it, so they are usually already waiting here.
        private void OnLostGrip(RobotLostGrip e)
        {
            string source = Weapon;
            if (e.Cause.Kind == CauseKind.RobotBall) source = NightState.FromWolfbots;
            else if (e.Cause.Kind == CauseKind.Peg) source = _explosions.TryGetValue(e.Cause.Source, out var peg) && !string.IsNullOrEmpty(peg) ? peg : NightState.FromWolfbots;
            else if (_pieces.TryGetValue(e.Cause.Source, out var splitter)) source = splitter;
            _knockedBy[e.Robot] = source;
            if (!_waiting.TryGetValue(e.Robot, out var gain)) return;
            _waiting.Remove(e.Robot);
            Add(gain, source);
        }

        private void OnGained(ChainGained e)
        {
            switch (e.Cause)
            {
                case ChainGainCause.Stone: Add(e, Weapon); break;
                case ChainGainCause.Peg: Add(e, PegAt(e.Socket) ?? Toucher(e.Source)); break;
                case ChainGainCause.PlainPeg: Add(e, PegAt(e.Socket) ?? Toucher(e.Source)); break;
                default:
                    if (_knockedBy.TryGetValue(e.Source, out var source)) Add(e, source);
                    else _waiting[e.Source] = e;
                    break;
            }
        }

        // A falling wolfbot, a Splitter's piece, or the stone.
        private string Toucher(GameId hitter) => _knockedBy.ContainsKey(hitter) ? NightState.FromWolfbots : _pieces.TryGetValue(hitter, out var splitter) ? splitter : Weapon;

        private string PegAt(int socket) =>
            socket >= 0 && socket < _state.Sockets.Length && !_state.Sockets[socket].IsEmpty ? _state.Sockets[socket].PegId : null;

        private Chain Of(ChainId id)
        {
            if (!_chains.TryGetValue(id.Id, out var chain)) _chains[id.Id] = chain = new Chain();
            return chain;
        }

        private void Add(ChainGained e, string source)
        {
            var parts = Of(e.Chain).Parts;
            if (!parts.TryGetValue(source, out var part)) parts[source] = part = new Part();
            part.Score = ScoreMath.AddClamped(part.Score, e.ScoreAdded);
            part.Mult += e.MultAdded;
        }

        private void OnScored(ChainScored e)
        {
            if (!_chains.TryGetValue(e.Chain.Id, out var chain)) return;
            _chains.Remove(e.Chain.Id);
            double score = 0, all = 0;
            foreach (var part in chain.Parts.Values) score += part.Score;
            foreach (var part in chain.Parts.Values) all += part.Score + score * part.Mult;
            if (all <= 0 || e.Total <= 0) return;
            // Rounded along the running sum, so the parts add up to exactly the chain's result.
            double sum = 0;
            int given = 0;
            foreach (var entry in chain.Parts)
            {
                sum += entry.Value.Score + score * entry.Value.Mult;
                int upTo = (int)Math.Min(e.Total, Math.Round(e.Total * (sum / all)));
                string id = entry.Key == Weapon ? chain.Weapon : entry.Key;
                int points = upTo - given;
                given = upTo;
                if (points <= 0 || string.IsNullOrEmpty(id)) continue;
                _state.PointsBySource.TryGetValue(id, out int now);
                _state.PointsBySource[id] = ScoreMath.AddClamped(now, points);
            }
        }
    }
}
