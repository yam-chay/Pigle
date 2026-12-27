using System;
using Piglings.Simulation;

namespace Piglings.Presentation
{
    /// <summary>A moment on the hill worth a sound (#182). WolfbotDrops: one lets go of the tree (WolfHillView says it, the rest are the wolf's).</summary>
    public enum WolfBeat { Presses, ThrowsRemote, Hops, Runs, Howls, WolfbotDrops }

    /// <summary>
    /// The wolf's acting (#170): a mood is a short scene, a pose is numbers, and every number eases to where the scene wants it, so moods never snap.
    /// In his own units (WolfParts), y down, angles in radians. It says how he stands; WolfRig lays his parts by it. Engine-free (CoreCheck).
    /// </summary>
    public sealed class WolfActor
    {
        /// <summary>One way to stand. The back hand (H) holds the remote, the front one (F) presses it.</summary>
        public struct Pose
        {
            public float Down, Lean, Head, Jaw, Ear, BackX, BackY, FrontX, FrontY, Remote, Eye, Brow, Tail, Y, Face;
            /// <summary>0..1: how much light finds him.</summary>
            public float Light;

            public static Pose Rest => new Pose { BackX = -84f, BackY = -138f, FrontX = -58f, FrontY = -150f, Remote = -0.12f, Eye = 1f, Face = 1f };

            public void Toward(in Pose to, float k)
            {
                Down += (to.Down - Down) * k; Lean += (to.Lean - Lean) * k; Head += (to.Head - Head) * k; Jaw += (to.Jaw - Jaw) * k;
                Ear += (to.Ear - Ear) * k; BackX += (to.BackX - BackX) * k; BackY += (to.BackY - BackY) * k; FrontX += (to.FrontX - FrontX) * k;
                FrontY += (to.FrontY - FrontY) * k; Remote += (to.Remote - Remote) * k; Eye += (to.Eye - Eye) * k; Brow += (to.Brow - Brow) * k;
                Tail += (to.Tail - Tail) * k; Y += (to.Y - Y) * k; Face += (to.Face - Face) * k; Light += (to.Light - Light) * k;
            }
        }

        /// <summary>His thumb goes down this long after he starts to press.</summary>
        public const float PressAt = 0.42f;
        private const float ThrowAt = 0.86f, HurryAt = 0.9f;
        /// <summary>How long he runs before he is behind the hill.</summary>
        public const float RunSeconds = 3f;

        private Pose _now = Pose.Rest;
        private float _time, _seconds, _shown;
        private bool _pressed, _threw;
        private float _vx, _vy, _spin;
        private int _bounces;

        public WolfMood Mood { get; private set; } = WolfMood.Idle;
        /// <summary>For the sound: his thumb goes down, the remote leaves his hand, a hop, a run or a howl begins.</summary>
        public event Action<WolfBeat> Beat;
        public Pose Now => _now;
        /// <summary>Seconds in this mood.</summary>
        public float Seconds => _seconds;
        public bool Holds { get; private set; } = true;
        /// <summary>The thrown remote, from his feet.</summary>
        public float RemoteX { get; private set; }
        public float RemoteY { get; private set; }
        public float RemoteTurn { get; private set; }
        /// <summary>Seconds since his thumb went down.</summary>
        public float SincePress { get; private set; } = 99f;
        /// <summary>Running: how far along the hill he is, and how far behind it he went down.</summary>
        public float RunX { get; private set; }
        public float Sunk { get; private set; }
        /// <summary>-1..1 while he runs: where his legs are.</summary>
        public float Stride => Mood == WolfMood.Runs && _seconds > HurryAt ? (float)Math.Sin(_seconds * 13f) : 0f;
        public bool Gone => Mood == WolfMood.Runs && _seconds >= RunSeconds;
        /// <summary>He is behind the hill, or on his way there.</summary>
        public bool Behind => Mood == WolfMood.Runs && _seconds > 1.5f;
        /// <summary>Nothing he does now would be cut.</summary>
        public bool Free => Mood == WolfMood.Idle || Mood == WolfMood.Watches || Mood == WolfMood.Worried;

        public void Set(WolfMood mood)
        {
            Mood = mood;
            _seconds = 0f;
            _pressed = _threw = false;
            Holds = true;
            RunX = Sunk = 0f;
            if (mood == WolfMood.Hops) Beat?.Invoke(WolfBeat.Hops);
            else if (mood == WolfMood.Runs) Beat?.Invoke(WolfBeat.Runs);
            else if (mood == WolfMood.Howls) Beat?.Invoke(WolfBeat.Howls);
        }

        /// <summary>Another night, or he comes back.</summary>
        public void Reset() { Set(WolfMood.Idle); _now = Pose.Rest; SincePress = 99f; }

        /// <summary>A mood picked by hand stays this long, for the ones that otherwise follow the game.</summary>
        public void Show(WolfMood mood) { Set(mood); _shown = 3f; }

        /// <param name="watch">A stone is in the air.</param>
        /// <param name="worry">And its chain is getting big.</param>
        public void Step(float dt, bool watch, bool worry)
        {
            if (dt <= 0f) return;
            _time += dt; _seconds += dt; SincePress += dt;
            if (Free)
            {
                _shown -= dt;
                if (_shown <= 0f) Mood = worry ? WolfMood.Worried : watch ? WolfMood.Watches : WolfMood.Idle;
            }
            var to = Pose.Rest;
            float m = _seconds;
            switch (Mood)
            {
                case WolfMood.Idle:
                    to.Tail = Sin(_time * 1.3f) * 0.12f; to.Down = Sin(_time * 1.7f) * 2f; to.Head = Sin(_time * 0.6f) * 0.04f;
                    break;
                case WolfMood.Watches: to.Lean = -0.05f; break;
                case WolfMood.Worried:
                    to.Lean = -0.05f; to.Eye = 1.6f; to.Brow = -0.2f; to.Ear = 0.3f; to.Jaw = 0.12f; to.Down = 6f; to.Light = 0.3f;
                    break;
                case WolfMood.Presses:
                    if (m < 0.4f) { to.FrontX = -70f; to.FrontY = -205f; to.Down = -4f; to.Light = 0.5f; to.Ear = -0.1f; }
                    else { to.FrontY = -146f; to.Down = 10f; to.Lean = -0.1f; to.Light = 0.6f; to.Eye = 1.25f; to.Brow = 0.12f; }
                    if (m >= PressAt && !_pressed) { _pressed = true; SincePress = 0f; Beat?.Invoke(WolfBeat.Presses); }
                    if (m > 1.3f) Set(WolfMood.Idle);
                    break;
                case WolfMood.Winces:
                    to.Ear = 0.5f; to.Down = 9f; to.Head = 0.12f; to.Eye = 0.45f; to.Brow = 0.3f; to.Light = 0.25f;
                    if (m > 0.8f) Set(WolfMood.Idle);
                    break;
                case WolfMood.Hops:
                    to.Y = -Math.Abs(Sin(m * 9f)) * 20f; to.Jaw = 0.32f; to.Eye = 0.55f; to.Brow = -0.2f; to.Head = 0.12f + Sin(m * 18f) * 0.05f;
                    to.FrontX = -70f + Sin(m * 18f) * 7f; to.FrontY = -120f; to.BackX = -88f; to.BackY = -116f;
                    to.Tail = Sin(m * 12f) * 0.3f; to.Ear = -0.1f; to.Light = 0.9f;
                    if (m > 1.9f) Set(WolfMood.Idle);
                    break;
                case WolfMood.Rages: Rage(ref to, m); break;
                case WolfMood.Howls:
                    to.Light = 1f; to.Head = 0.85f; to.Jaw = 0.5f; to.Eye = 0.12f; to.Ear = 0.45f; to.Lean = 0.1f; to.BackX = -50f; to.BackY = -300f + Sin(m * 5f) * 6f;
                    to.FrontX = -70f; to.FrontY = -170f; to.Remote = 0.2f; to.Tail = 0.35f; to.Down = -6f;
                    break;
                case WolfMood.Runs:
                    if (m < HurryAt) { to.Light = 1f; to.FrontX = -86f; to.FrontY = -236f; to.BackX = -60f; to.BackY = -120f; to.Lean = 0.16f; to.Down = 12f; to.Eye = 0.2f; to.Ear = 0.5f; to.Jaw = 0.25f; }
                    else
                    {
                        to.Light = 0.6f; to.Face = -1f; to.Lean = -0.2f; to.Ear = 0.4f; to.Jaw = 0.2f; to.Y = -Math.Abs(Sin(m * 13f)) * 14f;
                        RunX = Math.Min(1f, (m - HurryAt) / 1.5f) * 190f;
                        Sunk = Math.Max(0f, m - 1.5f) * 250f;
                    }
                    break;
            }
            _now.Toward(to, 1f - (float)Math.Exp(-dt * (Mood == WolfMood.Rages || Mood == WolfMood.Presses ? 16f : 10f)));
            if (!Holds) Fly(dt);
        }

        // He stares, lifts the remote over his head, throws it, stamps with both fists, then bends down and has it again.
        private void Rage(ref Pose to, float m)
        {
            to.Light = 1f; to.Brow = 0.35f; to.Jaw = 0.4f;
            if (m < 0.45f) { to.Eye = 1.7f; to.Brow = -0.25f; to.Ear = -0.15f; to.BackY = -120f; to.Down = -6f; }
            else if (m < 0.85f) { to.BackX = -26f; to.BackY = -330f; to.FrontX = -60f; to.FrontY = -300f; to.Lean = 0.12f; to.Down = -10f; }
            else if (m < 2.3f)
            {
                if (m >= ThrowAt && !_threw)
                {
                    _threw = true; Holds = false; _bounces = 0;
                    RemoteX = -60f; RemoteY = -300f; RemoteTurn = 0f; _vx = -50f; _vy = 620f; _spin = 9f;
                    Beat?.Invoke(WolfBeat.ThrowsRemote);
                }
                float w = Sin(m * 17f);
                to.BackX = -86f; to.BackY = -150f + w * 46f; to.FrontX = -34f; to.FrontY = -150f - w * 46f; to.Y = -Math.Max(0f, w) * 10f;
                to.Lean = -0.12f; to.Head = -0.08f; to.Ear = 0.25f;
            }
            else if (m < 3f) { to.Light = 0.4f; to.Jaw = 0f; to.Down = 46f; to.Lean = -0.24f; to.BackX = -96f; to.BackY = -34f; to.FrontX = -60f; to.FrontY = -60f; to.Ear = 0.4f; to.Brow = 0.2f; }
            else
            {
                Holds = true;
                to.Light = 0f; to.Jaw = 0f; to.Ear = 0.3f;
                if (m > 3.7f) Set(WolfMood.Idle);
            }
        }

        private void Fly(float dt)
        {
            const float ground = -14f;
            _vy += 1900f * dt;
            if (RemoteY >= ground && _vy > 0f)
            {
                RemoteY = ground; _bounces++;
                _vy *= -0.42f; _vx *= 0.45f; _spin *= -0.5f;
                if (_bounces > 3) { _vx = _vy = _spin = 0f; RemoteTurn += (1.5f + 6.283185f * (float)Math.Round((RemoteTurn - 1.5f) / 6.283185f) - RemoteTurn) * 0.3f; }
            }
            RemoteX += _vx * dt; RemoteY = Math.Min(ground, RemoteY + _vy * dt); RemoteTurn += _spin * dt;
        }

        private static float Sin(float x) => (float)Math.Sin(x);
    }
}
