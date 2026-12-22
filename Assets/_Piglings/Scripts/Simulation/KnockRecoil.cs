using System;

namespace Piglings.Simulation
{
    /// <summary>The robot's recoil settings (RobotDefinition ▸ Knock-loose reaction), as plain numbers.</summary>
    public readonly struct RecoilSettings
    {
        public readonly bool Enabled;
        public readonly float DistancePerSpeed, MaxDistance, TiltPerSpeed, MaxTiltDegrees, Seconds, Snap, SpinOnsetShare;

        public RecoilSettings(bool enabled, float distancePerSpeed, float maxDistance, float tiltPerSpeed, float maxTiltDegrees,
                              float seconds, float snap, float spinOnsetShare)
        {
            Enabled = enabled; DistancePerSpeed = distancePerSpeed; MaxDistance = maxDistance; TiltPerSpeed = tiltPerSpeed;
            MaxTiltDegrees = maxTiltDegrees; Seconds = seconds; Snap = snap; SpinOnsetShare = spinOnsetShare;
        }
    }

    /// <summary>Where the recoil puts the robot at one moment of the Break hold: an offset from where it was hit, and a turn.</summary>
    public readonly struct RecoilPose
    {
        public readonly float OffsetX, OffsetY;
        /// <summary>Degrees, positive = anticlockwise (Unity 2D).</summary>
        public readonly float AngleDegrees;

        public RecoilPose(float offsetX, float offsetY, float angleDegrees)
        {
            OffsetX = offsetX; OffsetY = offsetY; AngleDegrees = angleDegrees;
        }

        public bool IsZero => OffsetX == 0f && OffsetY == 0f && AngleDegrees == 0f;
    }

    /// <summary>
    /// The instant recoil (#83 round 2, Yam's option (c), 2026-12-22): the push itself waits for the Break hold (the flail
    /// Yam approved in #84), but the hit must read on the frame it lands. So during the hold the robot — still holding on —
    /// gives way a little in the push's direction, leans with it, and starts turning the way the hit spins it:
    ///
    ///   distance = min(Distance Per Speed × push speed, Max Distance), along the push
    ///   lean     = −Tilt Per Speed × push x, capped at ± Max Tilt (a push to the right leans its top to the right)
    ///   both ease in: Snap share on the very first frame (it shows through a full hit-stop freeze), then an ease-out to
    ///   all of it by Recoil Seconds, and it stays there until the ball drops
    ///   spin     = Spin Onset Share × the hit's own spin (°/s), turning from the hit on — so at the drop the ball is
    ///   already turning the right way, and the full spin takes over from there
    ///
    /// All from the KnockResult worked out at the hit, so a harder or more off-centre hit recoils, leans and turns more.
    /// No push (the sweep, push off, or Enabled off) = no recoil. Engine-free so Tools/CoreCheck can check it.
    /// </summary>
    public static class KnockRecoil
    {
        public static RecoilPose At(float elapsed, in KnockResult knock, in RecoilSettings s)
        {
            if (!s.Enabled || !knock.HasPush || !(elapsed >= 0f)) return default;

            float speed = knock.Speed;
            float ease = Ease(elapsed, s.Seconds, s.Snap);

            float distance = Math.Min(Math.Max(0f, s.DistancePerSpeed) * speed, Math.Max(0f, s.MaxDistance)) * ease;
            float ox = speed > 0f ? knock.VelocityX / speed * distance : 0f;
            float oy = speed > 0f ? knock.VelocityY / speed * distance : 0f;

            float maxTilt = Math.Max(0f, s.MaxTiltDegrees);
            float lean = Math.Max(-maxTilt, Math.Min(-Math.Max(0f, s.TiltPerSpeed) * knock.VelocityX, maxTilt)) * ease;

            float turn = knock.SpinDegrees * Math.Max(0f, s.SpinOnsetShare) * elapsed;
            return new RecoilPose(ox, oy, lean + turn);
        }

        /// <summary>
        /// 0 → 1 over <paramref name="seconds"/>: <paramref name="snap"/> at once, the rest eased out (fast, then settling).
        /// Seconds 0 = all of it at once.
        /// </summary>
        public static float Ease(float elapsed, float seconds, float snap)
        {
            float s0 = Math.Max(0f, Math.Min(snap, 1f));
            if (!(seconds > 0f)) return 1f;
            float u = Math.Max(0f, Math.Min(elapsed / seconds, 1f));
            float outQuad = 1f - (1f - u) * (1f - u);
            return s0 + (1f - s0) * outQuad;
        }
    }
}
