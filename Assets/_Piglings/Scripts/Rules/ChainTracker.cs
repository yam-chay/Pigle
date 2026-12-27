using System.Collections.Generic;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Rules
{
    /// <summary>
    /// Turns raw events into chain results. A chain stays open while its throwable or any robot it knocked loose is still in
    /// play; when the last one is removed, ChainClosed fires.
    ///
    /// Scoring (M10.S, ScoreCurve): each chain keeps a SCORE and a MULT. Every score gain goes into the night's score at
    /// once, raw (the bar moves all the time); at the close the result (score × mult × hour) arrives as the remainder —
    /// the mult lands as one jump. Each gain is published as ChainGained; the close as ChainClosed then ChainScored.
    /// </summary>
    public sealed class ChainTracker
    {
        private sealed class Open
        {
            public readonly HashSet<GameId> InPlay = new HashSet<GameId>();
            public int Dropped;
            public int MaxDepth;            // the deepest depth reached so far (0 = only the stone's own victims, or none)
            public int Score;               // raw: already in the night's score
            public float Mult = 1f;
            public int Hour;                // the hour its stone was thrown in (views colour by it)
            public float HourMultiplier;    // fixed at the throw, applied at the close

            // The thrown stones of this chain still flying: the original and any Splitter pieces (InPlay holds robots too).
            public readonly HashSet<GameId> Stones = new HashSet<GameId>();

            // ONE MORE (#164): the stones that joined it later and how deep their own hits are; when it was thrown, to find the newest.
            public readonly Dictionary<GameId, int> JoinedAt = new Dictionary<GameId, int>();
            public int Joined, Order;

            // How deep each robot of this chain is (a Bomb set off by its ball knocks robots one deeper).
            public readonly Dictionary<GameId, int> Depths = new Dictionary<GameId, int>();

            // The robots whose warning line bonus is already in: once each.
            public readonly HashSet<GameId> LinePaid = new HashSet<GameId>();

            // When each stone / ball last scored on each plain hold (the caller's clock): the cooldown between contacts.
            public readonly Dictionary<(int socket, GameId hitter), float> Touched = new Dictionary<(int, GameId), float>();
        }

        private readonly EventBus _bus;
        private readonly NightState _state;
        private ScoreCurve _curve;   // replaced only before the night begins (Prepare)
        private readonly Dictionary<GameId, Open> _open = new Dictionary<GameId, Open>();
        private int _joinsPerChain;  // ONE MORE: stones that may join a chain; 0 = every throw starts its own

        public int OpenChainCount => _open.Count;
        /// <summary>The chains still in play right now (ids).</summary>
        public IEnumerable<GameId> OpenChains => _open.Keys;
        public ScoreCurve Curve => _curve;

        public ChainTracker(EventBus bus, NightState state, ScoreCurve curve = null)
        {
            _bus = bus; _state = state; _curve = curve ?? new ScoreCurve();
            _bus.Subscribe<ThrowReleased>(OnThrow);
            _bus.Subscribe<StoneJoinedChain>(OnJoined);
            _bus.Subscribe<RobotLostGrip>(OnLostGrip);
            _bus.Subscribe<RobotHitPastLine>(OnHitPastLine);
            _bus.Subscribe<RobotRemoved>(OnRobotRemoved);
            _bus.Subscribe<ThrowableRemoved>(OnThrowableRemoved);
            _bus.Subscribe<StonePieceLaunched>(OnPieceLaunched);
            _bus.Subscribe<WallPieceLaunched>(OnWallPiece);
            _bus.Subscribe<WallPieceRemoved>(OnWallPieceRemoved);
        }

        public void Dispose()
        {
            _bus.Unsubscribe<ThrowReleased>(OnThrow);
            _bus.Unsubscribe<StoneJoinedChain>(OnJoined);
            _bus.Unsubscribe<RobotLostGrip>(OnLostGrip);
            _bus.Unsubscribe<RobotHitPastLine>(OnHitPastLine);
            _bus.Unsubscribe<RobotRemoved>(OnRobotRemoved);
            _bus.Unsubscribe<ThrowableRemoved>(OnThrowableRemoved);
            _bus.Unsubscribe<StonePieceLaunched>(OnPieceLaunched);
            _bus.Unsubscribe<WallPieceLaunched>(OnWallPiece);
            _bus.Unsubscribe<WallPieceRemoved>(OnWallPieceRemoved);
        }

        /// <summary>
        /// The day phase picked another night: score with that night's curve from now on. Refused (false) while a chain is open —
        /// a chain is scored with one curve from throw to close.
        /// </summary>
        /// <param name="joinsPerChain">ONE MORE (#164): how many later stones may join a chain that is still falling. 0 = none.</param>
        public bool Prepare(ScoreCurve curve, int joinsPerChain = 0)
        {
            if (_open.Count > 0) return false;
            _joinsPerChain = joinsPerChain;
            _curve = curve ?? new ScoreCurve();
            return true;
        }

        /// <summary>Is this chain still in play? (A swept robot falls with ChainId.None, which never is.)</summary>
        public bool IsOpen(ChainId chain) => !chain.IsNone && _open.ContainsKey(chain.Id);

        /// <summary>
        /// ONE MORE (#164): the chain a stone thrown now would join: the newest one with a wolfbot still falling and room for another stone.
        /// <paramref name="depth"/>: how deep the stone's own hits will be. False = it starts a chain of its own.
        /// </summary>
        public bool CanJoin(out ChainId chain, out int depth)
        {
            chain = ChainId.None;
            depth = 0;
            int newest = -1;
            if (_joinsPerChain <= 0) return false;
            foreach (var entry in _open)
            {
                var c = entry.Value;
                if (c.Joined >= _joinsPerChain || c.Order <= newest || !AnyFalling(c)) continue;
                newest = c.Order;
                chain = new ChainId(entry.Key);
                depth = c.MaxDepth;
            }
            return newest >= 0;
        }

        private static bool AnyFalling(Open c)
        {
            foreach (var body in c.InPlay) if (c.Depths.ContainsKey(body)) return true;
            return false;
        }

        /// <summary>How deep this stone's own hits are: 0, or more for one that joined its chain later (and its pieces).</summary>
        public int StoneDepth(ChainId chain, GameId stone) =>
            !chain.IsNone && _open.TryGetValue(chain.Id, out var c) && c.JoinedAt.TryGetValue(stone, out int d) ? d : 0;

        /// <summary>How many stones of this chain are flying right now (the original and any pieces). 0 if it isn't open.</summary>
        public int StonesInFlight(ChainId chain) =>
            !chain.IsNone && _open.TryGetValue(chain.Id, out var c) ? c.Stones.Count : 0;

        /// <summary>How many robots this chain has knocked loose so far (its running count), or 0 if it isn't open.</summary>
        public int DroppedIn(ChainId chain) =>
            !chain.IsNone && _open.TryGetValue(chain.Id, out var c) ? c.Dropped : 0;

        /// <summary>A robot's depth in this chain (from its RobotLostGrip), or -1 if it isn't one of the chain's robots.</summary>
        public int DepthOf(ChainId chain, GameId robot) =>
            !chain.IsNone && _open.TryGetValue(chain.Id, out var c) && c.Depths.TryGetValue(robot, out int d) ? d : -1;

        /// <summary>
        /// A stone or ball of this chain touched a plain hold (an empty socket or a Plain peg): + its score every contact —
        /// but the same hitter on the same hold scores again only after PlainHoldCooldown seconds.
        /// <paramref name="time"/> is the caller's clock (Rules can't keep time; NightSession passes Time.time).
        /// <paramref name="score"/>: a Plain peg's own value; below 0 = the curve's PlainPegScore (an empty socket).
        /// False = nothing added (not an open chain, or still cooling down).
        /// </summary>
        public bool TouchPlain(ChainId chain, int socket, GameId hitter, float time, int score = -1)
        {
            if (chain.IsNone || !_open.TryGetValue(chain.Id, out var c)) return false;
            if (c.Touched.TryGetValue((socket, hitter), out float last) && time - last < _curve.PlainHoldCooldown) return false;
            c.Touched[(socket, hitter)] = time;
            Gain(chain, c, ChainGainCause.PlainPeg, hitter, socket, score < 0 ? _curve.PlainPegScore : score, 0f, DepthOfHitter(c, hitter));
            return true;
        }

        /// <summary>
        /// A special peg triggered for this chain: + its score value and its mult bonus (each per level, PegType). Returns
        /// the chain's mult now (1 if not open).
        /// </summary>
        public float AddPegGain(ChainId chain, int socket, GameId hitter, int score, float mult)
        {
            if (chain.IsNone || !_open.TryGetValue(chain.Id, out var c)) return 1f;
            Gain(chain, c, ChainGainCause.Peg, hitter, socket, score, mult, DepthOfHitter(c, hitter));
            return c.Mult;
        }

        // A ball's depth in its chain; a stone (or piece, or anything unknown) is 0.
        private static int DepthOfHitter(Open c, GameId hitter) => c.Depths.TryGetValue(hitter, out int d) || c.JoinedAt.TryGetValue(hitter, out d) ? d : 0;

        // A piece joins its parent's chain: the chain now waits for it too. It's not a throw: no stone base.
        private void OnPieceLaunched(StonePieceLaunched e)
        {
            if (!_open.TryGetValue(e.Chain.Id, out var c)) return;
            c.InPlay.Add(e.Piece);
            c.Stones.Add(e.Piece);
            if (c.JoinedAt.TryGetValue(e.Parent, out int depth)) c.JoinedAt[e.Piece] = depth;
        }

        // A splinter or a brick (#149) still flying can knock robots loose, so the chain waits for it. Not a stone: it doesn't
        // take a Splitter's room, and it scores nothing itself.
        private void OnWallPiece(WallPieceLaunched e)
        {
            if (!e.Chain.IsNone && _open.TryGetValue(e.Chain.Id, out var c)) c.InPlay.Add(e.Piece);
        }

        private void OnWallPieceRemoved(WallPieceRemoved e) => Release(e.Chain, e.Piece);

        private void OnThrow(ThrowReleased e)
        {
            var c = new Open();
            c.InPlay.Add(e.Throwable);
            c.Stones.Add(e.Throwable);
            // Fixed at the throw: a chain scores at the hour it was thrown in, even if the next hour starts (in a
            // placement round) while it's still falling.
            c.Hour = _state.Hour;
            c.HourMultiplier = _curve.HourMultiplier(_state.Hour - 1);
            c.Order = _state.ThrowsUsed;
            _open[e.Chain.Id] = c;
            _state.ThrowsUsed++;
            Gain(e.Chain, c, ChainGainCause.Stone, e.Throwable, -1, _curve.StoneBase, 0f);
        }

        // Another stone in the same chain: its base adds to the SCORE, so the chain's mult and hour count for it too.
        private void OnJoined(StoneJoinedChain e)
        {
            _state.ThrowsUsed++;
            if (!_open.TryGetValue(e.Chain.Id, out var c)) return;
            c.InPlay.Add(e.Throwable);
            c.Stones.Add(e.Throwable);
            c.JoinedAt[e.Throwable] = e.Depth;
            c.Joined++;
            Gain(e.Chain, c, ChainGainCause.Stone, e.Throwable, -1, _curve.StoneBase, 0f, e.Depth);
        }

        private void OnLostGrip(RobotLostGrip e)
        {
            if (!_open.TryGetValue(e.Chain.Id, out var c)) return;
            c.InPlay.Add(e.Robot);
            int depth = e.Cause.Depth;
            c.Depths[e.Robot] = depth;
            c.Dropped++;
            _state.RobotsDropped++;

            // A new depth level adds mult — once per level reached, so going wide never does.
            float mult = 0f;
            if (depth > c.MaxDepth)
            {
                mult = _curve.MultPerNewDepth * (depth - c.MaxDepth);
                c.MaxDepth = depth;
            }
            Gain(e.Chain, c, ChainGainCause.Wolf, e.Robot, -1, _curve.RobotValue(), mult, depth);
        }

        // The bonus goes into SCORE, not MULT: mult belongs to depth. So it is worth most as the top of a long fall, which is
        // what the player let the wolfbot climb for.
        private void OnHitPastLine(RobotHitPastLine e)
        {
            // Only a robot this chain knocked loose, and only once.
            if (!_open.TryGetValue(e.Chain.Id, out var c) || !c.Depths.TryGetValue(e.Robot, out int depth) || !c.LinePaid.Add(e.Robot)) return;
            int bonus = _curve.LineBonus(e.Share);
            if (bonus <= 0) return;
            Gain(e.Chain, c, ChainGainCause.Line, e.Robot, -1, bonus, 0f, depth);
            _bus.Publish(new LineBonusPaid(e.Chain, e.Robot, bonus, e.Share, e.X, e.Y));
        }

        // The one place a chain grows: the raw score goes into the night's score now; the mult waits for the close.
        private void Gain(ChainId chain, Open c, ChainGainCause cause, GameId source, int socket, int score, float mult, int depth = 0)
        {
            if (score < 0) score = 0;
            if (mult < 0f) mult = 0f;
            if (score == 0 && mult == 0f) return;
            c.Score = ScoreMath.AddClamped(c.Score, score);
            c.Mult += mult;
            _state.Score = ScoreMath.AddClamped(_state.Score, score);
            _bus.Publish(new ChainGained(chain, cause, source, socket, score, mult, c.Score, c.Mult, c.Hour, c.HourMultiplier, depth));
        }

        private void OnRobotRemoved(RobotRemoved e)
        {
            // Breaches are counted by NightReferee on RobotBreached; a removal only releases its chain here.
            Release(e.Chain, e.Robot);
        }

        private void OnThrowableRemoved(ThrowableRemoved e)
        {
            if (!e.Chain.IsNone && _open.TryGetValue(e.Chain.Id, out var c)) c.Stones.Remove(e.Throwable);
            Release(e.Chain, e.Throwable);
        }

        private void Release(ChainId chain, GameId member)
        {
            if (chain.IsNone || !_open.TryGetValue(chain.Id, out var c)) return;
            c.InPlay.Remove(member);
            if (c.InPlay.Count > 0) return;

            _open.Remove(chain.Id);
            if (c.Dropped > _state.LongestChain) _state.LongestChain = c.Dropped;
            if (c.MaxDepth > _state.DeepestChain) _state.DeepestChain = c.MaxDepth;
            // One chain's robots with its own depth (the post-run's "biggest chain"); a tie goes to the deeper one.
            if (c.Dropped > _state.BiggestChainRobots || (c.Dropped == _state.BiggestChainRobots && c.Dropped > 0 && c.MaxDepth > _state.BiggestChainDepth))
            {
                _state.BiggestChainRobots = c.Dropped;
                _state.BiggestChainDepth = c.MaxDepth;
            }

            // The mult lands: the result, less the raw score already counted, goes in as one jump.
            int total = _curve.Result(c.Score, c.Mult, c.HourMultiplier);
            int remainder = total > c.Score ? total - c.Score : 0;
            _state.Score = ScoreMath.AddClamped(_state.Score, remainder);
            _bus.Publish(new ChainClosed(chain, c.Dropped, c.MaxDepth));
            _bus.Publish(new ChainScored(chain, c.Dropped, c.MaxDepth, total, c.Hour, c.Score, c.Mult, c.HourMultiplier, remainder));
        }
    }
}
