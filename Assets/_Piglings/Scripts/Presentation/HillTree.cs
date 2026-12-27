using System.Collections.Generic;
using Piglings.Definitions;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The wolf's robotic tree on the hill (#170, #164): a scrap tower with his metal head, and tonight's kinds on its arms and inside it. The lead hangs
    /// in the red light of its eyes. When the wolf presses, its eyes and its ears' lamps light up; when a wolfbot lets go, its arm springs up; its gears
    /// turn. The renderers are made once and moved, all from the pictures and the numbers of WolfHillDefinition. A plain class owned by WolfHillView,
    /// whose root holds the pieces; the maths is HillTreeMoves.
    /// </summary>
    public sealed class HillTree
    {
        public const int Most = 5;      // hooks

        // In the hill's order of things (WolfHillView): over the hill (-82), under the wolf (-74).
        private const int BehindOrder = -81, TreeOrder = -80, GearOrder = -79 /* and the light behind those inside */, GlowOrder = -78, LampOrder = -77, BotOrder = -76;
        private static readonly Color Ink = new Color(0.16f, 0.13f, 0.2f);

        private readonly WolfHillDefinition _definition;
        private readonly Transform _root;
        private readonly Material _material;
        private readonly SpriteRenderer _tower, _beam, _leadGlow;
        private readonly SpriteRenderer[] _arms = new SpriteRenderer[Most], _cables = new SpriteRenderer[Most], _bots = new SpriteRenderer[Most], _behind = new SpriteRenderer[Most];
        private readonly SpriteRenderer[] _gears, _lamps, _lampGlows, _eyes, _eyeGlows;

        // Tonight's picture, for the pieces: the tree's foot in the world, a unit of the tree, how much of the land is there.
        private Vector2 _foot;
        private float _unit, _shown, _turned;

        public HillTree(Transform root, WolfHillDefinition definition, ShapeArt art, Material material)
        {
            _root = root; _definition = definition; _material = material;
            // A light that opens and fades from its left side to its right one.
            var beam = art.MakeColour(64, (x, y) =>
            {
                float along = (x + 1f) / 2f, half = Mathf.Lerp(0.14f, 0.95f, along);
                return new Color(1f, 1f, 1f, Mathf.Clamp01((half - Mathf.Abs(y)) * 5f) * Mathf.Lerp(1f, 0.25f, along) * Mathf.Clamp01((1f - along) * 6f));
            });
            _beam = Piece("Eyes' light", beam, BehindOrder, 0.02f);
            _leadGlow = Piece("Lead's light", definition.Glow, BehindOrder, 0.01f);
            // Strong in the middle and gone at its edge.
            var soft = art.Make(64, (x, y) => { float h = Mathf.Clamp01(1.25f * (1f - Mathf.Sqrt(x * x + y * y))); return h * h * (3f - 2f * h); });
            for (int i = 0; i < Most; i++)
            {
                _behind[i] = Piece("Light behind", soft, GearOrder, 0.01f);
                _arms[i] = Piece("Arm", definition.TreeArm, BehindOrder, 0f);
                _cables[i] = Piece("Cable", art.Square, LampOrder, 0f);
                _bots[i] = Piece("Wolfbot", null, BotOrder, -0.01f * i);
            }
            _tower = Piece("Tree", definition.Tree, TreeOrder, 0f);
            _gears = Pieces("Gear", definition.TreeGear, definition.Gears.Count, GearOrder);
            _lampGlows = Pieces("Lamp's light", definition.Glow, definition.Lamps.Count, GlowOrder);
            _lamps = Pieces("Lamp", definition.Lamp, definition.Lamps.Count, LampOrder);
            _eyeGlows = Pieces("Eye's light", definition.Glow, definition.Eyes.Count, GlowOrder);
            _eyes = Pieces("Eye", definition.Lamp, definition.Eyes.Count, LampOrder);
        }

        /// <param name="foot">In the world.</param>
        /// <param name="unit">One of the tree's units, in the world.</param>
        /// <param name="kinds">Tonight's, the lead first. Null = none.</param>
        /// <param name="dropped">Seconds since one let go of each hook.</param>
        /// <param name="lit">Seconds its lamps stay lit, and <paramref name="red"/> for the golden line.</param>
        public void Draw(Vector2 foot, float unit, IReadOnlyList<RobotDefinition> kinds, float[] dropped, float lit, float red, float dawn, float shown)
        {
            _foot = foot; _unit = unit; _shown = shown;
            float on = Mathf.Clamp01(Mathf.Max(lit, red) / 0.4f), night = 1f - dawn;
            var light = Color.Lerp(_definition.TreeAtRest, Color.white, Mathf.Max(0.35f * on, dawn));
            Put(_tower, Vector2.zero, Vector2.one, 0f, light);

            // They always turn a little, and hurry while he sends.
            _turned = Mathf.Repeat(_turned + Time.deltaTime * (1f + 5f * on), 3600f);
            for (int i = 0; i < _gears.Length; i++)
            {
                if (!Has(_gears[i], i < _definition.Gears.Count)) continue;
                var gear = _definition.Gears[i];
                Put(_gears[i], gear.place, Vector2.one * gear.size, gear.speed * _turned, gear.colour * light);
            }

            var lamp = red > 0f ? _definition.LampLine : _definition.LampSent;
            Lamps(_lamps, _lampGlows, _definition.Lamps, Color.Lerp(_definition.LampOff, lamp, Mathf.Max(0.12f, on)), lamp, 90f, 0.75f * on);
            // At rest they glow like embers, slowly up and down; by day they are out.
            float ember = 0.24f + 0.06f * Mathf.Sin(Time.time * 1.7f);
            var eye = Color.Lerp(_definition.EyeRest, _definition.EyeLit, on);
            Lamps(_eyes, _eyeGlows, _definition.Eyes, Color.Lerp(eye, new Color(0.36f, 0.2f, 0.22f), dawn), eye, 84f, Mathf.Lerp(ember, 0.6f, on) * night);

            bool leads = false;
            for (int i = 0; i < Most; i++)
            {
                bool hook = i < _definition.Hooks.Count;
                var picture = hook && kinds != null && i < kinds.Count ? _definition.PictureOf(kinds[i].Id) : null;
                bool arm = hook && i < _definition.Arms.Count && _definition.TreeArm != null;
                _bots[i].enabled = _cables[i].enabled = picture != null;
                _arms[i].enabled = arm;
                _behind[i].enabled = picture != null && !arm;
                if (!hook) continue;

                var rest = _definition.Hooks[i];
                var hand = new Vector2(rest.x, rest.y);
                if (arm)
                {
                    var one = _definition.Arms[i];
                    // An empty arm (nobody hangs there tonight) is half folded down.
                    float up = picture != null ? HillTreeMoves.Give(dropped[i]) + 0.8f * Mathf.Sin(Time.time * 0.7f + i * 2.1f) : -28f;
                    var (x, y) = HillTreeMoves.Hand(one.shoulder.x, one.shoulder.y, rest.x, rest.y, up);
                    hand = new Vector2(x, y);
                    var (size, turn, left) = HillTreeMoves.Lay(one.shoulder.x, one.shoulder.y, x, y);
                    Put(_arms[i], one.shoulder, new Vector2(left ? -size : size, size), turn, one.colour * light);
                }
                if (picture == null) continue;

                // They hang and sway a little, each in its own time; when he presses, a shiver.
                float sway = Mathf.Sin(Time.time * 0.9f + i * 1.9f) * 2.2f + Mathf.Sin(Time.time * 21f + i) * 4f * Mathf.Clamp01(lit - _definition.LampSeconds + 0.6f);
                float lean = sway * Mathf.Deg2Rad;
                var end = hand + new Vector2(Mathf.Sin(lean), -Mathf.Cos(lean)) * rest.z;
                Put(_cables[i], (hand + end) / 2f, new Vector2(3f, rest.z + 6f), sway, Ink);
                if (_bots[i].sprite != picture) _bots[i].sprite = picture;
                // One just dropped from here: the tree has the next one ready in a moment.
                float big = SizeAt(_definition, i) * Mathf.SmoothStep(0f, 1f, (dropped[i] - 0.1f) / 0.25f);
                var own = Color.Lerp(light, Color.white, arm ? 0.3f : 0.8f);
                if (!arm)
                {
                    // It hangs among the tower's dark struts: brighter itself, and a pale light behind it (#183).
                    var behind = _definition.InsideLight;
                    behind.a *= Mathf.Lerp(1f, 0.4f, dawn);
                    Put(_behind[i], end + Vector2.down * (45f * _definition.GuestSize), new Vector2(136f, 144f) * _definition.GuestSize, 0f, behind);
                }
                if (i == 0)
                {
                    leads = true;
                    // The eyes' light on it
                    var glow = _definition.LeadLight;
                    float strong = glow.a * night * (0.85f + 0.15f * Mathf.Sin(Time.time * 1.7f)) * Mathf.Lerp(1f, 1.5f, on);
                    own = Color.Lerp(own, new Color(1f, 0.62f, 0.55f), Mathf.Clamp01(_definition.LeadRed * night));
                    glow.a = strong;
                    var middle = end + Vector2.down * (45f * _definition.LeadSize);
                    Put(_leadGlow, middle, Vector2.one * (150f / Wide(_definition.Glow)), 0f, glow);
                    if (_definition.Eyes.Count > 0)
                    {
                        // From the eye on its side.
                        var from = _definition.Eyes[0];
                        for (int k = 1; k < _definition.Eyes.Count; k++) if ((_definition.Eyes[k].x - from.x) * middle.x > 0f) from = _definition.Eyes[k];
                        var way = middle - from;
                        glow.a = strong * 0.7f;
                        Put(_beam, (from + middle) / 2f, new Vector2(way.magnitude, 84f), Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, glow);
                    }
                }
                // Its size is in the picture's points, whatever the tree's own size, so it is as big as the one that drops (WolfHillView).
                Put(_bots[i], end, Vector2.one * (big / _definition.TreeScale), sway, own);
            }
            _leadGlow.enabled = leads;
            _beam.enabled = leads && _definition.Eyes.Count > 0;
        }

        /// <summary>The wolfbot at a hook as it hangs now (world), and the tower itself (#162: their tags). False = nobody hangs there.</summary>
        public bool TryBot(int hook, out Bounds bounds)
        {
            bool there = hook >= 0 && hook < Most && _bots[hook].enabled && _bots[hook].sprite != null;
            bounds = there ? _bots[hook].bounds : default;
            return there;
        }
        public Bounds Tower => _tower.bounds;

        /// <summary>How big one hangs at this hook (1 = its picture's own size).</summary>
        public static float SizeAt(WolfHillDefinition definition, int hook) => hook == 0 ? definition.LeadSize : definition.GuestSize;

        private void Lamps(SpriteRenderer[] lamps, SpriteRenderer[] glows, IReadOnlyList<Vector2> places, Color colour, Color shine, float wide, float strong)
        {
            shine.a = strong;
            for (int i = 0; i < lamps.Length; i++)
            {
                bool there = i < places.Count;
                lamps[i].enabled = glows[i].enabled = there;
                if (!there) continue;
                Put(lamps[i], places[i], Vector2.one, 0f, colour);
                Put(glows[i], places[i], Vector2.one * (wide / Wide(_definition.Glow)), 0f, shine);
            }
        }

        private static bool Has(SpriteRenderer look, bool there)
        {
            if (look.enabled != there) look.enabled = there;
            return there;
        }

        private static float Wide(Sprite sprite) => sprite != null ? Mathf.Max(0.01f, sprite.bounds.size.x) : 1f;

        private SpriteRenderer[] Pieces(string name, Sprite sprite, int count, int order)
        {
            var all = new SpriteRenderer[count];
            for (int i = 0; i < count; i++) all[i] = Piece(name, sprite, order, -0.001f * i);
            return all;
        }

        private SpriteRenderer Piece(string name, Sprite sprite, int order, float z)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, worldPositionStays: false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            var look = go.AddComponent<SpriteRenderer>();
            if (_material != null) look.sharedMaterial = _material;
            look.sprite = sprite;
            look.sortingOrder = order;
            return look;
        }

        // A place on the tree, and a size in its units.
        private void Put(SpriteRenderer look, Vector2 place, Vector2 scale, float degrees, Color colour)
        {
            var at = _foot + place * _unit;
            look.transform.SetPositionAndRotation(new Vector3(at.x, at.y, look.transform.position.z), Quaternion.Euler(0f, 0f, degrees));
            look.transform.localScale = new Vector3(scale.x * _unit, scale.y * _unit, 1f);
            colour.a *= _shown;
            look.color = colour;
        }
    }
}
