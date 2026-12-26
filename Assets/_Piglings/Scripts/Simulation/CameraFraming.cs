using System;

namespace Piglings.Simulation
{
    /// <summary>
    /// A camera frame: the centre height, the orthographic size (half the visible height) and a sideways offset X from where
    /// the camera stands in the scene. X is 0 for every whole-barn frame (Night, Doors, Barn room, Tower); only the barn's
    /// picker spots (#107: the peg shelf, the stones, the pig) sit to one side.
    /// </summary>
    public readonly struct CameraPose
    {
        public readonly float Y;
        public readonly float Size;
        public readonly float X;

        public CameraPose(float y, float size, float x = 0f) { Y = y; Size = size; X = x; }

        public override string ToString() => X == 0f ? $"y {Y:0.##}, size {Size:0.##}" : $"x {X:0.##}, y {Y:0.##}, size {Size:0.##}";
    }

    /// <summary>The shape of a camera move (M10.S): slow at both ends, or one end at full speed — so two moves can join
    /// across a scene reload at the same speed (the descent eases in, the boot after the reload eases out).</summary>
    public enum CameraEase { InOut, In, Out }

    /// <summary>
    /// The camera's maths, engine-free so Tools/CoreCheck can check it (like BreachTiming): the ease of a move between
    /// two frames, and the Tower frame fitted to the built tower. CameraDirector does the moving with it.
    /// </summary>
    public static class CameraFraming
    {
        /// <summary>Ease in-out (smoothstep): slow away from a frame, slow into the next, never past it. t is clamped to 0..1.</summary>
        public static float Ease(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The ease of a given shape: InOut (smoothstep), In (t²: slow away, full speed at the end), Out (slow into the end,
        /// full speed at the start). t is clamped to 0..1.
        /// </summary>
        public static float Ease(float t, CameraEase shape)
        {
            t = Clamp01(t);
            switch (shape)
            {
                case CameraEase.In: return t * t;
                case CameraEase.Out: return 1f - (1f - t) * (1f - t);
                default: return Ease(t);
            }
        }

        /// <summary>
        /// How long an In or Out move over <paramref name="distance"/> takes so its full-speed end moves at
        /// <paramref name="peakSpeed"/> (t² over T seconds ends at 2·d / T): T = 2·d / speed, never below
        /// <paramref name="minSeconds"/>. Two moves timed this way meet at the same speed.
        /// </summary>
        public static float SecondsAtPeakSpeed(float distance, float peakSpeed, float minSeconds = 0.1f)
        {
            if (peakSpeed <= 0f) return minSeconds;
            float seconds = 2f * Math.Abs(distance) / peakSpeed;
            return seconds < minSeconds ? minSeconds : seconds;
        }

        /// <summary>The pose t (0..1, already eased or not) of the way from one frame to another.</summary>
        public static CameraPose Between(CameraPose from, CameraPose to, float t)
        {
            t = Clamp01(t);
            return new CameraPose(from.Y + (to.Y - from.Y) * t, from.Size + (to.Size - from.Size) * t, from.X + (to.X - from.X) * t);
        }

        /// <summary>
        /// The same way, for going far in to one thing or back out of it (#159): everything grows by the same share at every moment, so the speed
        /// feels even, and what the camera goes to moves straight to its place in the picture. A plain mix of the sizes rushes at the near end.
        /// </summary>
        public static CameraPose Dive(CameraPose from, CameraPose to, float t)
        {
            t = Clamp01(t);
            if (from.Size <= 0f || to.Size <= 0f || Math.Abs(to.Size - from.Size) < 1e-4f) return Between(from, to, t);
            // How big a world unit looks at the start, at the end and now.
            double a = 1.0 / from.Size, b = 1.0 / to.Size, now = a * Math.Pow(b / a, t);
            double share = (now - a) / (b - a), old = a * (1 - share) / now, near = b * share / now;
            return new CameraPose((float)(from.Y * old + to.Y * near), (float)(1.0 / now), (float)(from.X * old + to.X * near));
        }

        /// <summary>
        /// The whole tower in view: from <paramref name="bottomY"/> (the ground under the barn) to <paramref name="topY"/>
        /// (the top of Barn_Top and the pig), plus <paramref name="margin"/> on every side. Wide enough for the barn too:
        /// on a narrow screen (small aspect) the size grows until <paramref name="halfWidth"/> + margin fits across.
        /// </summary>
        public static CameraPose Tower(float bottomY, float topY, float halfWidth, float margin, float aspect)
        {
            if (topY < bottomY) { float swap = topY; topY = bottomY; bottomY = swap; }
            margin = Math.Max(0f, margin);
            float size = (topY - bottomY) / 2f + margin;
            if (aspect > 0f) size = Math.Max(size, (Math.Max(0f, halfWidth) + margin) / aspect);
            return new CameraPose((topY + bottomY) / 2f, Math.Max(0.01f, size));
        }

        /// <summary>
        /// The Night frame from the built tower: a fixed bottom (<paramref name="bottomY"/>, where the wall's play area
        /// starts — the same on every night) up to <paramref name="topY"/> (the roof: Barn_Top and the pig). A taller
        /// tower zooms out upward; the bottom never moves. <paramref name="skyShare"/> of the picture (#139: 0.15) stays free
        /// over the roof, for the night's stars: the camera stands that much further back.
        /// </summary>
        public static CameraPose Night(float bottomY, float topY, float skyShare = 0f)
        {
            if (topY < bottomY) { float swap = topY; topY = bottomY; bottomY = swap; }
            float sky = skyShare < 0f ? 0f : skyShare > 0.9f ? 0.9f : skyShare;
            float size = Math.Max(0.01f, (topY - bottomY) / (1f - sky) / 2f);
            return new CameraPose(bottomY + size, size);
        }

        /// <summary>
        /// The night's summary (#154): the whole barn, from the ground (y 0) to <paramref name="topY"/>, small under a big sky: <paramref name="skyShare"/> of
        /// the picture is over it and <paramref name="groundShare"/> under it, on every tower, because the page is laid out around it.
        /// </summary>
        public static CameraPose Summary(float topY, float skyShare, float groundShare)
        {
            float tall = Math.Max(0.01f, topY) / Math.Max(0.1f, 1f - skyShare - groundShare);
            return new CameraPose(tall * (0.5f - groundShare), tall / 2f);
        }

        /// <summary>
        /// A picker spot in the barn (#107): a frame centred on a thing (its bounds' centre, relative to the camera's home x),
        /// tall enough to show it with <paramref name="padding"/> (a share of its height) around it, and never closer than
        /// <paramref name="minSize"/> — a small thing doesn't fill the screen. The picker's panel sits beside it.
        /// </summary>
        public static CameraPose Spot(float centreX, float centreY, float halfHeight, float padding, float minSize, float homeX)
        {
            float size = Math.Abs(halfHeight) * (1f + Math.Max(0f, padding));
            if (size < minSize) size = minSize;
            return new CameraPose(centreY, Math.Max(0.01f, size), centreX - homeX);
        }

        /// <summary>
        /// A picker spot with a panel beside it: the whole thing — width and height — inside the free part of the frame.
        /// <paramref name="freeFrom"/>..<paramref name="freeTo"/> is that part, as shares of the panel's frame from its left edge (0..1).
        /// The panels are laid out in a centred <paramref name="panelAspect"/> box (GameFrameRect), so in a wider view the free part
        /// is a share of that box, not of the view. Never closer than <paramref name="minSize"/>; the thing sits in the middle of the free part.
        /// </summary>
        public static CameraPose SpotBeside(float centreX, float centreY, float halfWidth, float halfHeight, float padding, float minSize,
                                            float homeX, float freeFrom, float freeTo, float aspect, float panelAspect)
        {
            float box = Math.Max(0.01f, Math.Min(aspect, panelAspect));
            float free = Math.Max(0.01f, freeTo - freeFrom);
            float size = Spot(centreX, centreY, halfHeight, padding, minSize, homeX).Size;
            size = Math.Max(size, Math.Abs(halfWidth) / (free * box));
            float freeCentre = (freeFrom + freeTo - 1f) * size * box;   // from the frame's centre
            return new CameraPose(centreY, size, centreX - homeX - freeCentre);
        }

        /// <summary>How far the camera's centre travels between two frames (world units): up / down and sideways together.</summary>
        public static float Distance(CameraPose from, CameraPose to)
        {
            float dx = to.X - from.X, dy = to.Y - from.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
