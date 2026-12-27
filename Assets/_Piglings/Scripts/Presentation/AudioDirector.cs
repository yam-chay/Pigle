using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The game's sound (#109, audio foundation 01). Listens to the night's events and plays the AudioDefinition's cues on
    /// a small pool of AudioSources routed to the mixer's Music / SFX / UI groups. Reads only: it never changes the game.
    ///
    /// Sound follows the physics (P-audio-002): every flying stone and falling ball reports its hits (BodyImpact, with a
    /// strength). Within one frame, a knock (RobotLostGrip) or a peg hit (PegHit) takes the strength of the hit that caused
    /// it — matched by the hitter's id — so a hard throw knocks loud and low, a soft one quiet and high. Hits that caused
    /// nothing (a ball on an empty hold, a stone on the wall) play their surface's own sound if they were strong enough.
    /// That is why sounds are queued while the frame's physics runs and played in LateUpdate: the impact and the knock it
    /// caused arrive in either order.
    ///
    /// Chains rise (P-audio-003): each robot a chain drops plays the next note of that chain's own tune — a climbing contour
    /// and a start note, both dealt round robin — on a pentatonic ladder, capped. The knock's clips are tuned to one note, and
    /// hit strength bends the note only a little (Strength Pitch); the untuned second layer takes the rest. Pegs, hours,
    /// combo tiers and refilled stones rise by level, capped too.
    /// Nothing repeats close together (P-audio-006): clips, second layers and contours each come from a ShuffleBag.
    /// The music never stops while the scene lives (Yam, 2026-12-24, #123): calm in the barn, the night's own tune from the
    /// moment Start night is pressed, each pass handed over under the last one (MusicDecks). It dips under the hits instead.
    /// Voices are limited per cue and in total (AudioVoiceLimiter). Every cue has a tier: while a sound hits, the tiers after it
    /// step back (MixTiers, Docs/Audio/mix.md; in code, because the Web mixer can't duck). Hits sit left or right by where in the
    /// barn they happen; the big moments stay in the middle.
    /// The warning line is a mood, not an alarm (Yam, 2026-12-25, LineTension): the more wolfbots near it, the fuller a low layer
    /// under the night's tune. A rare warning when a breach is really near; a prize sound when one is knocked off from up there.
    /// The chain's big moment happens once, when it ends (Yam, 2026-12-24): at ChainClosed, by the robots it dropped, against
    /// the lighting's combo milestones — below the first nothing, from the first the sting, from the top the big boom, which
    /// grows (volume, a sting layered under it, a deeper duck) with the chain's size up to a cap. Nothing plays mid-chain
    /// but the knocks' rising ladder.
    ///
    /// News is heard one at a time (#182): the hour, the refill, the stolen stone, dawn and the won jingle happen in one frame with something louder, so
    /// each waits its moment (Later). A frame's sounds play most important first, and what starts together never adds up past the room
    /// there is (Headroom): the Web has no limiter.
    /// A slot is a cue nobody chose a clip for yet: it isn't even queued, so what is heard today stays exactly as it is (Has).
    /// The player's own levels, the whole game's and the music's, are read from the save every frame, on top of the mix.
    ///
    /// Time is real time (unscaled): the big combo's freeze stops the game, not the sound.
    /// Wired by Piglings ▸ Audio ▸ 2, which also puts a ButtonSound on every UI button.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private AudioDefinition definition;
        [Tooltip("Optional (campaign scene): the post-run's arrival sound.")]
        [SerializeField] private NightFlow flow;
        [Tooltip("Optional: the combo milestones (e.g. 6, 10) come from the night lighting asset, so sound and light agree on what a big chain is. None = the audio asset's Fallback Milestones.")]
        [SerializeField] private NightLightingDefinition comboDefinition;
        [Tooltip("Optional: pans sounds by where they are on screen.")]
        [SerializeField] private Camera listenerCamera;
        [Tooltip("Optional hooks: the barn's hover, the peg throw, the slice placement.")]
        [SerializeField] private BarnInteraction barn;
        [SerializeField] private PegThrower pegThrower;
        [SerializeField] private SlicePicker slicePicker;
        [Tooltip("Optional: the oak's apples (#164). Wired by its own tool.")]
        [SerializeField] private OakGarden oak;
        [Tooltip("Optional: the wolf's tree (#164). Wired by its own tool.")]
        [SerializeField] private WolfGarden wolfTree;
        [Tooltip("Optional: the wolf on the hill and his tree (#182).")]
        [SerializeField] private WolfHillView hill;
        [Tooltip("Optional: the pegs' shelf in the barn (#182).")]
        [SerializeField] private PegPicker pegPicker;
        [Tooltip("The line's sound: who is climbing, and the roof line they breach at. Without them the line is silent.")]
        [SerializeField] private RobotSpawner spawner;
        [SerializeField] private BarnTopZone roof;
        [Tooltip("Prints every hit's strength to the Console, to calibrate Strength Silent Below / Full At. Off for builds.")]
        [SerializeField] private bool logImpacts;

        // One queued sound. Consume = the impact surface whose strength it takes (None = it isn't a hit).
        private struct Pending
        {
            public SoundId Id; public GameId Hitter; public bool TakesImpact; public ImpactSurface Consume;
            public int Steps; public Tune Tune; public int Level; public float Share; public bool HasX; public float X; public float Due;
            public float Attenuation;            // 0 = full; the chain end's smaller booms and the layered sting are quieter
            public float Deepen;                // 0 = as its tier; else a share its room is multiplied by (a big chain's boom)
            public int Socket;                  // a plain peg's: silent if it is a bomb that goes off in this frame
        }

        // How one chain climbs: its start note and its contour (null = straight up).
        private struct Tune { public int Start; public int[] Degrees; }

        private struct Impact
        {
            public BodyImpact E; public bool Used;
        }

        private readonly List<Pending> _pending = new List<Pending>();
        private readonly List<Pending> _delayed = new List<Pending>();
        private readonly List<Pending> _frame = new List<Pending>();      // what this frame plays, in order
        private readonly List<int> _exploded = new List<int>();           // the sockets whose bomb went off in this frame
        private System.Func<Pending, int> _importance;
        private readonly Headroom _headroom = new Headroom();
        private GameId _slid;                                             // the wolfbot whose landslide began last
        private GameId _caught;                                           // the thief that was caught last
        private readonly List<Impact> _impacts = new List<Impact>();
        private readonly Dictionary<int, ShuffleBag> _bags = new Dictionary<int, ShuffleBag>();   // by voice id: a cue's, or its second layer's
        private readonly Dictionary<GameId, Tune> _tunes = new Dictionary<GameId, Tune>();         // the open chains
        private readonly ShuffleBag _contourBag = new ShuffleBag();
        private readonly ShuffleBag _startBag = new ShuffleBag();
        private readonly MusicDecks _decks = new MusicDecks();
        private readonly System.Random _random = new System.Random();
        private AudioSource[] _voices;
        private AudioSource[] _music;   // one per deck
        private AudioVoiceLimiter _limiter;
        private float[] _baseVolume;   // each voice's volume before the duck
        private int[] _tier;           // each voice's tier; -1 = UI, never stepped back
        private int[] _cueOf;          // what each voice plays (SoundId)
        private float _all = 1f;       // the player's level, × everything
        private float _resumeAt, _resumeCheckAt;   // after a Retry: the second the music goes on from; 0 = nothing to check
        private readonly MixTiers _tiers = new MixTiers();
        private AudioSource[] _tension;        // one per deck, playing along with its tune
        private float _nextAlignAt;
        private readonly LineTension _line = new LineTension();
        private readonly List<float> _heights = new List<float>();
        private float _musicLevel = 1f;        // quieter once the night has ended
        private float _descent = 1f;           // the fade on the way down to the doors
        private float _musicDuck = 1f;         // the dip under the hits
        private float _musicDuckUntil = float.NegativeInfinity;
        private float _musicDuckTo = 1f;
        private MusicMood _mood = MusicMood.None;
        private int _pass;                     // how many times through, since this mood began
        private float _passStartedAt;
        private bool _hasGravityPeg;
        private PegEffect _gravityPeg;
        private float _nextAmbienceAt;
        private FlowState _lastFlow;

        private void Awake()
        {
            if (definition == null) { Debug.LogWarning("audio: no AudioDefinition — silent (Piglings ▸ Audio ▸ 1)", this); enabled = false; return; }
            _voices = new AudioSource[definition.MaxVoices];
            for (int i = 0; i < _voices.Length; i++) _voices[i] = NewSource("Voice " + (i + 1));
            _limiter = new AudioVoiceLimiter(_voices.Length);
            _baseVolume = new float[_voices.Length];
            _tier = new int[_voices.Length];
            _cueOf = new int[_voices.Length];
            _importance = p => { var cue = definition.Cue(p.Id); return cue.bus == AudioBus.Ui ? 0 : (int)cue.tier; };
            _music = new AudioSource[MusicDecks.Count];
            _tension = new AudioSource[MusicDecks.Count];
            for (int i = 0; i < _music.Length; i++)
            {
                _music[i] = NewSource("Music " + (i + 1));
                _music[i].priority = 0;
                _music[i].outputAudioMixerGroup = definition.Group(AudioBus.Music);
                _tension[i] = NewSource("Tension " + (i + 1));
                _tension[i].priority = 16;
                _tension[i].outputAudioMixerGroup = definition.Group(AudioBus.Music);
            }
            // The gravity peg (#120) is made on another branch. By name, so this compiles before it arrives and the peg is heard
            // from the moment it does. Once both are merged: a case in PegSound.
            _hasGravityPeg = System.Enum.TryParse("Gravity", out _gravityPeg);
        }

        private AudioSource NewSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;   // 2D: the pan comes from the screen position (Pan Amount), not from 3D distance
            return s;
        }

        // Start, not Awake: NightSession creates the bus in its Awake.
        private void Start()
        {
            ApplyVolumes();
            Wire(true);
            if (flow != null) _lastFlow = flow.State;
            _nextAmbienceAt = Time.unscaledTime + AmbienceGap();
        }

        private void OnDestroy()
        {
            if (_voices != null) Wire(false);
        }

        private void Wire(bool on)
        {
            if (session != null && session.Bus != null)
            {
                var bus = session.Bus;
                Hook<BodyImpact>(bus, on, OnImpact);
                Hook<ThrowReleased>(bus, on, _ => Queue(SoundId.Throw));
                Hook<StoneJoinedChain>(bus, on, OnJoined);
                Hook<HeavyStoneThrown>(bus, on, OnHeavy);
                Hook<WindUpChanged>(bus, on, OnWindUp);
                Hook<RobotLostGrip>(bus, on, OnLostGrip);
                Hook<PegHit>(bus, on, OnPegHit);
                // The gold peg's bonus: only when it gave one, so a second bounce off the same peg is the spring alone.
                Hook<PegBounced>(bus, on, e => Queue(SoundId.PegBonus, level: Mathf.Max(1, Mathf.RoundToInt(e.MultBonus))));
                Hook<StoneSplit>(bus, on, e => Queue(SoundId.StoneSplit, level: e.NewPieces));
                Hook<BombExploded>(bus, on, e => { _exploded.Add(e.Socket); Queue(SoundId.BombExploded, level: e.Level); });
                Hook<WallReacted>(bus, on, OnWallReacted);
                Hook<PegsReadyAgain>(bus, on, _ => Queue(SoundId.PegsReady));
                Hook<LandslideStarted>(bus, on, e => { _slid = e.Robot; QueueAt(SoundId.Landslide, e.X); });
                Hook<ThiefCaught>(bus, on, e => { _caught = e.Robot; Queue(SoundId.ThiefCaught); });
                Hook<WolfbotTells>(bus, on, e => QueueAt(SoundOf(e.Tell), e.X));
                Hook<PlungerPulled>(bus, on, e => Queue(SoundId.PlungerOff, e.Hitter, ImpactSurface.Robot));
                Hook<PegRecharged>(bus, on, _ => Queue(SoundId.PegRecharged));
                Hook<PegPlaced>(bus, on, e => Queue(SoundId.PegPlaced, level: e.Level));
                Hook<PegMerged>(bus, on, e => Queue(SoundId.PegMerged, level: e.Level));
                Hook<RobotRemoved>(bus, on, e => { if (e.Reason == RemovalReason.HitGround) Queue(SoundId.BallLands); });
                Hook<RobotSwept>(bus, on, _ => Queue(SoundId.RobotSwept));
                Hook<RobotBreached>(bus, on, _ => Queue(SoundId.Breach));
                Hook<StonesChanged>(bus, on, OnStonesChanged);
                Hook<RobotKnocked>(bus, on, OnKnocked);
                Hook<ChainClosed>(bus, on, e => { OnChainClosed(e); _tunes.Remove(e.Chain.Id); });
                Hook<HourReached>(bus, on, e => Later(SoundId.HourReached, BurstDelay + definition.HourDelaySeconds, e.Hour - 1));
                Hook<DawnReached>(bus, on, _ => Later(SoundId.DawnReached, BurstDelay + definition.DawnDelaySeconds));
                Hook<NightEnded>(bus, on, OnNightEnded);
            }
            if (barn != null) { if (on) { barn.HoverStarted += OnBarnHover; barn.Touched += OnBarnTouched; } else { barn.HoverStarted -= OnBarnHover; barn.Touched -= OnBarnTouched; } }
            if (pegThrower != null) { if (on) pegThrower.Thrown += OnPegThrown; else pegThrower.Thrown -= OnPegThrown; }
            if (oak != null) { if (on) oak.Beat += OnOak; else oak.Beat -= OnOak; }
            if (wolfTree != null) { if (on) wolfTree.Beat += OnWolfTree; else wolfTree.Beat -= OnWolfTree; }
            if (hill != null) { if (on) hill.Beat += OnHill; else hill.Beat -= OnHill; }
            if (pegPicker != null)
            {
                if (on) { pegPicker.Picked += OnPegPicked; pegPicker.TakenBack += OnPegTakenBack; pegPicker.Rejected += OnPegRefused; }
                else { pegPicker.Picked -= OnPegPicked; pegPicker.TakenBack -= OnPegTakenBack; pegPicker.Rejected -= OnPegRefused; }
            }
            if (slicePicker != null) { if (on) slicePicker.SliceChanged += OnSliceChanged; else slicePicker.SliceChanged -= OnSliceChanged; }
        }

        // Lambdas are kept per type so Unsubscribe removes the very delegate Subscribe added.
        private readonly Dictionary<System.Type, System.Delegate> _hooks = new Dictionary<System.Type, System.Delegate>();

        private void Hook<T>(EventBus bus, bool on, System.Action<T> handler)
        {
            if (on) { _hooks[typeof(T)] = handler; bus.Subscribe(handler); }
            else if (_hooks.TryGetValue(typeof(T), out var h)) bus.Unsubscribe((System.Action<T>)h);
        }

        // The wolf's tree (#164) has the oak's sounds: the same moves, on the other side.
        private void OnWolfTree(WolfTreeBeat beat)
        {
            switch (beat)
            {
                case WolfTreeBeat.Looked: case WolfTreeBeat.Taken: OnOak(OakBeat.Looked); break;
                case WolfTreeBeat.Invited: OnOak(OakBeat.Hung); break;
                case WolfTreeBeat.SentHome: OnOak(OakBeat.TakenBack); break;
                case WolfTreeBeat.Refused: OnOak(OakBeat.Refused); break;
            }
        }

        // Until each has its own, the oak (#164) speaks with sounds the game has: an apple lands like a peg.
        private void OnOak(OakBeat beat)
        {
            switch (beat)
            {
                case OakBeat.Looked: Queue(Or(SoundId.OakLooked, SoundId.UiClick)); break;
                case OakBeat.Hung: Queue(Or(SoundId.OakHung, SoundId.PegThrow)); break;
                case OakBeat.Landed: Queue(Or(SoundId.OakLanded, SoundId.PegPlaced)); break;
                case OakBeat.Planted: Queue(Or(SoundId.OakPlanted, SoundId.PegMerged), level: 2); break;
                case OakBeat.TakenBack: Queue(Or(SoundId.OakTakenBack, SoundId.UiBack)); break;
                case OakBeat.Refused: Queue(Or(SoundId.OakRefused, SoundId.UiHover)); break;
            }
        }

        private void OnHill(WolfBeat beat)
        {
            switch (beat)
            {
                case WolfBeat.Presses: Queue(SoundId.WolfPress); break;
                case WolfBeat.ThrowsRemote: Queue(SoundId.WolfThrowsRemote); break;
                case WolfBeat.Hops: Queue(SoundId.WolfHops); break;
                case WolfBeat.Runs: Queue(SoundId.WolfRuns); break;
                case WolfBeat.Howls: Queue(SoundId.WolfHowls); break;
                case WolfBeat.WolfbotDrops: Queue(SoundId.TreeDrop); break;
            }
        }

        private void OnPegPicked(int _) => Queue(SoundId.PegPicked);
        private void OnPegTakenBack(int _) => Queue(SoundId.PegTakenBack);
        private void OnPegRefused(int _) => Queue(SoundId.PegRefused);
        private void OnBarnHover(BarnSpot _) => Queue(SoundId.UiHover);
        // Everything else in the room opens something and has its own sound; the TIPS sign (#162) only turns over.
        private void OnBarnTouched(BarnSpot spot) { if (spot == BarnSpot.Tips) Queue(Or(SoundId.TipsSign, SoundId.UiClick)); }
        private void OnPegThrown(Vector2 _) => Queue(SoundId.PegThrow);
        private void OnSliceChanged(int _) => Queue(SoundId.SlicePlaced);

        /// <summary>For UI buttons (ButtonSound).</summary>
        public void PlayUiClick() => Queue(SoundId.UiClick);
        public void PlayUiHover() => Queue(SoundId.UiHover);

        /// <summary>Sets the three bus volumes on the mixer from the definition. The player's own levels are not in it: they come on top, every frame.</summary>
        public void ApplyVolumes()
        {
            var mixer = definition != null ? definition.Mixer : null;
            if (mixer == null) return;
            foreach (AudioBus bus in new[] { AudioBus.Music, AudioBus.Sfx, AudioBus.Ui })
            {
                string p = definition.VolumeParameter(bus);
                if (!string.IsNullOrEmpty(p) && !mixer.SetFloat(p, AudioMath.ToDecibels(definition.Volume(bus))))
                    Debug.LogWarning($"audio: the mixer has no exposed parameter '{p}' — expose its group's volume under that name", this);
            }
        }

        // ---------- what happened ----------

        private void OnImpact(BodyImpact e)
        {
            _impacts.Add(new Impact { E = e });
            if (logImpacts) Debug.Log($"[Audio] {e.Kind} on {e.Surface}: strength {e.Strength:0.00}");
        }

        private void OnLostGrip(RobotLostGrip e)
        {
            int steps = definition.ChainPitchBy == ChainPitchBy.Depth ? e.Cause.Depth : session.ChainDropped(e.Chain) - 1;
            Queue(SoundId.Knock, e.Cause.Source, ImpactSurface.Robot, steps, tune: TuneOf(e.Chain));
        }

        // Dealt at the chain's first knock and kept until it closes.
        private Tune TuneOf(ChainId chain)
        {
            if (_tunes.TryGetValue(chain.Id, out var tune)) return tune;
            var contours = definition.ChainContours;
            var starts = definition.ChainStartDegrees;
            if (contours != null && contours.Length > 0) tune.Degrees = contours[_contourBag.Next(contours.Length, _random)].degrees;
            if (starts != null && starts.Length > 0) tune.Start = starts[_startBag.Next(starts.Length, _random)];
            return _tunes[chain.Id] = tune;
        }

        private void OnPegHit(PegHit e)
        {
            var id = PegSound(e.Effect);
            Queue(id, e.HitterId, ImpactSurface.Hold, 0, e.Level, socket: e.Socket);
        }

        private void OnJoined(StoneJoinedChain e)
        {
            // It carries the chain's tune on: the note the next wolfbot would have.
            if (Has(SoundId.OneMore)) Queue(SoundId.OneMore, steps: session.ChainDropped(e.Chain), tune: TuneOf(e.Chain));
            else Queue(SoundId.Throw);
        }

        private void OnHeavy(HeavyStoneThrown e)
        {
            if (!Has(SoundId.HeavyThrow)) return;
            _pending.RemoveAll(p => p.Id == SoundId.Throw);
            Queue(SoundId.HeavyThrow);
        }

        private void OnWindUp(WindUpChanged e)
        {
            if (e.Part == WindUpPart.Starts) Queue(SoundId.WindUpStretch);
            else if (e.Part == WindUpPart.Ready) Queue(SoundId.WindUpReady);
            else Hush(SoundId.WindUpStretch);
        }

        // Straw burns. Wood and brick both throw pieces: which one it is, its partner peg says.
        private void OnWallReacted(WallReacted e)
        {
            var board = session.Board;
            var hold = board != null && e.Socket >= 0 && e.Socket < board.SocketCount ? board.HoldAt(e.Socket) : null;
            if (hold == null || hold.Wall == null) return;
            QueueAt(e.Reaction == WallReaction.Burn ? SoundId.WallBurns : hold.Wall.Combo.partner == PegEffect.Gravity ? SoundId.WallBricks : SoundId.WallSplinters,
                    hold.transform.position.x);
        }

        private static SoundId SoundOf(WolfbotTell tell)
        {
            switch (tell)
            {
                case WolfbotTell.Crouches: return SoundId.JumperCrouch;
                case WolfbotTell.Leaps: return SoundId.JumperLeap;
                case WolfbotTell.Dodges: return SoundId.DodgerLeap;
                default: return SoundId.PathfinderMark;
            }
        }

        // A bomb's body is wood like any peg; its explosion is BombExploded's.
        private SoundId PegSound(PegEffect effect)
        {
            if (_hasGravityPeg && effect == _gravityPeg) return SoundId.PegGravity;
            return effect == PegEffect.Bouncy ? SoundId.PegBouncy : effect == PegEffect.Splitter ? SoundId.PegSplitter : SoundId.PegPlain;
        }

        private void OnStonesChanged(StonesChanged e)
        {
            bool returned = e.Cause == StoneChange.Returned;
            if (returned && Has(SoundId.ThiefCaught)) return;   // his own sound has the stone in it
            if (e.Cause == StoneChange.Stolen) Later(SoundId.StoneStolen, definition.StolenDelaySeconds);
            else if (e.Cause == StoneChange.Added || returned)
                // One rising note per stone, one after another (TASKS M11.T7: the pile's regen pitched per stone).
                for (int i = 0; i < e.Delta; i++)
                    _delayed.Add(new Pending { Id = SoundId.StoneAdded, Level = i + 1, Share = -1f,
                                               Due = Time.unscaledTime + (returned ? 0f : definition.RefillDelaySeconds) + i * definition.RefillStaggerSeconds });
        }

        // Knocked off from above the line: letting it climb paid off, so the drop gets its own answer.
        private void OnKnocked(RobotKnocked e)
        {
            if (e.Y < session.GoldenLineY) return;
            if (e.Robot == _caught && Has(SoundId.ThiefCaught)) return;   // on the roof, but that isn't what he pays for
            _delayed.Add(new Pending { Id = SoundId.HighDrop, Level = 1, Share = 1f, HasX = true, X = e.X, Due = Time.unscaledTime + definition.HighDropDelaySeconds });
        }

        // The line: nothing per wolfbot. How many are near it swells the layer; one about to take the roof is worth one warning.
        private void UpdateLine(float dt, float now)
        {
            float crowd = 0f;
            bool near = false;
            if (spawner != null && session != null && session.State != null && session.State.Phase == NightPhase.Running)
            {
                spawner.ClimbingHeights(_heights);
                float urgent = roof != null ? roof.transform.position.y - definition.UrgentBelowRoof : float.PositiveInfinity;
                foreach (float y in _heights)
                {
                    crowd += LineTension.Weight(y, session.GoldenLineY, definition.TensionReach);
                    near |= y >= urgent;
                }
            }
            _line.Step(crowd, definition.TensionFullAt, definition.TensionRiseSeconds, definition.TensionFallSeconds, dt);
            if (_line.Warn(near, now, definition.UrgentGapSeconds)) Queue(SoundId.DangerWarning);
        }

        // The chain's one big moment, at its end (Yam, 2026-12-24). The milestones are the night lighting asset's (the
        // same numbers as the combo flash), so sound and light agree on what "big" is.
        private void OnChainClosed(ChainClosed e)
        {
            var milestones = comboDefinition != null ? comboDefinition.ComboMilestones : definition.FallbackMilestones;
            int size = ComboMilestones.For(session.ChainSizeOf(e.Chain), milestones, definition.ChainEndCapRobots);   // how big for this night (#185)
            int tier = AudioMath.ChainEndTier(size, milestones);
            if (tier < 0) return;
            if (tier < milestones.Length - 1)
            {
                Queue(SoundId.ComboMilestone, level: tier + 1);
                return;
            }
            float intensity = AudioMath.ChainEndIntensity(size, milestones[milestones.Length - 1], definition.ChainEndCapRobots);
            // The boom lands with the burst, not with the swallow glow before it.
            float due = Time.unscaledTime + BurstDelay;
            _delayed.Add(new Pending { Id = SoundId.BigComboBoom, Level = 1, Share = 1f, Due = due,
                                       Attenuation = 1f - AudioMath.Lerp(definition.BoomVolumeAtTop, 1f, intensity),
                                       Deepen = AudioMath.Lerp(1f, definition.BoomDeepensTo, intensity) });
            // A bigger chain layers the sting (at its top note) under the boom, fading in with the size.
            if (intensity > 0f)
                _delayed.Add(new Pending { Id = SoundId.ComboMilestone, Level = milestones.Length, Share = 1f, Due = due, Attenuation = 1f - intensity });
        }

        private void OnNightEnded(NightEnded e)
        {
            if (e.Result == NightResult.Won) Later(SoundId.NightWon, BurstDelay + definition.WonDelaySeconds);
            else if (Has(SoundId.WolfHowls)) Later(SoundId.NightLost, definition.LostAfterHowlSeconds);
            else Queue(SoundId.NightLost);
        }

        private float BurstDelay => comboDefinition != null ? comboDefinition.ChainEndBurstDelay : 0f;

        /// <summary>False = an empty slot.</summary>
        private bool Has(SoundId id) { var cue = definition.Cue(id); return cue != null && cue.HasClips; }
        /// <summary>Its own sound, or the one it borrows until it has one.</summary>
        private SoundId Or(SoundId own, SoundId today) => Has(own) ? own : today;

        // At this moment, not now: what happens in the same frame is heard first.
        private void Later(SoundId id, float seconds, int level = 1)
        {
            if (Has(id)) _delayed.Add(new Pending { Id = id, Level = level, Share = 1f, Due = Time.unscaledTime + seconds });
        }

        private void QueueAt(SoundId id, float x)
        {
            if (Has(id)) _pending.Add(new Pending { Id = id, Level = 1, Share = 1f, HasX = true, X = x });
        }

        // An empty slot is never queued: it mustn't use up the hit that something else sounds by.
        private void Queue(SoundId id, GameId hitter = default, ImpactSurface consume = ImpactSurface.Other, int steps = 0, int level = 1, Tune tune = default, int socket = -1)
        {
            if (!Has(id)) return;
            bool takes = consume != ImpactSurface.Other;
            _pending.Add(new Pending { Id = id, Hitter = hitter, TakesImpact = takes, Consume = consume, Steps = steps, Tune = tune, Level = level, Socket = socket,
                                       Share = takes ? -1f : 1f });
        }

        // ---------- playing ----------

        private void Update()
        {
            if (flow != null && flow.State != _lastFlow)
            {
                var from = _lastFlow;
                _lastFlow = flow.State;
                if (_lastFlow == FlowState.PostRun) Queue(SoundId.PostRunAppear);
                // To a corner of the barn (the tower, a picker) and back.
                else if (from == FlowState.BarnRoom && MoodOf(_lastFlow) == MusicMood.Day) Queue(SoundId.UiOpen);
                else if (_lastFlow == FlowState.Oak || _lastFlow == FlowState.WolfTree) Queue(SoundId.UiOpen);
                else if (from == FlowState.Oak || from == FlowState.WolfTree) Queue(SoundId.UiBack);
                else if ((_lastFlow == FlowState.BarnRoom && from != FlowState.Boot) || _lastFlow == FlowState.NewStones) Queue(SoundId.UiBack);
            }

            // Every playing voice follows its tier: down while something more important hits, then back.
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrame), now = Time.unscaledTime;
            _tiers.Step(now, dt, definition.TierReleaseSeconds);
            _all = session != null ? AudioMath.LevelVolume(session.SoundLevel) : 1f;
            for (int i = 0; i < _voices.Length; i++)
                if (_voices[i].isPlaying) _voices[i].volume = _baseVolume[i] * TierGain(_tier[i]) * _all;

            UpdateLine(dt, now);
            UpdateMusic();

            if (Time.unscaledTime >= _nextAmbienceAt)
            {
                _nextAmbienceAt = Time.unscaledTime + AmbienceGap();
                if (session != null && session.State != null && session.State.Phase == NightPhase.Running) Queue(SoundId.NightAmbience);
            }
        }

        private float TierGain(int tier) => tier < 0 ? 1f : _tiers.Gain(tier);

        private float AmbienceGap() => Mathf.Lerp(definition.AmbienceEverySecondsMin, definition.AmbienceEverySecondsMax, (float)_random.NextDouble());

        // The longest a frame may count for: after the tab was hidden the fades carry on, they don't jump.
        private const float MaxFrame = 0.1f;

        // Day in the barn, night from the moment the camera rises (so the night opens with its music already there). New day
        // states (the pickers, #107) are day without being named here. Leaving is the reload: silence first, so nothing is cut.
        // On the way down to the doors the night's tune goes on and fades with the camera (DescentShare).
        private static MusicMood MoodOf(FlowState state)
        {
            switch (state)
            {
                case FlowState.Rising: case FlowState.Night: case FlowState.Settling: case FlowState.PostRun:
                case FlowState.WhatOpened: case FlowState.RoofNews: case FlowState.Home: case FlowState.Summary:
                case FlowState.Descending: return MusicMood.Night;
                case FlowState.Leaving: case FlowState.NewStones: return MusicMood.None;
                default: return MusicMood.Day;
            }
        }

        // The music runs from load. Browsers hold all sound back until the first click or key, then let it through, so it
        // doesn't wait for a throw; what plays is checked every frame, so a source that was stopped from outside starts again.
        private void UpdateMusic()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrame), now = Time.unscaledTime;
            var mood = flow != null ? MoodOf(flow.State) : MusicMood.Night;
            if (mood != _mood)
            {
                bool first = _mood == MusicMood.None;
                // A fast Retry loads the scene again: the save keeps the place, and the night's music goes on from it (#182).
                if (_mood == MusicMood.Night && flow != null && flow.Retrying && session != null && _decks.Current >= 0)
                    session.KeepMusicAt(_pass, _music[_decks.Current].time);
                _mood = mood;
                bool goesOn = first && mood == MusicMood.Night && session != null && session.MusicSecondsAtStart > 0f;
                _pass = goesOn ? session.MusicPassAtStart : 0;
                PlayPass(first ? definition.MusicFadeInSeconds : definition.MusicSwitchSeconds,
                         mood == MusicMood.None ? definition.MusicLeaveSeconds : definition.MusicSwitchSeconds,
                         goesOn ? session.MusicSecondsAtStart : 0f);
            }
            else if (_decks.Current >= 0 && now - _passStartedAt > 1f)
            {
                var s = _music[_decks.Current];
                if (!s.isPlaying) PlayPass(definition.MusicSeamSeconds, definition.MusicSeamSeconds);
                else if (MusicDecks.ReachedTail(s.time, s.clip.length, definition.MusicTailSeconds))
                {
                    _pass++;
                    PlayPass(definition.MusicSeamSeconds, definition.MusicSeamSeconds);
                }
            }
            // The browser may not take the place while the clip is still loading: once more, a moment later.
            if (_resumeAt > 0f && now >= _resumeCheckAt)
            {
                var s = _decks.Current >= 0 ? _music[_decks.Current] : null;
                if (s != null && s.isPlaying && s.time < _resumeAt - 0.5f) s.time = _resumeAt;
                _resumeAt = 0f;
            }
            _decks.Step(dt);

            bool over = mood == MusicMood.Night && session != null && session.State != null && session.State.Ended;
            _musicLevel = AudioMath.Approach(_musicLevel, over ? definition.MusicAfterNight : 1f, definition.MusicFadeSeconds, dt);
            // Daylight is how far down the camera is. Kept through Leaving, or the tune would come back for the reload's last frames.
            if (flow != null && flow.State == FlowState.Descending) _descent = MusicDecks.DescentShare(flow.Daylight, definition.MusicDescentFadeFrom);
            float dip = now < _musicDuckUntil ? _musicDuckTo : 1f;
            _musicDuck = AudioMath.Approach(_musicDuck, dip, dip < _musicDuck ? definition.MusicDuckAttackSeconds : definition.MusicDuckReleaseSeconds, dt);
            bool align = now >= _nextAlignAt;
            if (align) _nextAlignAt = now + 1f;
            float level = session != null ? _all * AudioMath.LevelVolume(session.MusicLevel) : 1f;
            for (int i = 0; i < _music.Length; i++)
            {
                if (_decks.Silent(i))
                {
                    if (_music[i].isPlaying) _music[i].Stop();
                    if (_tension[i].isPlaying) _tension[i].Stop();
                    continue;
                }
                float volume = _decks.Gain(i) * _musicLevel * _descent * _musicDuck * BusShare(AudioBus.Music) * level;
                _music[i].volume = volume;
                _tension[i].volume = volume * _line.Level * definition.TensionVolume;
                if (align) Align(_tension[i], _music[i]);
            }
        }

        // The browser may start two compressed clips at different moments, or stop one. Once a second is enough, and it can't
        // stutter if the browser reports its times roughly.
        private static void Align(AudioSource layer, AudioSource tune)
        {
            if (layer.clip == null || !tune.isPlaying || tune.time >= layer.clip.length - MostApart) return;
            if (!layer.isPlaying) layer.Play();
            if (Mathf.Abs(layer.time - tune.time) > MostApart) layer.time = tune.time;
        }

        private const float MostApart = 0.1f;

        // One time through a tune, on the next deck. No clips for this mood = the music fades out.
        private void PlayPass(float fadeIn, float fadeOut, float from = 0f)
        {
            _passStartedAt = Time.unscaledTime;
            var tunes = _mood == MusicMood.None ? null : definition.Music(_mood == MusicMood.Day);
            int i = MusicDecks.Tune(session != null ? session.NightIndex : 0, _pass, definition.PassesPerTune, tunes == null ? 0 : tunes.Length);
            if (i < 0 || tunes[i] == null) { _decks.StopAll(fadeOut); return; }
            int deck = _decks.Start(fadeIn, fadeOut);
            from = MusicDecks.GoesOnAt(from, tunes[i].length, definition.MusicTailSeconds);
            PlayOn(_music[deck], tunes[i], from);
            _resumeAt = from;
            _resumeCheckAt = Time.unscaledTime + 0.4f;
            // Always running, silent until someone is up there: started later it would be out of step with the tune.
            PlayOn(_tension[deck], _mood == MusicMood.Night ? definition.Tension(i) : null, from);
        }

        private static void PlayOn(AudioSource source, AudioClip clip, float from)
        {
            source.Stop();
            source.clip = clip;
            source.volume = 0f;
            if (clip == null) return;
            source.Play();
            if (from > 0f && from < clip.length) source.time = from;
        }

        // The harder the hit, the deeper the music steps back (P-audio-002). A new dip never makes a running one shallower.
        private void DipMusic(float to, float share, float now)
        {
            to = AudioMath.Lerp(1f, to, share);
            _musicDuckTo = now < _musicDuckUntil ? Mathf.Min(_musicDuckTo, to) : to;
            _musicDuckUntil = now + definition.MusicDuckSeconds;
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            for (int i = _delayed.Count - 1; i >= 0; i--)
                if (_delayed[i].Due <= now) { _pending.Add(_delayed[i]); _delayed.RemoveAt(i); }

            // 1. Sounds caused by a hit take that hit's strength (and place). Of the robots knocked in one frame only one is
            // heard (the knock's cooldown), so it is the one furthest along the chain, as loud as the hardest of them.
            // Those a landslide takes along are in its own sound: here they would hide the knock that began it.
            if (_slid != default && Has(SoundId.Landslide)) _pending.RemoveAll(p => p.Id == SoundId.Knock && p.Hitter == _slid);
            int top = -1; float hardest = 0f;
            for (int i = 0; i < _pending.Count; i++)
            {
                var p = _pending[i];
                if (p.TakesImpact)
                {
                    int k = FindImpact(p.Hitter, p.Consume);
                    if (k >= 0)
                    {
                        var hit = _impacts[k];
                        hit.Used = true; _impacts[k] = hit;
                        p.Share = AudioMath.StrengthShare(hit.E.Strength, definition.StrengthSilentBelow, definition.StrengthFullAt);
                        p.HasX = true; p.X = hit.E.X;
                    }
                    else p.Share = definition.UnknownStrength;   // a bomb's victims, or a hit the physics didn't report
                    _pending[i] = p;
                }
                if (p.Id != SoundId.Knock) continue;
                if (top < 0 || p.Steps > _pending[top].Steps) top = i;
                hardest = Mathf.Max(hardest, p.Share);
            }
            for (int i = 0; i < _pending.Count; i++)
            {
                var p = _pending[i];
                if (p.Id == SoundId.Knock)
                {
                    if (i != top) continue;
                    p.Share = hardest;
                }
                // The bomb's own body, under its blast: nobody hears it, and the two together clip.
                if (p.Id == SoundId.PegPlain && _exploded.Contains(p.Socket)) continue;
                _frame.Add(p);
            }

            // 2. Hits that caused nothing else: the surface's own sound, if they were strong enough to hear.
            for (int i = 0; i < _impacts.Count; i++)
            {
                var hit = _impacts[i];
                if (hit.Used || !AudioMath.Audible(hit.E.Strength, definition.StrengthSilentBelow)) continue;
                var id = SurfaceSound(hit.E.Kind, hit.E.Surface);
                if (id == null || !Has(id.Value)) continue;
                _frame.Add(new Pending { Id = id.Value, Level = 1, HasX = true, X = hit.E.X,
                                         Share = AudioMath.StrengthShare(hit.E.Strength, definition.StrengthSilentBelow, definition.StrengthFullAt) });
            }

            // 3. The most important first: it lowers the tiers after its own before they start, not 20 ms into them.
            MixTiers.MostImportantFirst(_frame, _importance);
            for (int i = 0; i < _frame.Count; i++) Play(_frame[i]);

            _slid = default;   // what his ball knocks later is an ordinary knock
            _frame.Clear();
            _exploded.Clear();
            _pending.Clear();
            _impacts.Clear();
        }

        private int FindImpact(GameId body, ImpactSurface surface)
        {
            int best = -1;
            for (int i = 0; i < _impacts.Count; i++)
            {
                var hit = _impacts[i];
                if (hit.Used || hit.E.Body != body || hit.E.Surface != surface) continue;
                if (best < 0 || hit.E.Strength > _impacts[best].E.Strength) best = i;
            }
            return best;
        }

        // A climbing robot hit without being knocked (it was already losing its grip) sounds like a hit on a robot; a ball
        // on the ground is RobotRemoved's job (BallLands), so it isn't heard twice.
        private static SoundId? SurfaceSound(ImpactBody kind, ImpactSurface surface)
        {
            bool stone = kind == ImpactBody.Stone;
            switch (surface)
            {
                case ImpactSurface.Hold: return stone ? SoundId.StoneOnHold : SoundId.BallOnHold;
                case ImpactSurface.Wall: return stone ? SoundId.StoneOnWall : SoundId.BallOnWall;
                case ImpactSurface.Ground: return stone ? SoundId.StoneOnWall : (SoundId?)null;
                case ImpactSurface.Ball: case ImpactSurface.Stone: return SoundId.BallOnBall;
                case ImpactSurface.Robot: return SoundId.BodyOnRobot;
                default: return null;
            }
        }

        private void Play(Pending p)
        {
            var cue = definition.Cue(p.Id);
            if (cue == null || !cue.HasClips) return;
            int id = (int)p.Id;
            var bag = Bag(id);
            var clip = cue.clips[bag.Peek(cue.clips.Length, _random)];
            if (clip == null) { bag.Take(); return; }

            float share = p.Share < 0f ? definition.UnknownStrength : p.Share;
            float strengthSemitones = cue.followsStrength ? AudioMath.StrengthSemitones(share, definition.SemitonesAtWeak, definition.SemitonesAtStrong) : 0f;
            float semitones = Jitter(cue.pitchJitterSemitones) + strengthSemitones * cue.strengthPitch;
            semitones += AudioMath.LadderSemitones(AudioMath.ChainRung(p.Steps, p.Tune.Start, p.Tune.Degrees, definition.ChainTopDegree, definition.ChainEndCapRobots),
                                                   Ladder(definition.ChainScale), cue.chainSemitones, definition.ChainPitchCapSemitones);
            semitones += cue.levelOnScale
                ? AudioMath.LadderSemitones(Mathf.Max(0, p.Level - 1), PitchLadder.Pentatonic, cue.levelSemitones, definition.LevelPitchCapSemitones)
                : AudioMath.StepSemitones(p.Level - 1, cue.levelSemitones, definition.LevelPitchCapSemitones);
            float pitch = AudioMath.Pitch(semitones, definition.MinPitch, definition.MaxPitch);

            float now = Time.unscaledTime;
            float volume = cue.volume * (1f - (float)_random.NextDouble() * cue.volumeJitter) * BusShare(cue.bus) * (1f - p.Attenuation);
            if (cue.followsStrength) volume *= AudioMath.StrengthVolume(share, definition.QuietestHit);

            volume *= Mathf.Pow(definition.CrowdTrim, _limiter.ActiveFor(id, now));
            // Too quiet to be heard under what is playing now: not at all, rather than one more blur.
            bool ui = cue.bus == AudioBus.Ui;
            if (!ui && cue.tier >= MixTier.Small && volume * TierGain((int)cue.tier) < definition.DropBelow * BusShare(cue.bus)) return;

            var grant = _limiter.Request(id, cue.priority, now, clip.length / pitch, cue.maxVoices, cue.cooldown);
            if (!grant.Ok) return;
            bag.Take();

            if (!ui)
            {
                bool detailed = cue.detailClips != null && cue.detailClips.Length > 0;
                volume *= _headroom.Ask(volume * TierGain((int)cue.tier) * (detailed ? 1f + cue.detailVolume : 1f), now, definition.HeadroomShare * BusShare(cue.bus),
                                        definition.HeadroomSeconds, definition.HeadroomLeast);
                bool moment = cue.tier == MixTier.Moment;
                float force = cue.followsStrength ? share : 1f;
                _tiers.Play((int)cue.tier, force, moment ? definition.MomentHoldSeconds : definition.TierHoldSeconds, now, definition.TierSteps,
                            p.Deepen > 0f ? p.Deepen : 1f);
                if (moment) DipMusic(definition.MusicDuckToBig, 1f, now);
                else if (cue.ducksMusic) DipMusic(definition.MusicDuckTo, force, now);
            }
            StartVoice(grant.Slot, clip, pitch, volume, cue, p);
            PlayDetail(cue, p, volume * cue.detailVolume, strengthSemitones);
        }

        // The second layer. Its voices are counted apart from the cue's, and it is four steps less important, so when a big
        // chain fills the voices the details thin out first and the notes stay.
        private const int DetailIds = 1000;

        private void PlayDetail(AudioCue cue, Pending p, float volume, float strengthSemitones)
        {
            if (cue.detailClips == null || cue.detailClips.Length == 0) return;
            int id = DetailIds + (int)p.Id;
            var bag = Bag(id);
            var clip = cue.detailClips[bag.Peek(cue.detailClips.Length, _random)];
            if (clip == null) { bag.Take(); return; }
            float pitch = AudioMath.Pitch(Jitter(cue.detailJitterSemitones) + strengthSemitones, definition.MinPitch, definition.MaxPitch);
            var grant = _limiter.Request(id, Mathf.Max(0, cue.priority - 4), Time.unscaledTime, clip.length / pitch, cue.maxVoices, 0f);
            if (!grant.Ok) return;
            bag.Take();
            StartVoice(grant.Slot, clip, pitch, volume, cue, p);
        }

        private ShuffleBag Bag(int id)
        {
            if (!_bags.TryGetValue(id, out var bag)) _bags[id] = bag = new ShuffleBag();
            return bag;
        }

        // Cut off, softly: down to nothing on the next frame, and its voice is free.
        private void Hush(SoundId id)
        {
            for (int i = 0; i < _voices.Length; i++)
                if (_cueOf[i] == (int)id && _limiter.IsBusy(i, Time.unscaledTime)) { _baseVolume[i] = 0f; _limiter.Release(i); }
            _pending.RemoveAll(p => p.Id == id);
        }

        private void StartVoice(int slot, AudioClip clip, float pitch, float volume, AudioCue cue, Pending p)
        {
            _baseVolume[slot] = volume;
            _cueOf[slot] = (int)p.Id;
            _tier[slot] = cue.bus == AudioBus.Ui ? -1 : (int)cue.tier;
            var s = _voices[slot];
            s.Stop();
            s.clip = clip;
            s.pitch = pitch;
            s.volume = volume * TierGain(_tier[slot]) * _all;
            s.outputAudioMixerGroup = definition.Group(cue.bus);
            s.priority = 128 - cue.priority * 12;   // Unity's own (0 = most important), for when the device runs out of voices
            s.panStereo = p.HasX ? PanAt(p.X) : 0f;
            s.Play();
        }

        private static PitchLadder Ladder(ChainScale scale) =>
            scale == ChainScale.WholeTone ? PitchLadder.WholeTone : scale == ChainScale.Free ? PitchLadder.Free : PitchLadder.Pentatonic;

        private float Jitter(float range) => range <= 0f ? 0f : ((float)_random.NextDouble() * 2f - 1f) * range;

        // With a mixer, the bus volume is the mixer's (ApplyVolumes). Without one, it multiplies each sound here.
        private float BusShare(AudioBus bus) => definition.Mixer != null ? 1f : definition.Volume(bus);

        private float PanAt(float x)
        {
            if (listenerCamera == null) return 0f;
            float half = definition.PanHalfWidth;
            if (half > 0f) half += session != null && session.Tower != null ? session.Tower.Width.Grow : 0f;
            else if (listenerCamera.orthographic) half = listenerCamera.orthographicSize * listenerCamera.aspect;
            return AudioMath.Pan(x, listenerCamera.transform.position.x, half, definition.PanAmount);
        }
    }
}
