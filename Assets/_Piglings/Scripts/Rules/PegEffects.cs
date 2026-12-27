using System.Collections.Generic;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Rules
{
    /// <summary>What a peg hit did, for the Simulation to act on (the physics part). The Rules have already published the facts.</summary>
    public enum PegOutcome
    {
        None,      // a plain hold or peg (it may have added to the chain's score), a stone / ball already boosted here, night over
        Bounced,   // a Bouncy peg gave the chain its mult bonus
        Split,     // a Splitter needle splits the stone: launch NewPieces more from it (StoneSplit published)
        Exploded,  // a Bomb went off: knock the climbing robots in its radius loose (BombExploded published)
        Flipped,   // a gravity peg flips the hitter's gravity until the golden line (PegGravityFlipped published)
    }

    public readonly struct PegHitResult
    {
        public readonly PegOutcome Outcome;
        public readonly int NewPieces;       // Split: how many stones to launch from the one that hit (it keeps flying too)
        public readonly GameId Explosion;    // Exploded: the hitter to attribute the knocks to (Attribution.FromPeg)
        public readonly int VictimDepth;     // Exploded: how deep its victims are

        public readonly WallAnswer Wall;     // what the wall adds to it (#149); default = nothing

        public PegHitResult(PegOutcome outcome, int newPieces = 0, GameId explosion = default, int victimDepth = 0, WallAnswer wall = default)
        {
            Outcome = outcome; NewPieces = newPieces; Explosion = explosion; VictimDepth = victimDepth; Wall = wall;
        }

        public PegHitResult With(WallAnswer wall) => new PegHitResult(Outcome, NewPieces, Explosion, VictimDepth, wall);

        public static readonly PegHitResult None = new PegHitResult(PegOutcome.None);
    }

    /// <summary>
    /// What holds and placed pegs do when something hits them. The Simulation reports every hit of a flying stone or a
    /// falling ball on a hold (NightSession.HitPeg, called by the Hold) and gets back what to do physically; everything that
    /// touches score or state is decided here, and published as facts.
    ///
    /// - A plain hold (an empty socket) or a Plain peg: + the plain-peg score to the hitter's chain on every contact, with a
    ///   short cooldown per hold per stone / ball (ChainTracker.TouchPlain, M10.S). A placed peg also publishes PegHit (views may react).
    /// - Every special peg adds its level's mult bonus to the chain when it triggers (PegType.MultBonusAt; 0 = none):
    /// - Bouncy: a stone or a falling ball bouncing off it triggers it, once per peg per stone / ball (Bouncy +1 by level).
    /// - Splitter: a thrown stone (or piece) becomes PiecesAt(level) stones — it keeps flying and the Simulation launches
    ///   the rest from it, in the same chain. Once per needle per stone (a new piece counts as already split at its
    ///   needle), and never more than MaxStonesPerThrow of one throw in flight: a split is cut short to fit. Robot balls
    ///   never split.
    /// - Bomb: a stone or a falling ball sets it off — if it's charged, the night is Running (during PegPlacement it's a
    ///   plain hold and keeps its charge) and the trigger is in an open chain. The explosion is its own hitter (a new
    ///   GameId), its victims 1 deep from a stone, the ball's depth + 1 from a ball. Then it's spent for CooldownAt(level)
    ///   seconds of Running time (Advance), a plain hold until PegRecharged.
    /// - Gravity: a stone or a falling ball falls up until the golden line (or its limits: GravityRestored). Once per peg per
    ///   stone / ball, and MaxLiftsPerChain bodies per peg per chain: without the second limit a lifted ball knocks new robots
    ///   loose, each gets its own lifts, and the chain feeds itself while the wall keeps spawning. A body that is already
    ///   going up isn't flipped back, and doesn't use the peg up. One at or above the line isn't flipped. In all these the peg
    ///   scores like a plain hold, so it's never worth less than the hold it replaced. A Splitter's piece goes on as its
    ///   stone was: going up if it was, and not lifted again by the pegs that already lifted it. It calls no other peg: it
    ///   feeds them by moving bodies into them.
    ///
    /// - The wall under the peg (#149, WallRule) can add to it: when its partner peg fires there, or is only touched if the rule
    ///   says so. A burning floor's victims belong to the bomb's explosion; thrown pieces are a hitter of their own, as deep as a
    ///   bomb's victims would be. Pieces set off no peg and score on no hold: they only knock wolfbots loose, so no wall can feed
    ///   itself. A peg that fired only for its wall (a wolfbot on a needle) triggers like any other: its score, its mult, its mastery.
    ///
    /// The peg's type and level come from NightState.Sockets (the board, written by NightReferee), never from the caller.
    /// Construct after ChainTracker and NightReferee.
    /// </summary>
    public sealed class PegEffects
    {
        private readonly EventBus _bus;
        private readonly NightState _state;
        private readonly ChainTracker _chains;
        private PegSetup _pegs;              // replaced only before the night begins (Prepare)
        private readonly IdAllocator _ids;   // the night's, shared with the Simulation: an explosion is a hitter like any other

        // Bouncy: (socket, stone / ball) pairs that already gave their bonus. The same peg can't boost a hitter twice.
        private readonly HashSet<(int socket, GameId hitter)> _bounced = new HashSet<(int, GameId)>();

        // Splitter: (socket, stone) pairs that already split there (and new pieces at their needle). Once per needle.
        private readonly HashSet<(int socket, GameId stone)> _split = new HashSet<(int, GameId)>();

        // Gravity: (socket, stone / ball) pairs that peg already lifted, and the bodies going up right now.
        private readonly HashSet<(int socket, GameId hitter)> _flipped = new HashSet<(int, GameId)>();
        private readonly HashSet<GameId> _goingUp = new HashSet<GameId>();
        private readonly Dictionary<(int socket, GameId chain), int> _lifts = new Dictionary<(int, GameId), int>();   // forgotten when the chain closes

        // Walls: (socket, stone / ball) pairs a wall already answered, and how often it did in each chain.
        private readonly HashSet<(int socket, GameId hitter)> _answered = new HashSet<(int, GameId)>();
        private readonly Dictionary<(int socket, GameId chain), int> _answers = new Dictionary<(int, GameId), int>();

        // SECOND WIND (#164): a chain of this many wolfbots makes every used peg ready again, once a chain. 0 = never.
        private int _readyAgainAt;
        private readonly HashSet<GameId> _readied = new HashSet<GameId>();

        public PegEffects(EventBus bus, NightState state, ChainTracker chains, PegSetup pegs, IdAllocator ids, int readyAgainAt = 0)
        {
            _readyAgainAt = readyAgainAt;
            _bus = bus; _state = state; _chains = chains; _pegs = pegs ?? new PegSetup(); _ids = ids;
            _bus.Subscribe<RobotLostGrip>(OnLostGrip);
            _bus.Subscribe<RobotRemoved>(OnRobotRemoved);
            _bus.Subscribe<StonePieceLaunched>(OnPieceLaunched);
            _bus.Subscribe<ThrowableRemoved>(OnThrowableRemoved);
            _bus.Subscribe<GravityRestored>(OnGravityRestored);
            _bus.Subscribe<ChainClosed>(OnChainClosed);
        }

        public void Dispose()
        {
            _bus.Unsubscribe<RobotLostGrip>(OnLostGrip);
            _bus.Unsubscribe<RobotRemoved>(OnRobotRemoved);
            _bus.Unsubscribe<StonePieceLaunched>(OnPieceLaunched);
            _bus.Unsubscribe<ThrowableRemoved>(OnThrowableRemoved);
            _bus.Unsubscribe<GravityRestored>(OnGravityRestored);
            _bus.Unsubscribe<ChainClosed>(OnChainClosed);
        }

        /// <summary>The day phase changed the shelf or the night: the same setup NightReferee.Prepare got. Before the night only.</summary>
        public void Prepare(PegSetup pegs, int readyAgainAt = 0)
        {
            if (_state.Phase != NightPhase.Dusk) return;
            _pegs = pegs ?? new PegSetup();
            _readyAgainAt = readyAgainAt;
        }

        /// <summary>
        /// Something hit the hold / peg in this socket. Returns what the Simulation should do about it.
        /// <paramref name="time"/>: the caller's clock (Time.time), for the plain holds' cooldown.
        /// <paramref name="belowLine"/>: the hitter is below the golden line (only a gravity peg asks).
        /// </summary>
        /// <param name="wall">The rule of the wall this hold is on (default: none).</param>
        public PegHitResult Hit(int socket, PegHitter hitter, GameId hitterId, ChainId chain, float time = 0f, bool belowLine = true,
                                WallRule wall = default)
        {
            var result = Fire(socket, hitter, hitterId, chain, time, belowLine);
            return wall.IsOn ? Answer(result, socket, hitter, hitterId, chain, wall) : result;
        }

        private PegHitResult Answer(PegHitResult result, int socket, PegHitter hitter, GameId hitterId, ChainId chain, WallRule wall)
        {
            if (_state.Ended || socket < 0 || socket >= _state.Sockets.Length || !_chains.IsOpen(chain)) return result;
            var placed = _state.Sockets[socket];
            var type = placed.IsEmpty ? null : _pegs.Find(placed.PegId);
            if (type == null || type.Effect != wall.Partner) return result;

            bool fired = result.Outcome != PegOutcome.None;
            if (!fired && !wall.AnyTouch) return result;
            bool first = _answered.Add((socket, hitterId));
            if (!fired && !first) return result;   // a ball rattling on the needle

            _answers.TryGetValue((socket, chain.Id), out int times);
            if (wall.MaxPerChain > 0 && times >= wall.MaxPerChain) return result;
            int depth = VictimDepth(hitter, hitterId, chain);
            if (depth < 0) return result;
            _answers[(socket, chain.Id)] = times + 1;

            if (!fired) _chains.AddPegGain(chain, socket, hitterId, System.Math.Max(0, type.ScoreValueAt(placed.Level)), type.MultBonusAt(placed.Level));
            var source = result.Outcome == PegOutcome.Exploded ? result.Explosion : _ids.Next();
            _bus.Publish(new WallReacted(socket, wall.Reaction, placed.PegId, placed.Level, chain, source, hitter, hitterId, depth, !fired));
            return result.With(new WallAnswer(wall.Reaction, wall.Pieces, source, depth));
        }

        // The stone's own victims are 0 deep (deeper if it joined the chain later); what a peg it set off knocks loose is one link further. A ball passes its own depth
        // + 1. -1 = a ball that isn't one of this chain's robots: nothing to score into.
        private int VictimDepth(PegHitter hitter, GameId hitterId, ChainId chain)
        {
            if (hitter == PegHitter.Stone) return _chains.StoneDepth(chain, hitterId) + 1;
            int ball = _chains.DepthOf(chain, hitterId);
            return ball < 0 ? -1 : ball + 1;
        }

        private PegHitResult Fire(int socket, PegHitter hitter, GameId hitterId, ChainId chain, float time, bool belowLine)
        {
            if (_state.Ended || socket < 0 || socket >= _state.Sockets.Length) return PegHitResult.None;
            var placed = _state.Sockets[socket];
            // A plain hold: only its score (no PegHit — balls rattle through holds all night).
            if (placed.IsEmpty) { _chains.TouchPlain(chain, socket, hitterId, time); return PegHitResult.None; }
            var type = _pegs.Find(placed.PegId);
            var effect = type != null ? type.Effect : PegEffect.Plain;

            _bus.Publish(new PegHit(socket, placed.PegId, placed.Level, effect, hitter, hitterId, chain));

            if (effect == PegEffect.Plain)
            {
                _chains.TouchPlain(chain, socket, hitterId, time, type != null ? type.ScoreValueAt(placed.Level) : -1);
                return PegHitResult.None;
            }
            if (effect == PegEffect.Bouncy) return Bounce(socket, type, placed.Level, hitterId, chain);
            if (effect == PegEffect.Splitter && hitter == PegHitter.Stone) return Split(socket, type, placed.Level, hitterId, chain);
            if (effect == PegEffect.Bomb) return Explode(socket, placed, hitter, hitterId, chain, type);
            if (effect == PegEffect.Gravity) return Flip(socket, type, placed.Level, hitter, hitterId, chain, time, belowLine);
            return PegHitResult.None;
        }

        /// <summary>
        /// Spent bombs count down. Called every frame by NightSession (the Rules can't keep time) with the frame's seconds;
        /// ignored unless the night is Running, so the recharge pauses with the wall during PegPlacement and stops for good
        /// once the night has ended.
        /// </summary>
        public void Advance(float seconds)
        {
            if (_state.Phase != NightPhase.Running || seconds <= 0f) return;
            for (int i = 0; i < _state.Sockets.Length; i++)
            {
                var s = _state.Sockets[i];
                if (!s.IsSpent) continue;
                s.Recharge -= seconds;
                if (s.Recharge > 0f) continue;
                s.Recharge = 0f;
                _bus.Publish(new PegRecharged(i));
            }
        }

        private PegHitResult Explode(int socket, PegSocket placed, PegHitter hitter, GameId trigger, ChainId chain, PegType type)
        {
            // Placing pegs: the wall is frozen, so a bomb is just a hold — and it keeps its charge for when play resumes.
            if (_state.Phase != NightPhase.Running || placed.IsSpent || !_chains.IsOpen(chain)) return PegHitResult.None;

            int depth = VictimDepth(hitter, trigger, chain);
            if (depth < 0) return PegHitResult.None;

            var explosion = _ids.Next();
            placed.Recharge = type.CooldownAt(placed.Level);
            _chains.AddPegGain(chain, socket, trigger, System.Math.Max(0, type.ScoreValueAt(placed.Level)), type.MultBonusAt(placed.Level));
            _bus.Publish(new BombExploded(socket, placed.PegId, placed.Level, chain, explosion, hitter, trigger, depth));
            return new PegHitResult(PegOutcome.Exploded, explosion: explosion, victimDepth: depth);
        }

        private PegHitResult Split(int socket, PegType type, int level, GameId stone, ChainId chain)
        {
            if (!_chains.IsOpen(chain) || _split.Contains((socket, stone))) return PegHitResult.None;
            // Cut short to fit the cap: the stones already flying in this throw count, the one splitting included.
            int room = type.MaxStonesPerThrow - _chains.StonesInFlight(chain);
            int newPieces = System.Math.Min(type.PiecesAt(level) - 1, room);
            if (newPieces <= 0) return PegHitResult.None;

            _split.Add((socket, stone));
            _chains.AddPegGain(chain, socket, stone, System.Math.Max(0, type.ScoreValueAt(level)), type.MultBonusAt(level));
            _bus.Publish(new StoneSplit(socket, chain, stone, newPieces, type.SplitHitsCountForMastery));
            return new PegHitResult(PegOutcome.Split, newPieces);
        }

        private PegHitResult Bounce(int socket, PegType type, int level, GameId hitter, ChainId chain)
        {
            // A ball outside an open chain (the end-of-night sweep) has nothing to score into.
            if (!_chains.IsOpen(chain) || !_bounced.Add((socket, hitter))) return PegHitResult.None;
            float bonus = type.MultBonusAt(level);
            float chainMult = _chains.AddPegGain(chain, socket, hitter, System.Math.Max(0, type.ScoreValueAt(level)), bonus);
            _bus.Publish(new PegBounced(socket, hitter, chain, bonus, chainMult));
            return new PegHitResult(PegOutcome.Bounced);
        }

        private PegHitResult Flip(int socket, PegType type, int level, PegHitter hitter, GameId hitterId, ChainId chain, float time, bool belowLine)
        {
            // A ball outside an open chain (the end-of-night sweep) just falls.
            if (!_chains.IsOpen(chain)) return PegHitResult.None;
            _lifts.TryGetValue((socket, chain.Id), out int lifts);
            bool spent = type.MaxLiftsPerChain > 0 && lifts >= type.MaxLiftsPerChain;
            if (spent || !belowLine || _goingUp.Contains(hitterId) || !_flipped.Add((socket, hitterId)))
            {
                _chains.TouchPlain(chain, socket, hitterId, time);
                return PegHitResult.None;
            }
            _lifts[(socket, chain.Id)] = lifts + 1;
            _goingUp.Add(hitterId);
            _chains.AddPegGain(chain, socket, hitterId, System.Math.Max(0, type.ScoreValueAt(level)), type.MultBonusAt(level));
            _bus.Publish(new PegGravityFlipped(socket, hitter, hitterId, chain));
            return new PegHitResult(PegOutcome.Flipped);
        }

        // ChainTracker heard this first, so the count has this wolfbot in it. Ready again means everything a peg can use up: a bomb's charge, a
        // Bouncy's one bonus and a needle's one split per body, a gravity peg's lifts. Spent only when there was something to give back.
        private void OnLostGrip(RobotLostGrip e)
        {
            if (_readyAgainAt <= 0 || _state.Ended || _readied.Contains(e.Chain.Id) || _chains.DroppedIn(e.Chain) < _readyAgainAt) return;
            bool any = _bounced.Count > 0 || _split.Count > 0 || _flipped.Count > 0 || _lifts.Count > 0;
            foreach (var s in _state.Sockets) any |= s.IsSpent;
            if (!any) return;
            _readied.Add(e.Chain.Id);
            _bounced.Clear();
            _split.Clear();
            _flipped.Clear();
            _lifts.Clear();
            for (int i = 0; i < _state.Sockets.Length; i++)
            {
                if (!_state.Sockets[i].IsSpent) continue;
                _state.Sockets[i].Recharge = 0f;
                _bus.Publish(new PegRecharged(i));
            }
            _bus.Publish(new PegsReadyAgain(e.Chain));
        }

        private void OnGravityRestored(GravityRestored e) => _goingUp.Remove(e.HitterId);

        private void OnChainClosed(ChainClosed e)
        {
            _readied.Remove(e.Chain.Id);
            for (int i = 0; i < _state.Sockets.Length; i++) { _lifts.Remove((i, e.Chain.Id)); _answers.Remove((i, e.Chain.Id)); }
        }

        // A new piece is born at its needle, touching it: it must not split there again on its first contact.
        // It also goes on as its stone was: up, if the stone was going up, and past the gravity pegs that already lifted it
        // (otherwise a Splitter above a gravity peg would give every piece another ride).
        private void OnPieceLaunched(StonePieceLaunched e)
        {
            _split.Add((e.Socket, e.Piece));
            _answered.Add((e.Socket, e.Piece));   // the wall answered its stone there
            if (_goingUp.Contains(e.Parent)) _goingUp.Add(e.Piece);
            for (int i = 0; i < _state.Sockets.Length; i++)
                if (_flipped.Contains((i, e.Parent))) _flipped.Add((i, e.Piece));
        }

        // A removed ball or stone can't hit anything again: forget it, so the sets don't grow all night.
        private void OnRobotRemoved(RobotRemoved e)
        {
            _bounced.RemoveWhere(b => b.hitter == e.Robot);
            _answered.RemoveWhere(a => a.hitter == e.Robot);
            ForgetFlips(e.Robot);
        }

        private void OnThrowableRemoved(ThrowableRemoved e)
        {
            _split.RemoveWhere(s => s.stone == e.Throwable);
            _bounced.RemoveWhere(b => b.hitter == e.Throwable);
            _answered.RemoveWhere(a => a.hitter == e.Throwable);
            ForgetFlips(e.Throwable);
        }

        private void ForgetFlips(GameId hitter)
        {
            _flipped.RemoveWhere(f => f.hitter == hitter);
            _goingUp.Remove(hitter);
        }
    }
}
