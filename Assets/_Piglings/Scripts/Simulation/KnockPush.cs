using System;

namespace Piglings.Simulation
{
    /// <summary>The robot's knock settings (RobotDefinition), as plain numbers so the maths stays engine-free.</summary>
    public readonly struct KnockSettings
    {
        public readonly float Share, TangentRatio, MinSpeed, KneeSpeed, CeilingSpeed, SpinShare, MaxSpinDegrees;

        public KnockSettings(float share, float tangentRatio, float minSpeed, float kneeSpeed, float ceilingSpeed,
                             float spinShare, float maxSpinDegrees)
        {
            Share = share; TangentRatio = tangentRatio; MinSpeed = minSpeed; KneeSpeed = kneeSpeed;
            CeilingSpeed = ceilingSpeed; SpinShare = spinShare; MaxSpinDegrees = maxSpinDegrees;
        }

        /// <summary>Share and Min Speed at 0: the robot ignores the hit, as before #83.</summary>
        public bool Off => !(Share > 0f) && !(MinSpeed > 0f);
    }

    /// <summary>What one hit does to the robot's ball: the velocity and spin it starts falling with, and how hard the hit was.</summary>
    public readonly struct KnockResult
    {
        /// <summary>The ball's starting velocity (units/s). Zero = no push.</summary>
        public readonly float VelocityX, VelocityY;
        /// <summary>The spin the hit gives it (degrees/s, positive = anticlockwise, Unity 2D).</summary>
        public readonly float SpinDegrees;
        /// <summary>
        /// How hard the hit was, whatever the push settings: the closing speed along the contact normal, weighted by the
        /// two masses (units/s). The impact hit-stop scales by this, so a hard hit stops time even with the push off.
        /// </summary>
        public readonly float ImpactSpeed;

        public KnockResult(float vx, float vy, float spinDegrees, float impactSpeed)
        {
            VelocityX = vx; VelocityY = vy; SpinDegrees = spinDegrees; ImpactSpeed = impactSpeed;
        }

        public float Speed => MathF.Sqrt(VelocityX * VelocityX + VelocityY * VelocityY);
        public bool HasPush => VelocityX != 0f || VelocityY != 0f;
    }

    /// <summary>
    /// The knock-loose reaction (#83 round 2, Yam: "where the hit lands and how hard it is should shape how the object
    /// reacts"). The robot is a disc; whatever hit it hit it at a point on its rim, so the reaction comes from that
    /// contact, like a real collision:
    ///
    ///   normal n     = from the contact point into the robot's centre (the push can never point back at the hitter)
    ///   closing vn   = the hitter's speed toward the robot along n; the rest of its relative speed is tangential (vt)
    ///   mass factor  = 2·m_hitter / (m_hitter + m_robot) — 1 for equal masses, toward 2 for a heavy hitter, toward 0 for a light one
    ///   raw push     = Share × factor × (vn along n  +  Tangent Ratio × vt along the graze)
    ///   push speed   = SoftCap(Min Speed + |raw push|): linear up to the Knee, then bending toward the Ceiling
    ///   spin         = Spin Share × (r × push) / I, I = ½·m·R² for the disc, r = contact − centre
    ///
    /// So a head-on hit pushes straight through with no spin; a hit near the robot's edge is a graze — it pushes along the
    /// graze and spins the ball. A fast hit pushes harder than a slow one, with no hard cap flattening them together.
    ///
    /// Physics only: never touches attribution, chains or score. Engine-free (plain floats, no UnityEngine) so
    /// Tools/CoreCheck can check it. RobotController applies it.
    /// </summary>
    public static class KnockPush
    {
        private const float Epsilon = 1e-6f;
        private const float RadToDeg = 57.29578f;

        /// <summary>
        /// A hit by a body (stone, piece, falling ball). <paramref name="px"/>/<paramref name="py"/>: the contact point;
        /// <paramref name="cx"/>/<paramref name="cy"/>: the robot's centre of mass; <paramref name="vx"/>/<paramref name="vy"/>:
        /// the contact's relative velocity (either sign — Collision2D's convention doesn't matter here).
        /// </summary>
        public static KnockResult FromContact(float px, float py, float cx, float cy, float vx, float vy,
                                              float hitterMass, float robotMass, float robotRadius, in KnockSettings s)
        {
            // Normal: from the contact into the robot. A contact at the centre (no usable point) falls back to the travel.
            if (!Normalize(cx - px, cy - py, out float nx, out float ny) && !Normalize(vx, vy, out nx, out ny))
                return default;
            if (!IsFinite(vx) || !IsFinite(vy)) { vx = 0f; vy = 0f; }

            // The hitter moves INTO the robot: flip the relative velocity if its sign convention says otherwise.
            if (vx * nx + vy * ny < 0f) { vx = -vx; vy = -vy; }
            float vn = vx * nx + vy * ny;
            float tx = vx - vn * nx, ty = vy - vn * ny;
            float vt = MathF.Sqrt(tx * tx + ty * ty);
            if (vt > Epsilon) { tx /= vt; ty /= vt; } else { tx = 0f; ty = 0f; vt = 0f; }

            float factor = MassFactor(hitterMass, robotMass);
            float impact = vn * factor;
            if (s.Off) return new KnockResult(0f, 0f, 0f, impact);

            float share = Math.Max(0f, s.Share);
            float rawN = share * factor * vn;
            float rawT = share * Math.Max(0f, s.TangentRatio) * factor * vt;
            float raw = MathF.Sqrt(rawN * rawN + rawT * rawT);
            float speed = SoftCap(Math.Max(0f, s.MinSpeed) + raw, s.KneeSpeed, s.CeilingSpeed);

            // Direction of the raw push; a hit with no speed (min only) goes straight along the normal.
            float dx = nx, dy = ny;
            if (raw > Epsilon) { dx = (nx * rawN + tx * rawT) / raw; dy = (ny * rawN + ty * rawT) / raw; }
            float pushX = dx * speed, pushY = dy * speed;

            float spin = Spin(px - cx, py - cy, pushX, pushY, robotRadius, s.SpinShare, s.MaxSpinDegrees);
            return new KnockResult(pushX, pushY, spin, impact);
        }

        /// <summary>
        /// A blast (a bomb): no contact on the rim, a push straight from the bomb through the centre — so no spin.
        /// <paramref name="deltaSpeed"/> is the blast's own velocity change (impulse ÷ the robot's mass): not scaled by
        /// Share, which is for bodies hitting bodies. Min Speed, the Knee and the Ceiling still apply.
        /// </summary>
        public static KnockResult FromBlast(float dirX, float dirY, float deltaSpeed, in KnockSettings s)
        {
            if (!Normalize(dirX, dirY, out float dx, out float dy)) { dx = 0f; dy = 1f; }
            float dv = deltaSpeed > 0f ? deltaSpeed : 0f;
            if (s.Off) return new KnockResult(0f, 0f, 0f, dv);
            float speed = SoftCap(Math.Max(0f, s.MinSpeed) + dv, s.KneeSpeed, s.CeilingSpeed);
            return new KnockResult(dx * speed, dy * speed, 0f, dv);
        }

        /// <summary>
        /// Which way a blast throws a robot that is <paramref name="awayX"/>/<paramref name="awayY"/> from it: away, bent
        /// upward by <paramref name="lift"/> (0 = straight away, 1 = halfway between away and up). Without it a robot below the bomb
        /// is thrown straight down, which looks like just falling (Yam, 2026-12-22). A robot exactly below with full lift
        /// has no sideways to go to: it goes to <paramref name="side"/> (−1 / 1). On the bomb itself = up.
        /// </summary>
        public static void BlastDirection(float awayX, float awayY, float lift, float side, out float dx, out float dy)
        {
            if (!Normalize(awayX, awayY, out float ax, out float ay)) { dx = 0f; dy = 1f; return; }
            if (Normalize(ax, ay + Math.Max(0f, Math.Min(lift, 1f)), out dx, out dy)) return;
            dx = side < 0f ? -1f : 1f; dy = 0f;
        }

        /// <summary>The blast's push at a share of its radius (0 = at the bomb, 1 = the edge): full there, Edge Share here.</summary>
        public static float BlastFalloff(float shareOfRadius, float edgeShare)
        {
            float t = Math.Max(0f, Math.Min(shareOfRadius, 1f));
            return 1f + (Math.Max(0f, Math.Min(edgeShare, 1f)) - 1f) * t;
        }

        /// <summary>
        /// How much of the hit the robot takes by mass: 2·m_h / (m_h + m_r). 1 for equal masses (the push is then the
        /// share of the hitter's speed, as in round 1), up to 2 for a very heavy hitter. Bad masses count as equal.
        /// </summary>
        public static float MassFactor(float hitterMass, float robotMass)
        {
            if (!(hitterMass > 0f) || !(robotMass > 0f)) return 1f;
            return 2f * hitterMass / (hitterMass + robotMass);
        }

        /// <summary>
        /// The soft cap: <paramref name="x"/> unchanged up to <paramref name="knee"/>, then bending smoothly toward
        /// <paramref name="ceiling"/> and never past it — so a harder hit always pushes a little harder, but a stone can't
        /// fling a ball out of the barn. Knee at or above the ceiling = a hard cap at the ceiling. Ceiling 0 = no push.
        /// </summary>
        public static float SoftCap(float x, float knee, float ceiling)
        {
            if (!(x > 0f) || !(ceiling > 0f)) return 0f;
            float k = Math.Max(0f, Math.Min(knee, ceiling));
            if (x <= k) return x;
            float span = ceiling - k;
            if (span <= Epsilon) return ceiling;
            return k + span * (1f - MathF.Exp(-(x - k) / span));
        }

        /// <summary>
        /// The spin a push at the contact gives a disc: (r × Δv) · m / I with I = ½·m·R², so 2·(r × Δv) / R², in degrees/s,
        /// times <paramref name="share"/> (1 = a fully gripping contact; less = some of it slips), capped at ± max.
        /// A push through the centre (head-on) has r parallel to it: no spin. Positive = anticlockwise.
        /// r is clamped to the rim: a hit always lands on the disc's edge, but with no contact point reported the hitter's
        /// centre stands in (|r| = R + the hitter's radius), which would inflate the spin by (R + r) / R.
        /// </summary>
        public static float Spin(float rx, float ry, float pushX, float pushY, float radius, float share, float maxDegrees)
        {
            if (!(radius > Epsilon) || !(share > 0f) || !(maxDegrees > 0f)) return 0f;
            float r = MathF.Sqrt(rx * rx + ry * ry);
            if (r > radius) { rx *= radius / r; ry *= radius / r; }
            float cross = rx * pushY - ry * pushX;
            float deg = 2f * cross / (radius * radius) * RadToDeg * share;
            if (!IsFinite(deg)) return 0f;
            return Math.Max(-maxDegrees, Math.Min(deg, maxDegrees));
        }

        private static bool IsFinite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);

        private static bool Normalize(float x, float y, out float nx, out float ny)
        {
            float len = MathF.Sqrt(x * x + y * y);
            if (!(len > Epsilon) || !IsFinite(len)) { nx = 0f; ny = 0f; return false; }
            nx = x / len; ny = y / len;
            return true;
        }
    }
}
