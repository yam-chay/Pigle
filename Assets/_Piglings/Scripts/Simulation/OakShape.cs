using System;
using System.Collections.Generic;
using Piglings.Meta;
using static Piglings.Simulation.OakStage;

namespace Piglings.Simulation
{
    /// <summary>
    /// The oak's shape (#164): one set of springs, all driven by which apples hang right now, so it grows, folds and turns round at any moment.
    /// A limb is a group; its steps open one after the other. A step of two is one choice: hanging one drops the other. With only the first choice
    /// it's a sapling: one crown, straight up. Ported from the approved sketch (tree.js). It knows no ability by name: the abilities are the plan's.
    /// Tree units: the trunk's foot is 0, 0 and up is below 0. Engine-free, and a frame makes nothing new.
    /// </summary>
    public sealed class OakShape
    {
        /// <summary>One ability's place: a flower while it can be chosen, an apple once it hangs.</summary>
        public sealed class Twig
        {
            public string Id, Title, Line;
            public int Index, Limb, Step, Price;
            /// <summary>The other half of its choice; null = none.</summary>
            public Twig Other;
            /// <summary>The first of its choice stands to the left.</summary>
            public bool First;
            /// <summary>Hung, or on its way up. Open: can be taken now, if there are apples.</summary>
            public bool Own, Open;
            /// <summary>Apples of its price that hang already.</summary>
            public int Landed;
            /// <summary>0..1: how much of it there is.</summary>
            public OakSpring There;
            public float X, Y;
            public bool Seen => Own || Open;
        }

        public sealed class Limb
        {
            public string Id, Title;
            public readonly List<Twig> Nodes = new List<Twig>();
            /// <summary>Its steps, from the trunk out.</summary>
            public readonly List<List<Twig>> Steps = new List<List<Twig>>();
            public OakSpring Grown, Open;
            /// <summary>How far each step's choice has been made.</summary>
            public OakSpring[] Made;
            public int Side = -1, Full = 1;
            public float X, Y;
        }

        /// <summary>One round of leaves.</summary>
        public struct Leaves { public float X, Y, R; public int Look; }

        // What a designer would tune, by the limb's place in the plan: left, up, right. Where the crowns stand on the full oak, from the fork.
        private static readonly float[] CrownX = { -160f, 0f, 160f }, CrownY = { 82f, 176f, 56f };
        public const float Scale = 1.1f;
        private const float ForkLow = 36f, ForkHigh = 86f, SmallCrown = 0.8f;
        public const float TrunkWide = 64f;
        // In every crown: where a taken step settles, and where a choice of two opens (its middle).
        private static readonly float[] SetX = { -31f, 31f, -31f, 31f }, SetY = { 36f, 20f, -30f, -46f }, OpenY = { 4f, -30f, -46f, -96f };
        private const float Gap = 31f;
        /// <summary>Two flowers' middles are never nearer than this (units).</summary>
        public const float Apart = 60f * Scale;
        /// <summary>From a flower's drawing units to the tree's.</summary>
        public const float FlowerScale = 0.64f * Scale;

        private readonly int _apples;
        private float _time;
        private OakSpring _size, _lean, _kick;

        // Lists, not IReadOnlyList: going through one of those makes something new every time.
        public List<Twig> Nodes => _nodes;
        public List<Limb> Limbs => _limbs;
        private readonly List<Twig> _nodes = new List<Twig>();
        private readonly List<Limb> _limbs = new List<Limb>();

        /// <summary>One that is being pulled off, and what would come with it: their limbs already give way.</summary>
        public float Pulled;
        public readonly List<Twig> Pulling = new List<Twig>();
        /// <summary>0 = only the mound, 1 = it stands. The first apple plants it.</summary>
        public OakSpring Planted;
        public bool Stands;
        public float Fork { get; private set; }
        /// <summary>The top of its leaves.</summary>
        public float Tall { get; private set; }
        public float Time => _time;
        public float Size => Clamp(_size.At, 0f, 1.1f);
        public float Lean => Clamp(_lean.At);

        /// <param name="apples">As many as can be won: an oak with all of them is full grown.</param>
        public OakShape(OakPlan plan, int apples)
        {
            _apples = Math.Max(1, apples);
            foreach (var group in plan.Groups)
            {
                if (_limbs.Count == CrownX.Length) break;      // three limbs have a place (OakPlan.MostOpenChoices)
                _limbs.Add(new Limb { Id = group.Id, Title = group.Name });
            }
            foreach (var one in plan.Nodes)
            {
                int limb = _limbs.FindIndex(l => l.Id == one.Group);
                if (limb < 0) continue;
                var node = new Twig { Id = one.Id, Title = one.Name, Line = one.Line, Index = _nodes.Count, Limb = limb, Step = one.Step, Price = Math.Max(1, one.Price) };
                _nodes.Add(node);
                _limbs[limb].Nodes.Add(node);
            }
            foreach (var limb in _limbs)
            {
                var steps = new SortedDictionary<int, List<Twig>>();
                foreach (var node in limb.Nodes) { if (!steps.TryGetValue(node.Step, out var s)) steps[node.Step] = s = new List<Twig>(); s.Add(node); }
                limb.Full = 0;
                foreach (var step in steps.Values)
                {
                    int most = 0;
                    foreach (var node in step) { node.Step = Math.Min(limb.Steps.Count, SetX.Length - 1); most = Math.Max(most, node.Price); }
                    limb.Full += most;
                    if (step.Count > 1) { step[0].Other = step[1]; step[1].Other = step[0]; step[0].First = true; }
                    limb.Steps.Add(step);
                }
                limb.Full = Math.Max(1, limb.Full);
                limb.Made = new OakSpring[Math.Max(SetX.Length, limb.Steps.Count)];
            }
            Pose();
        }

        public Twig Find(string id) { foreach (var node in _nodes) if (node.Id == id) return node; return null; }

        /// <summary>An apple landed on it: the whole oak feels it.</summary>
        public void Knock(Twig node)
        {
            _kick.Speed += (node.X > 0f ? 1f : -1f) * 1.5f;
            _limbs[node.Limb].Grown.Speed += 1.1f;
            _size.Speed += 1.1f;
        }
        public void Shake(float strong) => _kick.Speed += strong;

        public void Step(float dt)
        {
            const float pull = 95f, drag = 9.5f;
            _time += dt;
            float all = 0f;
            foreach (var node in _nodes) all += Give(node);
            _size.Step(all / _apples, dt, pull, drag);
            _kick.Step(0f, dt, 60f, 3.2f);
            Planted.Step(Stands ? 1f : 0f, dt, 80f, 9f);
            bool more = false;
            for (int i = 1; i < _limbs.Count; i++) more |= Has(_limbs[i]);
            _lean.Step(more ? 1f : 0f, dt, 60f, 10f);
            foreach (var limb in _limbs)
            {
                float hangs = 0f;
                foreach (var node in limb.Nodes) hangs += Give(node);
                for (int s = 0; s < limb.Steps.Count; s++)
                {
                    Twig taken = null;
                    foreach (var node in limb.Steps[s]) if (node.Own) taken = node;
                    if (s == 0 && taken?.Other != null && limb.Made[0].At < 0.35f) limb.Side = taken.First ? -1 : 1;
                    float give = taken != null ? Give(taken) : 0f;
                    limb.Made[s].Step(give > 0.1f ? Math.Min(1f, give) : 0f, dt, pull, drag + 2f);
                }
                bool has = Has(limb);
                limb.Open.Step(has ? 1f : 0f, dt, 70f, 10f);
                limb.Grown.Step(has ? (float)Math.Pow(Clamp(hangs / limb.Full), 0.62) : 0f, dt, pull, drag);
            }
            foreach (var node in _nodes) node.There.Step(node.Seen ? 1f : 0f, dt, node.Seen ? 80f : 130f, node.Seen ? 10f : 20f);
            Pose();
        }

        /// <summary>All the way there, at once.</summary>
        public void Settle() { float was = _time; for (int i = 0; i < 260; i++) Step(1f / 60f); _time = was; }

        private float Give(Twig node) => node.Landed * (Pulled > 0f && Pulling.Contains(node) ? 1f - 0.5f * Pulled : 1f);
        private static bool Has(Limb limb) { foreach (var node in limb.Nodes) if (node.Seen) return true; return false; }

        private void Pose()
        {
            Fork = Mix(ForkLow, ForkHigh, Size);
            for (int i = 0; i < _limbs.Count; i++)
            {
                var limb = _limbs[i];
                float grown = Clamp(limb.Grown.At, 0f, 1.12f), open = Clamp(limb.Open.At, 0f, 1.1f), x = CrownX[i], y = CrownY[i], lean = i == 0 ? Clamp(_lean.At, 0f, 1.15f) : 1f;
                float angle = (float)Math.Atan2(x, y) * Mix(0.96f, 1f, grown) * lean * Mix(0.3f, 1f, open);
                // Alone, the first limb is the sapling's crown: right over the trunk.
                float far = Far(x, y) * Mix(SmallCrown, 1f, grown) * open * (i == 0 ? Mix(0.45f, 1f, Clamp(lean)) : 1f);
                limb.X = Sin(angle) * far;
                limb.Y = -Fork - Cos(angle) * far - (i == 0 ? 26f * (1f - Clamp(lean)) : 0f);
            }
            foreach (var node in _nodes)
            {
                var limb = _limbs[node.Limb];
                int s = node.Step;
                bool two = node.Other != null;
                float made = two ? Clamp(limb.Made[s].At, 0f, 1.1f) : 1f, k = Mix(0.95f, 1f, limb.Grown.At) * Scale;
                float aside = two ? (node.First ? -1f : 1f) * Gap * Math.Max(0f, node.Other.There.At) : 0f;
                node.X = limb.X + (Mix(0f, SetX[s] * -limb.Side, made) + aside) * k;
                node.Y = limb.Y + Mix(OpenY[s], SetY[s], made) * k;
            }
            // Neighbours never touch, whatever the springs do.
            for (int again = 0; again < 4; again++)
                for (int i = 0; i < _nodes.Count; i++)
                    for (int j = i + 1; j < _nodes.Count; j++)
                    {
                        Twig a = _nodes[i], b = _nodes[j];
                        if (a.There.At <= 0.2f || b.There.At <= 0.2f) continue;
                        float room = Apart * Clamp(a.There.At * 1.5f) * Clamp(b.There.At * 1.5f), dx = b.X - a.X, dy = b.Y - a.Y, far = Math.Max(1e-3f, Far(dx, dy));
                        if (far >= room) continue;
                        float push = (room - far) / 2f / far;
                        a.X -= dx * push; a.Y -= dy * push; b.X += dx * push; b.Y += dy * push;
                    }
            Tall = 0f;
            foreach (var node in _nodes) if (node.There.At > 0.2f) Tall = Math.Max(Tall, -node.Y + 46f * Scale * Clamp(node.There.At));
        }

        // ---------- what is drawn ----------

        /// <summary>How far the wind has something at this height.</summary>
        public float Sway(float y) => (Sin(_time * 0.9f) * 2.2f + _kick.At * 15f) * Clamp(-y / 460f);
        public void Place(Twig node, out float x, out float y) { x = node.X + Sway(node.Y); y = node.Y + Sin(_time * 1.1f + node.X) * 1.2f; }

        /// <summary>Its limb's name, at the foot of the crown.</summary>
        public void NameAt(Limb limb, out float x, out float y)
        {
            int i = _limbs.IndexOf(limb);
            x = limb.X + (i == 1 ? 20f * (1f - Clamp(limb.Made[1].At)) : 0f) + Sway(limb.Y);
            y = limb.Y + Mix(52f, 82f, Clamp(limb.Made[0].At)) * Scale;
        }

        /// <summary>A limb's rounds of leaves, into <paramref name="into"/>; returns how many.</summary>
        public int LeavesOf(Limb limb, Leaves[] into)
        {
            float open = Clamp(limb.Open.At, 0f, 1.1f), grown = limb.Grown.At;
            if (open < 0.05f) return 0;
            int n = 0;
            into[n++] = new Leaves { X = limb.X, Y = limb.Y, R = Mix(28f, 46f, Clamp(grown, 0f, 1.1f)) * Scale * open, Look = 1 };
            float middle = Clamp(limb.Made[2].At);
            if (middle > 0.05f) into[n++] = new Leaves { X = limb.X, Y = limb.Y - 6f * Scale, R = 52f * Scale * middle, Look = 0 };
            for (int i = 0; i < limb.Nodes.Count && n < into.Length; i++)
            {
                var node = limb.Nodes[i];
                float there = Clamp(node.There.At, 0f, 1.1f);
                if (there > 0.05f) into[n++] = new Leaves { X = Mix(limb.X, node.X, there), Y = Mix(limb.Y, node.Y, there), R = 37f * Scale * there * Mix(0.86f, 1f, Clamp(grown)), Look = i % 2 };
            }
            for (int i = 0; i < n; i++) into[i].X += Sway(into[i].Y);
            return n;
        }
    }
}
