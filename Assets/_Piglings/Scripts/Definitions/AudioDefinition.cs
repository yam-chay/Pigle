using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Piglings.Definitions
{
    /// <summary>Which mixer group a sound plays through. Each has its own volume.</summary>
    public enum AudioBus { Sfx, Ui, Music }

    /// <summary>
    /// How important a sound effect is (#123, Docs/Audio/mix.md): while one plays, everything in the tiers after it steps
    /// back. Moment: once in a while, the whole point (the boom, a bomb, the hour). Key: something to know or a prize (a breach, a
    /// special peg). Hit: the player's stone and what it knocks. Small: what a chain does by itself. Far: the night around it.
    /// </summary>
    public enum MixTier { Moment, Key, Hit, Small, Far }

    /// <summary>What drives the chain's rising pitch: the knock's depth (0, 1, 2…) or the chain's running robot count.</summary>
    public enum ChainPitchBy { Depth, RunningCount }

    /// <summary>
    /// How a chain climbs (P-audio-003, the checker's note: a ladder of notes, not of clonks). Pentatonic: 0, 2, 4, 7, 9, 12…
    /// semitones — every step a note that sounds right with the others. WholeTone: 0, 2, 4, 6… Free: Chain Semitones per step.
    /// </summary>
    public enum ChainScale { Pentatonic, WholeTone, Free }

    /// <summary>
    /// Every sound the game can play, by name. Code only — never saved in an asset — so its order may change freely.
    /// The definition maps each one to its AudioCue (AudioDefinition.Cue). From WolfPress on they are slots (#182), silent until they have clips.
    /// </summary>
    public enum SoundId
    {
        Throw, Knock, StoneOnHold, BallOnHold, BallOnBall, BallOnWall, StoneOnWall, BodyOnRobot, BallLands, RobotSwept,
        PegPlain, PegBouncy, PegSplitter, StoneSplit, BombExploded, PegRecharged, PegThrow, PegPlaced, PegMerged,
        Breach, StoneStolen, StoneAdded, DangerWarning, ComboMilestone, BigComboBoom,
        HourReached, DawnReached, NightWon, NightLost, NightAmbience, PostRunAppear, SlicePlaced, UiHover, UiClick,
        PegBonus, PegGravity, UiOpen, UiBack, HighDrop,
        WolfPress, WolfThrowsRemote, WolfHops, WolfRuns, WolfHowls, TreeDrop, JumperCrouch, JumperLeap, DodgerLeap, PathfinderMark,
        PlungerOff, Landslide, ThiefCaught, WindUpStretch, WindUpReady, HeavyThrow, OneMore, PegsReady, WallBurns, WallSplinters,
        WallBricks, PegPicked, PegTakenBack, PegRefused, TipsSign, OakLooked, OakHung, OakTakenBack, OakRefused, OakLanded,
        OakPlanted,
    }

    /// <summary>
    /// One sound: its clip variations and how it may vary and stack. Clips play round robin in random order: each one once
    /// before any repeats (ShuffleBag; P-audio-006: the tenth repeat as pleasant as the first). With detail clips a second,
    /// quieter layer plays along from its own round robin, so a few clips give many pairs.
    /// </summary>
    [Serializable]
    public sealed class AudioCue
    {
        [Tooltip("Variations. Name files <cue>_01.wav, <cue>_02.wav… in Assets/_Piglings/Audio and Piglings ▸ Audio ▸ 3 fills this.")]
        public AudioClip[] clips;
        [Tooltip("Optional second layer (the crack, the grit), one with each main clip, from its own round robin. Files: <cue>Detail_01.wav… Dropped first when voices run out.")]
        public AudioClip[] detailClips;
        [Tooltip("The second layer's volume, as a share of the main clip's.")]
        [Range(0f, 1f)] public float detailVolume = 0.6f;
        [Tooltip("The second layer's own random pitch, in semitones. It carries no note (no chain, no level), so it can be loose.")]
        [Range(0f, 12f)] public float detailJitterSemitones = 1.5f;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("Each play is up to this share quieter, at random.")]
        [Range(0f, 0.5f)] public float volumeJitter = 0.08f;
        [Tooltip("Each play is up to this many semitones higher or lower, at random.")]
        [Range(0f, 12f)] public float pitchJitterSemitones = 0.7f;
        [Tooltip("The hit's strength sets volume and pitch (Strength section). Off = always full volume.")]
        public bool followsStrength;
        [Tooltip("How much of the strength's pitch the main clip takes. Low for a cue that plays a melody (the knock): otherwise a soft and a hard hit are further apart than two notes. The second layer always takes all of it, and the volume is not affected.")]
        [Range(0f, 1f)] public float strengthPitch = 1f;
        [Tooltip("Climbs with the chain (capped by Chain Pitch Cap). 0 = off; with Chain Scale Free, the semitones per step; with a scale, its sign says up or down.")]
        public float chainSemitones;
        [Tooltip("Semitones per level above 1 (a peg's level, an hour, a combo tier, a refilled stone). Capped by Level Pitch Cap. Negative = lower (a bigger bomb sounds deeper).")]
        public float levelSemitones;
        [Tooltip("Levels climb the pentatonic ladder (0, 2, 4, 7, 9…) instead of equal steps; Level Semitones then only says on (≠ 0) and its sign the direction.")]
        public bool levelOnScale;
        [Tooltip("Most copies of this sound playing at once. 0 = no limit of its own (the total still holds).")]
        [Min(0)] public int maxVoices = 3;
        [Tooltip("Seconds before this sound may start again (real time).")]
        [Min(0f)] public float cooldown = 0.03f;
        [Tooltip("0..10. When every voice is busy, a sound takes the voice of a lower one. 10 = always heard.")]
        [Range(0, 10)] public int priority = 5;
        public AudioBus bus = AudioBus.Sfx;
        [Tooltip("How important it is: the tiers after it step back while it plays (Mix section). UI sounds are left out of it.")]
        public MixTier tier = MixTier.Hit;
        [Tooltip("The music dips under it (Music section), deeper for a harder hit. For the hits that tell how strong a chain is. The Moment tier always dips it, deeper.")]
        public bool ducksMusic;

        public bool HasClips => clips != null && clips.Length > 0;
    }

    /// <summary>A chain's tune: the rung of the ladder each robot plays. Sung again from a higher rung each time (AudioMath.ChainRung).</summary>
    [Serializable]
    public sealed class ChainContour
    {
        [Tooltip("0 = the chain's start note, 1 = one note of the scale higher… Short, and ending higher than it begins; small steps back make it a phrase.")]
        public int[] degrees;
        public ChainContour() { }
        public ChainContour(params int[] degrees) { this.degrees = degrees; }
    }

    /// <summary>
    /// The game's sound (#109, audio foundation 01): the mixer and its volumes, the voice budget, how a hit's strength and
    /// a chain's depth shape the sound, and every cue. Read by AudioDirector (Presentation). Defaults below only seed a new asset — tune in the asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Audio", fileName = "Audio")]
    public sealed class AudioDefinition : ScriptableObject
    {
        [Header("Mixer (groups Music / SFX / UI, each with its volume exposed)")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup uiGroup;
        [SerializeField] private string musicVolumeParameter = "MusicVolume";
        [SerializeField] private string sfxVolumeParameter = "SfxVolume";
        [SerializeField] private string uiVolumeParameter = "UiVolume";
        [Tooltip("0..1, set on the mixer as decibels. Without a mixer they multiply each sound directly.")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.27f;
        [Tooltip("The headroom of the whole mix: the Web has no limiter, so above about 0.46 a big chain can clip in stereo (Tools/Audio/measure_mix.py). Change Music Volume by the same share, or the balance moves.")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.46f;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.8f;

        [Header("Budget (WebGL first)")]
        [Tooltip("Sound effect voices at once, all cues together (the music has its own). Each is one AudioSource.")]
        [SerializeField, Range(4, 64)] private int maxVoices = 24;
        [Tooltip("Never lower / higher than this, whatever adds up (Web plays positive pitch only).")]
        [SerializeField, Range(0.25f, 1f)] private float minPitch = 0.5f;
        [SerializeField, Range(1f, 3f)] private float maxPitch = 2.4f;

        [Header("Strength (sound follows the physics: speed along the hit × mass)")]
        [Tooltip("Hits weaker than this make no surface sound (a ball resting on a hold). Calibrate with AudioDirector ▸ Log Impacts.")]
        [SerializeField, Min(0f)] private float strengthSilentBelow = 0.4f;
        [Tooltip("Hits this strong or stronger play at full volume.")]
        [SerializeField, Min(0.01f)] private float strengthFullAt = 5f;
        [Tooltip("Volume share of the weakest audible hit.")]
        [SerializeField, Range(0f, 1f)] private float quietestHit = 0.35f;
        [Tooltip("Pitch of the weakest hit, in semitones.")]
        [SerializeField, Range(-12f, 12f)] private float semitonesAtWeak = 1.5f;
        [Tooltip("Pitch of the strongest hit, in semitones (lower = heavier).")]
        [SerializeField, Range(-12f, 12f)] private float semitonesAtStrong = -2f;
        [Tooltip("Strength share used when a sound's hit wasn't measured (a bomb's victims).")]
        [SerializeField, Range(0f, 1f)] private float unknownStrength = 0.75f;

        [Header("Chain and level pitch (P-audio-003: the chain grows, capped so it never turns shrill)")]
        [SerializeField] private ChainPitchBy chainPitchBy = ChainPitchBy.RunningCount;
        [SerializeField] private ChainScale chainScale = ChainScale.Pentatonic;
        [Tooltip("The highest note a chain may reach, in semitones above the clip's own pitch.")]
        [SerializeField, Range(0f, 24f)] private float chainPitchCapSemitones = 14f;
        [Tooltip("Each chain sings one of these, round robin, so two chains in a row are never the same tune. The tune comes back a little higher each time, " +
                 "up to Chain Top Degree at Chain End Cap Robots (the size where the boom is full too). Empty = a steady climb.")]
        [SerializeField] private ChainContour[] chainContours =
        {
            new ChainContour(0, 1, 2, 3),         // the straight climb
            new ChainContour(0, 2, 1, 2, 3),      // a jump, then fills it in
            new ChainContour(0, 0, 1, 2, 3),      // long-short
            new ChainContour(0, 1, 0, 2, 1, 3),   // hesitates, then goes
            new ChainContour(0, 1, 3, 2, 3),      // leaps early
        };
        [Tooltip("The rung each chain starts on, round robin (0 = the clip's own pitch, -1 = a note lower…). Same key, another phrase.")]
        [SerializeField] private int[] chainStartDegrees = { 0, -1, -2 };
        [Tooltip("The rung every tune starts from once the chain is at Chain End Cap Robots, whatever it started on.")]
        [SerializeField, Range(0, 10)] private int chainTopDegree = 4;
        [SerializeField, Range(0f, 24f)] private float levelPitchCapSemitones = 12f;

        [Header("Chain end (Yam, 2026-12-24: the big moment is ONCE, when a big enough chain ends)")]
        [Tooltip("Only without a night lighting asset on the AudioDirector: the robots-dropped milestones, rising. With one, its " +
                 "combo milestones are used, so sound and light agree. Below the first = nothing special; at / above the first = " +
                 "the sting; at / above the last = the big combo boom.")]
        [SerializeField] private int[] fallbackMilestones = { 6, 10 };
        [Tooltip("The chain size where the boom reaches full strength. From the top milestone up to here it grows smoothly, then holds.")]
        [SerializeField, Min(1)] private int chainEndCapRobots = 25;
        [Tooltip("The boom's volume share at the top milestone (it reaches 1 at the cap).")]
        [SerializeField, Range(0f, 1f)] private float boomVolumeAtTop = 0.85f;
        [Tooltip("The boom of the biggest chains clears more room: at the cap, the other tiers' shares (Tier Steps) are multiplied by this.")]
        [SerializeField, Range(0f, 1f)] private float boomDeepensTo = 0.6f;
        [Tooltip("Refilled stones each play the Stone Added cue, one after another this many seconds apart, rising.")]
        [SerializeField, Range(0f, 0.5f)] private float refillStaggerSeconds = 0.09f;
        [Tooltip("How far left / right a sound sits when it happens at the barn's wall (0 = everything in the middle, 1 = hard left / right). The big moments and the music stay in the middle.")]
        [SerializeField, Range(0f, 1f)] private float panAmount = 0.6f;
        [Tooltip("Half the barn's width, in world units: where Pan Amount is reached. By the barn, not by the screen: at night the barn is a quarter of the screen, " +
                 "so panning by the screen left everything in the middle. 0 = by the screen. A wide barn adds its own width.")]
        [SerializeField, Min(0f)] private float panHalfWidth = 2.2f;

        [Header("Mix (who steps back for whom: Docs/Audio/mix.md)")]
        [Tooltip("What a sound leaves to the tiers after its own while it hits: the next tier, the one after, and so on. Order: Moment, Key, Hit, Small, Far.")]
        [SerializeField] private float[] tierSteps = { 0.7f, 0.5f, 0.35f };
        [Tooltip("How long that lasts for an ordinary sound (its attack; the tail doesn't push), and for a Moment. Real seconds.")]
        [SerializeField, Min(0f)] private float tierHoldSeconds = 0.08f;
        [SerializeField, Min(0f)] private float momentHoldSeconds = 0.4f;
        [SerializeField, Min(0f)] private float tierReleaseSeconds = 0.25f;
        [Tooltip("Each further copy of a sound playing at the same time is this much quieter than the last one: a crowd of ticks isn't louder than one hit.")]
        [SerializeField, Range(0.3f, 1f)] private float crowdTrim = 0.8f;
        [Tooltip("Small and Far sounds that would come out below this volume don't play at all: nobody hears them, they only blur the rest.")]
        [SerializeField, Range(0f, 0.3f)] private float dropBelow = 0.035f;

        [Tooltip("The Web has no limiter, so sounds that start together must not add up past full scale. This much may start within a moment, in the same unit as the cues' volumes; one " +
                 "that would go over it starts quieter. The important ones ask first. 0 = off.")]
        [SerializeField, Range(0f, 4f)] private float headroom = 0.8f;
        [Tooltip("How fast a start stops counting, in seconds: about the length of an attack.")]
        [SerializeField, Range(0.01f, 0.2f)] private float headroomSeconds = 0.04f;
        [Tooltip("Never quieter than this share of its volume.")]
        [SerializeField, Range(0.1f, 1f)] private float headroomLeast = 0.5f;

        [Header("News, one at a time (#182). They happen in one frame: real seconds after it")]
        [Tooltip("An hour begins as the last chain ends: its chime waits for that chain's boom.")]
        [SerializeField, Range(0f, 3f)] private float hourDelaySeconds = 0.6f;
        [Tooltip("The hour's new stones: after the chime. (A stone taken back from a thief doesn't wait.)")]
        [SerializeField, Range(0f, 3f)] private float refillDelaySeconds = 1.3f;
        [Tooltip("The stolen stone: after the breach's own sound.")]
        [SerializeField, Range(0f, 3f)] private float stolenDelaySeconds = 0.35f;
        [Tooltip("Dawn: after the last chain's boom.")]
        [SerializeField, Range(0f, 3f)] private float dawnDelaySeconds = 0.6f;
        [Tooltip("The won jingle: after dawn's.")]
        [SerializeField, Range(0f, 5f)] private float wonDelaySeconds = 1.9f;
        [Tooltip("The lost jingle: after the wolf's howl. Only once Wolf Howls has a clip; until then it comes at once.")]
        [SerializeField, Range(0f, 5f)] private float lostAfterHowlSeconds = 2f;

        [Header("The line (calm tension; Yam, 2026-12-25: high wolfbots are a prize too)")]
        [Tooltip("One low layer per night tune, in the same order (files nightTension_01…): it plays along with the tune and swells with how many wolfbots are up near the line.")]
        [SerializeField] private AudioClip[] nightTension;
        [Tooltip("The layer's volume when it is full, next to the music's own. The file is as loud as the tune, so at 1 it is a second tune; it belongs clearly under it.")]
        [SerializeField, Range(0f, 1f)] private float tensionVolume = 0.4f;
        [Tooltip("This many wolfbots above the line = full. Those just below it count in part.")]
        [SerializeField, Min(0.5f)] private float tensionFullAt = 4f;
        [Tooltip("How far below the line a wolfbot starts to count (world units).")]
        [SerializeField, Min(0f)] private float tensionReach = 1.5f;
        [Tooltip("Seconds from nothing to full, and back. Slow: it is a mood, not a signal.")]
        [SerializeField, Min(0f)] private float tensionRiseSeconds = 3f;
        [SerializeField, Min(0f)] private float tensionFallSeconds = 4f;
        [Tooltip("The one real warning: a wolfbot is this close below the roof line (world units). They climb about half a unit a second and take the roof about a quarter of a unit below it.")]
        [SerializeField, Min(0f)] private float urgentBelowRoof = 0.7f;
        [Tooltip("At least this long from one warning to the next, however many come. Every breach has had a warning within this time.")]
        [SerializeField, Min(0f)] private float urgentGapSeconds = 15f;

        [Header("Music (never silent while a scene plays: #123)")]
        [Tooltip("Night tunes, files nightMusic_01, _02… Each night opens with its own: night 1 the first, night 2 the second… round again.")]
        [SerializeField] private AudioClip[] nightMusic;
        [Tooltip("The barn by day, files dayMusic_01… Calm, the night's opposite.")]
        [SerializeField] private AudioClip[] dayMusic;
        [Tooltip("How many times through a tune before the next one takes over in the same night (a pass is about 1:46).")]
        [SerializeField, Min(1)] private int passesPerTune = 2;
        [Tooltip("The end of every music file repeats its opening for this long (Tools/Audio/build_music.py ▸ TAIL). The next pass starts there and fades in under it, so a clip " +
                 "that starts late (compressed clips on the Web) leaves no hole. A file without such a tail loses its last second at each pass.")]
        [SerializeField, Min(0f)] private float musicTailSeconds = 1f;
        [Tooltip("The crossfade between two passes.")]
        [SerializeField, Min(0f)] private float musicSeamSeconds = 0.25f;
        [Tooltip("The crossfade from day to night, as the camera rises.")]
        [SerializeField, Min(0f)] private float musicSwitchSeconds = 2f;
        [Tooltip("The fade in when a scene loads. Short: every Retry and every way back to the barn is a load, and the music should be back at once.")]
        [SerializeField, Min(0f)] private float musicFadeInSeconds = 0.3f;
        [Tooltip("The fade out before a Retry reloads the scene. Shorter than NightFlow ▸ Retry Seconds, or the reload cuts it.")]
        [SerializeField, Min(0f)] private float musicLeaveSeconds = 0.1f;
        [Tooltip("On the way down to the doors the music stays full until this far into the move, then fades to silence just before the doors (the reload).")]
        [SerializeField, Range(0f, 0.9f)] private float musicDescentFadeFrom = 0.65f;
        [Tooltip("Music share after the night ends (the stingers sit on top), reached over Music Fade Seconds.")]
        [SerializeField, Range(0f, 1f)] private float musicAfterNight = 0.35f;
        [SerializeField, Min(0f)] private float musicFadeSeconds = 1.5f;
        [Tooltip("The music's share under a hard metal or wall hit (cues with Ducks Music). In a dense chain it stays here and comes back when the chain does.")]
        [SerializeField, Range(0f, 1f)] private float musicDuckTo = 0.6f;
        [Tooltip("The same under the danger cue, the big boom and the hour chime.")]
        [SerializeField, Range(0f, 1f)] private float musicDuckToBig = 0.35f;
        [Tooltip("How long the dip holds after the last hit (real seconds).")]
        [SerializeField, Min(0f)] private float musicDuckSeconds = 0.35f;
        [SerializeField, Min(0f)] private float musicDuckAttackSeconds = 0.05f;
        [Tooltip("Slow, so it is heard as the chain stepping forward, not as the music pumping.")]
        [SerializeField, Min(0f)] private float musicDuckReleaseSeconds = 1.2f;

        [Header("Night ambience (one distant creak, door or tin now and then, only while the night runs)")]
        [SerializeField, Min(0.5f)] private float ambienceEverySecondsMin = 5f;
        [SerializeField, Min(0.5f)] private float ambienceEverySecondsMax = 13f;
        [SerializeField] private AudioCue nightAmbience = new AudioCue { tier = MixTier.Far, maxVoices = 2, priority = 0, volume = 0.3f, volumeJitter = 0.4f, pitchJitterSemitones = 2f };

        [Header("Cues: the throw and the hits")]
        [SerializeField] private AudioCue throwRelease = new AudioCue { tier = MixTier.Hit, maxVoices = 2, priority = 6, volume = 0.6f };
        [SerializeField] private AudioCue knock = new AudioCue { tier = MixTier.Hit, followsStrength = true, chainSemitones = 1f, maxVoices = 4, cooldown = 0.02f, priority = 7, pitchJitterSemitones = 0.15f, strengthPitch = 0.25f, volume = 1f, ducksMusic = true };
        [SerializeField] private AudioCue stoneOnHold = new AudioCue { tier = MixTier.Small, followsStrength = true, maxVoices = 3, priority = 4, volume = 0.9f };
        [SerializeField] private AudioCue ballOnHold = new AudioCue { tier = MixTier.Small, followsStrength = true, maxVoices = 3, cooldown = 0.04f, priority = 2, volume = 0.4f };
        [SerializeField] private AudioCue ballOnBall = new AudioCue { tier = MixTier.Small, followsStrength = true, maxVoices = 3, cooldown = 0.04f, priority = 3, volume = 0.38f, ducksMusic = true };
        [SerializeField] private AudioCue ballOnWall = new AudioCue { tier = MixTier.Hit, followsStrength = true, maxVoices = 2, cooldown = 0.05f, priority = 2, volume = 0.5f, ducksMusic = true };
        [SerializeField] private AudioCue stoneOnWall = new AudioCue { tier = MixTier.Hit, followsStrength = true, maxVoices = 2, priority = 5, volume = 0.95f, ducksMusic = true };
        [SerializeField] private AudioCue bodyOnRobot = new AudioCue { tier = MixTier.Hit, followsStrength = true, maxVoices = 2, priority = 3, volume = 0.8f, ducksMusic = true };
        [SerializeField] private AudioCue ballLands = new AudioCue { tier = MixTier.Small, maxVoices = 3, cooldown = 0.05f, priority = 1, volume = 0.45f };
        [SerializeField] private AudioCue robotSwept = new AudioCue { tier = MixTier.Small, maxVoices = 2, cooldown = 0.08f, priority = 2, volume = 0.5f };

        [Header("Cues: pegs")]
        [SerializeField] private AudioCue pegPlain = new AudioCue { tier = MixTier.Small, followsStrength = true, levelSemitones = 2f, maxVoices = 3, priority = 4 };
        [SerializeField] private AudioCue pegBouncy = new AudioCue { tier = MixTier.Hit, followsStrength = true, levelSemitones = 2f, maxVoices = 3, priority = 6, volume = 1f };
        [Tooltip("The gold peg's bonus, on top of its spring. Higher for a bigger bonus.")]
        [SerializeField] private AudioCue pegBonus = new AudioCue { tier = MixTier.Key, levelSemitones = 2f, levelOnScale = true, maxVoices = 2, cooldown = 0.06f, priority = 8, pitchJitterSemitones = 0.2f, volume = 0.8f };
        [Tooltip("The gravity peg (#120): what hits it starts falling up.")]
        [SerializeField] private AudioCue pegGravity = new AudioCue { tier = MixTier.Key, levelSemitones = 2f, maxVoices = 2, cooldown = 0.15f, priority = 8, volume = 0.8f };
        [SerializeField] private AudioCue pegSplitter = new AudioCue { tier = MixTier.Hit, followsStrength = true, levelSemitones = 2f, maxVoices = 2, priority = 6, volume = 0.8f };
        [SerializeField] private AudioCue stoneSplit = new AudioCue { tier = MixTier.Key, levelSemitones = 2f, maxVoices = 2, priority = 7 };
        [SerializeField] private AudioCue bombExploded = new AudioCue { tier = MixTier.Moment, levelSemitones = -1.5f, maxVoices = 2, cooldown = 0.05f, priority = 9, volume = 0.9f, ducksMusic = true };
        [SerializeField] private AudioCue pegRecharged = new AudioCue { tier = MixTier.Small, maxVoices = 2, priority = 3, volume = 0.09f };
        [SerializeField] private AudioCue pegThrow = new AudioCue { tier = MixTier.Small, maxVoices = 1, priority = 5, volume = 0.6f };
        [SerializeField] private AudioCue pegPlaced = new AudioCue { tier = MixTier.Hit, maxVoices = 1, priority = 6 };
        [SerializeField] private AudioCue pegMerged = new AudioCue { tier = MixTier.Key, levelSemitones = 3f, maxVoices = 1, priority = 7, volume = 0.6f };

        [Header("Cues: the wall and the night")]
        [SerializeField] private AudioCue breach = new AudioCue { tier = MixTier.Key, maxVoices = 2, cooldown = 0.2f, priority = 8, volume = 0.45f };
        [SerializeField] private AudioCue stoneStolen = new AudioCue { tier = MixTier.Key, maxVoices = 2, priority = 7, volume = 0.45f };
        [SerializeField] private AudioCue stoneAdded = new AudioCue { tier = MixTier.Small, levelSemitones = 1f, levelOnScale = true, maxVoices = 4, cooldown = 0f, priority = 5, pitchJitterSemitones = 0f };
        [SerializeField] private AudioCue dangerWarning = new AudioCue { tier = MixTier.Key, maxVoices = 1, cooldown = 1.2f, priority = 10, pitchJitterSemitones = 0f, volume = 0.9f };
        [Tooltip("A wolfbot knocked off from above the line: the prize for letting it climb. A Hit, not a Key: it must not push the chain's melody down. It answers the knock this much later, so the two aren't one blur.")]
        [SerializeField, Range(0f, 0.5f)] private float highDropDelaySeconds = 0.09f;
        [SerializeField] private AudioCue highDrop = new AudioCue { tier = MixTier.Hit, maxVoices = 2, cooldown = 0.25f, priority = 8, pitchJitterSemitones = 1f, volume = 0.7f };
        [SerializeField] private AudioCue comboMilestone = new AudioCue { tier = MixTier.Moment, levelSemitones = 4f, maxVoices = 1, priority = 9, pitchJitterSemitones = 0f, volume = 0.6f };
        [SerializeField] private AudioCue bigComboBoom = new AudioCue { tier = MixTier.Moment, maxVoices = 1, cooldown = 0.5f, priority = 10, pitchJitterSemitones = 0.3f, volume = 1f };
        [SerializeField] private AudioCue hourReached = new AudioCue { tier = MixTier.Moment, levelSemitones = 2f, levelOnScale = true, maxVoices = 1, priority = 9, pitchJitterSemitones = 0f, volume = 0.85f };
        [SerializeField] private AudioCue dawnReached = new AudioCue { tier = MixTier.Moment, maxVoices = 1, priority = 10, pitchJitterSemitones = 0f, volume = 0.8f };
        [SerializeField] private AudioCue nightWon = new AudioCue { tier = MixTier.Moment, maxVoices = 1, priority = 10, pitchJitterSemitones = 0f };
        [SerializeField] private AudioCue nightLost = new AudioCue { tier = MixTier.Moment, maxVoices = 1, priority = 10, pitchJitterSemitones = 0f };

        [Header("Cues: flow and UI")]
        [SerializeField] private AudioCue postRunAppear = new AudioCue { maxVoices = 1, priority = 8, bus = AudioBus.Ui, pitchJitterSemitones = 0f };
        [SerializeField] private AudioCue slicePlaced = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui };
        [SerializeField] private AudioCue uiHover = new AudioCue { maxVoices = 1, cooldown = 0.05f, priority = 4, bus = AudioBus.Ui, volume = 0.5f };
        [SerializeField] private AudioCue uiClick = new AudioCue { maxVoices = 2, priority = 8, bus = AudioBus.Ui, volume = 0.9f };
        [Tooltip("Going to a corner of the barn (the tower, a picker), and back.")]
        [SerializeField] private AudioCue uiOpen = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.6f };
        [SerializeField] private AudioCue uiBack = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.6f };

        // Empty slots (#182): each plays nothing, and leaves what is heard today as it is, until it has clips: files <slot>_01, _02… in the Audio folder, then
        // Piglings ▸ Audio ▸ 3. Those Yam chose on 2026-12-27 (Tools/Audio/build_slots.py) are at the level he heard, but for the
        // press and the drop, which come all night and sit lower. The other numbers are first guesses, to be tuned with the clip.
        [Header("Slots: The wolf on the hill (WolfHillView.Beat)")]
        [Tooltip("His thumb goes down on the remote and the tree answers. Up to 6 times a minute, so it sits low: Far, and well under the music.")]
        [SerializeField] private AudioCue wolfPress = new AudioCue { tier = MixTier.Far, maxVoices = 1, cooldown = 3f, priority = 4, volume = 0.24f, volumeJitter = 0.2f, pitchJitterSemitones = 1.5f };
        [Tooltip("After a big chain: the remote leaves his hand, 0.9 s after the chain's own sound.")]
        [SerializeField] private AudioCue wolfThrowsRemote = new AudioCue { tier = MixTier.Small, maxVoices = 1, priority = 7, volume = 0.86f };
        [Tooltip("A wolfbot is over the golden line: he hops for joy.")]
        [SerializeField] private AudioCue wolfHops = new AudioCue { tier = MixTier.Small, maxVoices = 1, priority = 4, volume = 0.6f };
        [Tooltip("Dawn: he sees it, and runs.")]
        [SerializeField] private AudioCue wolfRuns = new AudioCue { tier = MixTier.Key, maxVoices = 1, priority = 7, volume = 0.6f };
        [Tooltip("The night is lost. The lost jingle waits for it (Lost After Howl Seconds).")]
        [SerializeField] private AudioCue wolfHowls = new AudioCue { tier = MixTier.Moment, maxVoices = 1, priority = 10, pitchJitterSemitones = 0.3f, volume = 0.8f };
        [Tooltip("A wolfbot lets go of the tree and walks. All the time, so far away and quiet.")]
        [SerializeField] private AudioCue treeDrop = new AudioCue { tier = MixTier.Far, maxVoices = 1, cooldown = 1.5f, priority = 1, volume = 0.4f, volumeJitter = 0.3f, pitchJitterSemitones = 1.5f };
        [Header("Slots: The special wolfbots (WolfbotTells, PlungerPulled)")]
        [Tooltip("The jumper crouches: the moment to throw. A group crouches as one.")]
        [SerializeField] private AudioCue jumperCrouch = new AudioCue { tier = MixTier.Key, maxVoices = 2, cooldown = 0.12f, priority = 7, volume = 0.3f };
        [Tooltip("...and leaps.")]
        [SerializeField] private AudioCue jumperLeap = new AudioCue { tier = MixTier.Small, maxVoices = 2, cooldown = 0.12f, priority = 5, volume = 0.42f };
        [Tooltip("The dodger leaps aside.")]
        [SerializeField] private AudioCue dodgerLeap = new AudioCue { tier = MixTier.Small, maxVoices = 2, cooldown = 0.08f, priority = 5, volume = 0.6f };
        [Tooltip("The pathfinder's way shows.")]
        [SerializeField] private AudioCue pathfinderMark = new AudioCue { tier = MixTier.Far, maxVoices = 2, cooldown = 0.1f, priority = 2, volume = 0.5f };
        [Tooltip("The first hit pulls one plunger off and he slides. Instead of the tin sound of a hit that did nothing.")]
        [SerializeField] private AudioCue plungerOff = new AudioCue { tier = MixTier.Hit, followsStrength = true, maxVoices = 2, priority = 6, volume = 1f, ducksMusic = true };
        [Header("Slots: The oak's abilities")]
        [Tooltip("LANDSLIDE: the others he takes with him, after his own knock.")]
        [SerializeField] private AudioCue landslide = new AudioCue { tier = MixTier.Hit, maxVoices = 1, priority = 8, volume = 0.93f, pitchJitterSemitones = 0f };
        [Tooltip("STOP THIEF: he is caught and the stone comes back. Instead of the high wolfbot's bell and the returned stone's note.")]
        [SerializeField] private AudioCue thiefCaught = new AudioCue { tier = MixTier.Key, maxVoices = 1, priority = 8, volume = 0.75f, pitchJitterSemitones = 0f };
        [Tooltip("WIND-UP: the hand stretches. From the first moment of every aim; cut off when the stone leaves.")]
        [SerializeField] private AudioCue windUpStretch = new AudioCue { tier = MixTier.Small, maxVoices = 1, priority = 5, volume = 0.5f, pitchJitterSemitones = 0.3f };
        [Tooltip("WIND-UP: the stone is as big as it gets.")]
        [SerializeField] private AudioCue windUpReady = new AudioCue { tier = MixTier.Key, maxVoices = 1, priority = 8, volume = 0.6f, pitchJitterSemitones = 0f };
        [Tooltip("WIND-UP: the big stone leaves. Instead of the throw.")]
        [SerializeField] private AudioCue heavyThrow = new AudioCue { tier = MixTier.Hit, maxVoices = 1, priority = 7, volume = 0.7f };
        [Tooltip("ONE MORE: a stone goes into a chain that still falls. Instead of the throw. It plays the next note of the chain's tune.")]
        [SerializeField] private AudioCue oneMore = new AudioCue { tier = MixTier.Hit, chainSemitones = 1f, maxVoices = 2, priority = 7, volume = 0.6f, pitchJitterSemitones = 0.15f };
        [Tooltip("SECOND WIND: every used peg works again.")]
        [SerializeField] private AudioCue pegsReady = new AudioCue { tier = MixTier.Key, maxVoices = 1, priority = 7, volume = 0.6f };
        [Header("Slots: The walls answer their peg (WallReacted), on top of the peg's own sound")]
        [Tooltip("Straw and the bomb: the floor burns.")]
        [SerializeField] private AudioCue wallBurns = new AudioCue { tier = MixTier.Small, maxVoices = 2, cooldown = 0.1f, priority = 6, volume = 0.5f };
        [Tooltip("Wood and the needle: splinters fly.")]
        [SerializeField] private AudioCue wallSplinters = new AudioCue { tier = MixTier.Key, maxVoices = 2, cooldown = 0.1f, priority = 6, volume = 0.6f };
        [Tooltip("Brick and the gravity peg: bricks fly.")]
        [SerializeField] private AudioCue wallBricks = new AudioCue { tier = MixTier.Key, maxVoices = 2, cooldown = 0.1f, priority = 6, volume = 0.75f };
        [Header("Slots: The barn: the pegs' shelf and the TIPS sign")]
        [Tooltip("A peg type goes on the shelf.")]
        [SerializeField] private AudioCue pegPicked = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.6f };
        [Tooltip("...and off it.")]
        [SerializeField] private AudioCue pegTakenBack = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.5f };
        [Tooltip("The shelf is full.")]
        [SerializeField] private AudioCue pegRefused = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.6f };
        [Tooltip("The TIPS sign turns over. Instead of the button's click.")]
        [SerializeField] private AudioCue tipsSign = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.6f };
        [Header("Slots: The oak's screen (OakGarden.Beat). Each instead of the borrowed sound it has today")]
        [Tooltip("An ability is looked at.")]
        [SerializeField] private AudioCue oakLooked = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.5f };
        [Tooltip("An apple goes on its bough.")]
        [SerializeField] private AudioCue oakHung = new AudioCue { maxVoices = 1, priority = 7, bus = AudioBus.Ui, volume = 0.38f };
        [Tooltip("...and back to the basket.")]
        [SerializeField] private AudioCue oakTakenBack = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.5f };
        [Tooltip("It can't hang there.")]
        [SerializeField] private AudioCue oakRefused = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.5f };
        [Tooltip("A new apple lands in the basket.")]
        [SerializeField] private AudioCue oakLanded = new AudioCue { maxVoices = 3, priority = 6, bus = AudioBus.Ui, volume = 0.6f };
        [Tooltip("The very first apple plants the oak.")]
        [SerializeField] private AudioCue oakPlanted = new AudioCue { maxVoices = 1, priority = 9, bus = AudioBus.Ui, volume = 0.8f };

        public AudioMixer Mixer => mixer;
        public int MaxVoices => maxVoices;
        public float MinPitch => minPitch;
        public float MaxPitch => maxPitch;
        public float StrengthSilentBelow => strengthSilentBelow;
        public float StrengthFullAt => strengthFullAt;
        public float QuietestHit => quietestHit;
        public float SemitonesAtWeak => semitonesAtWeak;
        public float SemitonesAtStrong => semitonesAtStrong;
        public float UnknownStrength => unknownStrength;
        public ChainPitchBy ChainPitchBy => chainPitchBy;
        public ChainScale ChainScale => chainScale;
        public float[] TierSteps => tierSteps;
        public float TierHoldSeconds => tierHoldSeconds;
        public float MomentHoldSeconds => momentHoldSeconds;
        public float HeadroomShare => headroom;
        public float HeadroomSeconds => headroomSeconds;
        public float HeadroomLeast => headroomLeast;
        public float HourDelaySeconds => hourDelaySeconds;
        public float RefillDelaySeconds => refillDelaySeconds;
        public float StolenDelaySeconds => stolenDelaySeconds;
        public float DawnDelaySeconds => dawnDelaySeconds;
        public float WonDelaySeconds => wonDelaySeconds;
        public float LostAfterHowlSeconds => lostAfterHowlSeconds;
        public float TierReleaseSeconds => tierReleaseSeconds;
        public float CrowdTrim => crowdTrim;
        public float DropBelow => dropBelow;
        public float PanHalfWidth => panHalfWidth;
        public float TensionVolume => tensionVolume;
        public float TensionFullAt => tensionFullAt;
        public float TensionReach => tensionReach;
        public float TensionRiseSeconds => tensionRiseSeconds;
        public float TensionFallSeconds => tensionFallSeconds;
        public float UrgentBelowRoof => urgentBelowRoof;
        public float HighDropDelaySeconds => highDropDelaySeconds;
        public float UrgentGapSeconds => urgentGapSeconds;
        public float ChainPitchCapSemitones => chainPitchCapSemitones;
        public float LevelPitchCapSemitones => levelPitchCapSemitones;
        public int[] FallbackMilestones => fallbackMilestones;
        public int ChainEndCapRobots => chainEndCapRobots;
        public float BoomVolumeAtTop => boomVolumeAtTop;
        public float BoomDeepensTo => boomDeepensTo;
        public float RefillStaggerSeconds => refillStaggerSeconds;
        public float PanAmount => panAmount;
        public ChainContour[] ChainContours => chainContours;
        public int[] ChainStartDegrees => chainStartDegrees;
        public int ChainTopDegree => chainTopDegree;
        public float AmbienceEverySecondsMin => ambienceEverySecondsMin;
        public float AmbienceEverySecondsMax => ambienceEverySecondsMax;
        public float MusicFadeInSeconds => musicFadeInSeconds;
        public float MusicFadeSeconds => musicFadeSeconds;
        public float MusicAfterNight => musicAfterNight;
        public int PassesPerTune => passesPerTune;
        public float MusicTailSeconds => musicTailSeconds;
        public float MusicSeamSeconds => musicSeamSeconds;
        public float MusicSwitchSeconds => musicSwitchSeconds;
        public float MusicLeaveSeconds => musicLeaveSeconds;
        public float MusicDescentFadeFrom => musicDescentFadeFrom;
        public float MusicDuckTo => musicDuckTo;
        public float MusicDuckToBig => musicDuckToBig;
        public float MusicDuckSeconds => musicDuckSeconds;
        public float MusicDuckAttackSeconds => musicDuckAttackSeconds;
        public float MusicDuckReleaseSeconds => musicDuckReleaseSeconds;

        /// <summary>The low layer that goes with night tune i. Null = none.</summary>
        public AudioClip Tension(int tune) => nightTension != null && tune >= 0 && tune < nightTension.Length ? nightTension[tune] : null;

        /// <summary>The tunes of the day or of the night.</summary>
        public AudioClip[] Music(bool day) => day ? dayMusic : nightMusic;

        public AudioMixerGroup Group(AudioBus bus) =>
            bus == AudioBus.Music ? musicGroup : bus == AudioBus.Ui ? uiGroup : sfxGroup;

        public string VolumeParameter(AudioBus bus) =>
            bus == AudioBus.Music ? musicVolumeParameter : bus == AudioBus.Ui ? uiVolumeParameter : sfxVolumeParameter;

        /// <summary>
        /// A bus's volume in the mix, 0..1. The player's own levels are not here but in the save (NightSession.SoundLevel, MusicLevel; #182): this is
        /// an asset, and writing it in the editor's Play mode would keep.
        /// </summary>
        public float Volume(AudioBus bus) => bus == AudioBus.Music ? musicVolume : bus == AudioBus.Ui ? uiVolume : sfxVolume;

        public AudioCue Cue(SoundId id)
        {
            switch (id)
            {
                case SoundId.Throw: return throwRelease;
                case SoundId.Knock: return knock;
                case SoundId.StoneOnHold: return stoneOnHold;
                case SoundId.BallOnHold: return ballOnHold;
                case SoundId.BallOnBall: return ballOnBall;
                case SoundId.BallOnWall: return ballOnWall;
                case SoundId.StoneOnWall: return stoneOnWall;
                case SoundId.BodyOnRobot: return bodyOnRobot;
                case SoundId.BallLands: return ballLands;
                case SoundId.RobotSwept: return robotSwept;
                case SoundId.PegPlain: return pegPlain;
                case SoundId.PegBouncy: return pegBouncy;
                case SoundId.PegSplitter: return pegSplitter;
                case SoundId.StoneSplit: return stoneSplit;
                case SoundId.BombExploded: return bombExploded;
                case SoundId.PegRecharged: return pegRecharged;
                case SoundId.PegThrow: return pegThrow;
                case SoundId.PegPlaced: return pegPlaced;
                case SoundId.PegMerged: return pegMerged;
                case SoundId.Breach: return breach;
                case SoundId.StoneStolen: return stoneStolen;
                case SoundId.StoneAdded: return stoneAdded;
                case SoundId.DangerWarning: return dangerWarning;
                case SoundId.ComboMilestone: return comboMilestone;
                case SoundId.BigComboBoom: return bigComboBoom;
                case SoundId.HourReached: return hourReached;
                case SoundId.DawnReached: return dawnReached;
                case SoundId.NightWon: return nightWon;
                case SoundId.NightLost: return nightLost;
                case SoundId.NightAmbience: return nightAmbience;
                case SoundId.PostRunAppear: return postRunAppear;
                case SoundId.SlicePlaced: return slicePlaced;
                case SoundId.UiHover: return uiHover;
                case SoundId.UiClick: return uiClick;
                case SoundId.PegBonus: return pegBonus;
                case SoundId.PegGravity: return pegGravity;
                case SoundId.UiOpen: return uiOpen;
                case SoundId.UiBack: return uiBack;
                case SoundId.HighDrop: return highDrop;
                case SoundId.WolfPress: return wolfPress;
                case SoundId.WolfThrowsRemote: return wolfThrowsRemote;
                case SoundId.WolfHops: return wolfHops;
                case SoundId.WolfRuns: return wolfRuns;
                case SoundId.WolfHowls: return wolfHowls;
                case SoundId.TreeDrop: return treeDrop;
                case SoundId.JumperCrouch: return jumperCrouch;
                case SoundId.JumperLeap: return jumperLeap;
                case SoundId.DodgerLeap: return dodgerLeap;
                case SoundId.PathfinderMark: return pathfinderMark;
                case SoundId.PlungerOff: return plungerOff;
                case SoundId.Landslide: return landslide;
                case SoundId.ThiefCaught: return thiefCaught;
                case SoundId.WindUpStretch: return windUpStretch;
                case SoundId.WindUpReady: return windUpReady;
                case SoundId.HeavyThrow: return heavyThrow;
                case SoundId.OneMore: return oneMore;
                case SoundId.PegsReady: return pegsReady;
                case SoundId.WallBurns: return wallBurns;
                case SoundId.WallSplinters: return wallSplinters;
                case SoundId.WallBricks: return wallBricks;
                case SoundId.PegPicked: return pegPicked;
                case SoundId.PegTakenBack: return pegTakenBack;
                case SoundId.PegRefused: return pegRefused;
                case SoundId.TipsSign: return tipsSign;
                case SoundId.OakLooked: return oakLooked;
                case SoundId.OakHung: return oakHung;
                case SoundId.OakTakenBack: return oakTakenBack;
                case SoundId.OakRefused: return oakRefused;
                case SoundId.OakLanded: return oakLanded;
                case SoundId.OakPlanted: return oakPlanted;
                default: return null;
            }
        }

        /// <summary>The serialized field that holds a cue — the editor's clip filler matches files to it by this name.</summary>
        public static string FieldName(SoundId id)
        {
            string n = id == SoundId.Throw ? "throwRelease" : id.ToString();
            return char.ToLowerInvariant(n[0]) + n.Substring(1);
        }
    }
}
