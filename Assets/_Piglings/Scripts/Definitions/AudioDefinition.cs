using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Piglings.Definitions
{
    /// <summary>Which mixer group a sound plays through. Each has its own volume (the future settings menu, #111).</summary>
    public enum AudioBus { Sfx, Ui, Music }

    /// <summary>What drives the chain's rising pitch: the knock's depth (0, 1, 2…) or the chain's running robot count.</summary>
    public enum ChainPitchBy { Depth, RunningCount }

    /// <summary>
    /// How a chain climbs (P-audio-003, the checker's note: a ladder of notes, not of clonks). Pentatonic: 0, 2, 4, 7, 9, 12…
    /// semitones — every step a note that sounds right with the others. WholeTone: 0, 2, 4, 6… Free: Chain Semitones per step.
    /// </summary>
    public enum ChainScale { Pentatonic, WholeTone, Free }

    /// <summary>
    /// Every sound the game can play, by name. Code only — never saved in an asset — so its order may change freely.
    /// The definition maps each one to its AudioCue (AudioDefinition.Cue).
    /// </summary>
    public enum SoundId
    {
        Throw, Knock, StoneOnHold, BallOnHold, BallOnBall, BallOnWall, StoneOnWall, BodyOnRobot, BallLands, RobotSwept,
        PegPlain, PegBouncy, PegSplitter, StoneSplit, BombExploded, PegRecharged, PegThrow, PegPlaced, PegMerged,
        Breach, StoneStolen, StoneAdded, DangerWarning, ComboMilestone, BigComboBoom,
        HourReached, DawnReached, NightWon, NightLost, NightAmbience, PostRunAppear, SlicePlaced, UiHover, UiClick,
        PegBonus, PegGravity, UiOpen, UiBack,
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
        [Tooltip("While it plays, every other sound effect is ducked (Duck section) — so it can't be masked. The Web mixer can't duck, so code does.")]
        public bool ducksOthers;
        [Tooltip("The music dips under it (Music section), deeper for a harder hit. For the hits that tell how strong a chain is. A cue that ducks others dips the music too.")]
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
    /// a chain's depth shape the sound, and every cue. Read by AudioDirector (Presentation); the future settings menu
    /// (#111) writes the three bus volumes. Defaults below only seed a new asset — tune in the asset.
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
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.32f;
        [Tooltip("The headroom of the whole mix: the Web has no limiter, so above about 0.45 a big chain can clip (Tools/Audio/measure_mix.py).")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.45f;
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
        [Tooltip("The duck under the boom at the cap (at the top milestone it is Duck To): bigger chains clear more room.")]
        [SerializeField, Range(0f, 1f)] private float duckToAtCap = 0.35f;
        [Tooltip("Refilled stones each play the Stone Added cue, one after another this many seconds apart, rising.")]
        [SerializeField, Range(0f, 0.5f)] private float refillStaggerSeconds = 0.09f;
        [Tooltip("How far left / right a sound pans with its place on screen (0 = centre).")]
        [SerializeField, Range(0f, 1f)] private float panAmount = 0.3f;

        [Header("Duck (the danger cue and the big boom stay on top: P-audio-004 / 005)")]
        [Tooltip("Other sound effects play at this share while a ducking cue plays.")]
        [SerializeField, Range(0f, 1f)] private float duckTo = 0.6f;
        [Tooltip("How long the duck holds after a ducking cue starts (real seconds).")]
        [SerializeField, Min(0f)] private float duckSeconds = 0.4f;
        [Tooltip("Then they come back to full over this long.")]
        [SerializeField, Min(0f)] private float duckReleaseSeconds = 0.25f;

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
        [SerializeField] private AudioCue nightAmbience = new AudioCue { maxVoices = 2, priority = 0, volume = 0.3f, volumeJitter = 0.4f, pitchJitterSemitones = 2f };

        [Header("Cues: the throw and the hits")]
        [SerializeField] private AudioCue throwRelease = new AudioCue { maxVoices = 2, priority = 6, volume = 0.6f };
        [SerializeField] private AudioCue knock = new AudioCue { followsStrength = true, chainSemitones = 1f, maxVoices = 4, cooldown = 0.02f, priority = 7, pitchJitterSemitones = 0.15f, strengthPitch = 0.25f, volume = 1f, ducksMusic = true };
        [SerializeField] private AudioCue stoneOnHold = new AudioCue { followsStrength = true, maxVoices = 3, priority = 4, volume = 0.7f };
        [SerializeField] private AudioCue ballOnHold = new AudioCue { followsStrength = true, maxVoices = 3, cooldown = 0.04f, priority = 2, volume = 0.5f };
        [SerializeField] private AudioCue ballOnBall = new AudioCue { followsStrength = true, maxVoices = 3, cooldown = 0.04f, priority = 3, volume = 0.42f, ducksMusic = true };
        [SerializeField] private AudioCue ballOnWall = new AudioCue { followsStrength = true, maxVoices = 2, cooldown = 0.05f, priority = 2, volume = 0.6f, ducksMusic = true };
        [SerializeField] private AudioCue stoneOnWall = new AudioCue { followsStrength = true, maxVoices = 2, priority = 5, volume = 0.95f, ducksMusic = true };
        [SerializeField] private AudioCue bodyOnRobot = new AudioCue { followsStrength = true, maxVoices = 2, priority = 3, volume = 0.9f, ducksMusic = true };
        [SerializeField] private AudioCue ballLands = new AudioCue { maxVoices = 3, cooldown = 0.05f, priority = 1, volume = 0.6f };
        [SerializeField] private AudioCue robotSwept = new AudioCue { maxVoices = 2, cooldown = 0.08f, priority = 2, volume = 0.5f };

        [Header("Cues: pegs")]
        [SerializeField] private AudioCue pegPlain = new AudioCue { followsStrength = true, levelSemitones = 2f, maxVoices = 3, priority = 4 };
        [SerializeField] private AudioCue pegBouncy = new AudioCue { followsStrength = true, levelSemitones = 2f, maxVoices = 3, priority = 6, volume = 1f };
        [Tooltip("The gold peg's bonus, on top of its spring. Higher for a bigger bonus.")]
        [SerializeField] private AudioCue pegBonus = new AudioCue { levelSemitones = 2f, levelOnScale = true, maxVoices = 2, cooldown = 0.06f, priority = 8, pitchJitterSemitones = 0.2f, volume = 0.8f };
        [Tooltip("The gravity peg (#120): what hits it starts falling up.")]
        [SerializeField] private AudioCue pegGravity = new AudioCue { levelSemitones = 2f, maxVoices = 2, cooldown = 0.15f, priority = 8, volume = 0.8f };
        [SerializeField] private AudioCue pegSplitter = new AudioCue { followsStrength = true, levelSemitones = 2f, maxVoices = 2, priority = 6, volume = 0.8f };
        [SerializeField] private AudioCue stoneSplit = new AudioCue { levelSemitones = 2f, maxVoices = 2, priority = 7 };
        [SerializeField] private AudioCue bombExploded = new AudioCue { levelSemitones = -1.5f, maxVoices = 2, cooldown = 0.05f, priority = 9, volume = 1f, ducksMusic = true };
        [SerializeField] private AudioCue pegRecharged = new AudioCue { maxVoices = 2, priority = 3, volume = 0.09f };
        [SerializeField] private AudioCue pegThrow = new AudioCue { maxVoices = 1, priority = 5, volume = 0.6f };
        [SerializeField] private AudioCue pegPlaced = new AudioCue { maxVoices = 1, priority = 6 };
        [SerializeField] private AudioCue pegMerged = new AudioCue { levelSemitones = 3f, maxVoices = 1, priority = 7, volume = 0.6f };

        [Header("Cues: the wall and the night")]
        [SerializeField] private AudioCue breach = new AudioCue { maxVoices = 2, cooldown = 0.2f, priority = 8, volume = 0.45f };
        [SerializeField] private AudioCue stoneStolen = new AudioCue { maxVoices = 2, priority = 7, volume = 0.45f };
        [SerializeField] private AudioCue stoneAdded = new AudioCue { levelSemitones = 1f, levelOnScale = true, maxVoices = 4, cooldown = 0f, priority = 5, pitchJitterSemitones = 0f };
        [SerializeField] private AudioCue dangerWarning = new AudioCue { maxVoices = 1, cooldown = 1.2f, priority = 10, pitchJitterSemitones = 0f, volume = 0.9f, ducksOthers = true };
        [SerializeField] private AudioCue comboMilestone = new AudioCue { levelSemitones = 4f, maxVoices = 1, priority = 9, pitchJitterSemitones = 0f, volume = 0.6f };
        [SerializeField] private AudioCue bigComboBoom = new AudioCue { maxVoices = 1, cooldown = 0.5f, priority = 10, pitchJitterSemitones = 0.3f, volume = 1f, ducksOthers = true };
        [SerializeField] private AudioCue hourReached = new AudioCue { levelSemitones = 2f, levelOnScale = true, maxVoices = 1, priority = 9, pitchJitterSemitones = 0f, ducksOthers = true, volume = 1f };
        [SerializeField] private AudioCue dawnReached = new AudioCue { maxVoices = 1, priority = 10, pitchJitterSemitones = 0f, volume = 0.8f };
        [SerializeField] private AudioCue nightWon = new AudioCue { maxVoices = 1, priority = 10, pitchJitterSemitones = 0f };
        [SerializeField] private AudioCue nightLost = new AudioCue { maxVoices = 1, priority = 10, pitchJitterSemitones = 0f };

        [Header("Cues: flow and UI")]
        [SerializeField] private AudioCue postRunAppear = new AudioCue { maxVoices = 1, priority = 8, bus = AudioBus.Ui, pitchJitterSemitones = 0f };
        [SerializeField] private AudioCue slicePlaced = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui };
        [SerializeField] private AudioCue uiHover = new AudioCue { maxVoices = 1, cooldown = 0.05f, priority = 4, bus = AudioBus.Ui, volume = 0.5f };
        [SerializeField] private AudioCue uiClick = new AudioCue { maxVoices = 2, priority = 8, bus = AudioBus.Ui, volume = 0.9f };
        [Tooltip("Going to a corner of the barn (the tower, a picker), and back.")]
        [SerializeField] private AudioCue uiOpen = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.6f };
        [SerializeField] private AudioCue uiBack = new AudioCue { maxVoices = 1, priority = 6, bus = AudioBus.Ui, volume = 0.6f };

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
        public float DuckTo => duckTo;
        public float DuckSeconds => duckSeconds;
        public float DuckReleaseSeconds => duckReleaseSeconds;
        public float ChainPitchCapSemitones => chainPitchCapSemitones;
        public float LevelPitchCapSemitones => levelPitchCapSemitones;
        public int[] FallbackMilestones => fallbackMilestones;
        public int ChainEndCapRobots => chainEndCapRobots;
        public float BoomVolumeAtTop => boomVolumeAtTop;
        public float DuckToAtCap => duckToAtCap;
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

        /// <summary>The tunes of the day or of the night.</summary>
        public AudioClip[] Music(bool day) => day ? dayMusic : nightMusic;

        public AudioMixerGroup Group(AudioBus bus) =>
            bus == AudioBus.Music ? musicGroup : bus == AudioBus.Ui ? uiGroup : sfxGroup;

        public string VolumeParameter(AudioBus bus) =>
            bus == AudioBus.Music ? musicVolumeParameter : bus == AudioBus.Ui ? uiVolumeParameter : sfxVolumeParameter;

        /// <summary>
        /// A bus's volume, 0..1. These are the defaults. The settings menu (#111) must keep the player's volumes in the profile
        /// (the save) and apply them through SetVolume at load: in the editor's Play mode, SetVolume writes the asset itself.
        /// </summary>
        public float Volume(AudioBus bus) => bus == AudioBus.Music ? musicVolume : bus == AudioBus.Ui ? uiVolume : sfxVolume;

        public void SetVolume(AudioBus bus, float volume)
        {
            volume = Mathf.Clamp01(volume);
            if (bus == AudioBus.Music) musicVolume = volume; else if (bus == AudioBus.Ui) uiVolume = volume; else sfxVolume = volume;
        }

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
