using System;
using Piglings.Definitions;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Piglings.Presentation
{
    /// <summary>
    /// The wolf's renderers (#170): one per piece of WolfRig, all from one sheet and one material, in one sorting group, so he is one draw call and
    /// can stand in front of the hill or behind it. A plain class owned by WolfHillView; dispose of it with the view.
    /// </summary>
    public sealed class WolfView : IDisposable
    {
        private static readonly Color Ink = new Color(0.165f, 0.133f, 0.2f), Sleeve = new Color(0.184f, 0.455f, 0.463f), SleeveBehind = new Color(0.129f, 0.329f, 0.349f);

        private readonly GameObject _go;
        private readonly SortingGroup _group;
        private readonly Sprite[] _sprites = new Sprite[WolfParts.Count];
        private readonly SpriteRenderer[] _looks = new SpriteRenderer[WolfRig.Count];
        private readonly WolfRig _rig = new WolfRig();

        public WolfView(Transform parent, Texture2D sheet, Material material)
        {
            _go = new GameObject("Wolf");
            _go.transform.SetParent(parent, worldPositionStays: false);
            _group = _go.AddComponent<SortingGroup>();
            // The importer may have made the sheet smaller: the boxes shrink with it, and the wolf stays the same size.
            float k = sheet.width / WolfParts.SheetWidth, pixels = WolfParts.Pixels * k;
            for (int i = 0; i < _sprites.Length; i++)
            {
                var box = WolfParts.Of((WolfPart)i);
                var rect = new Rect(box.SheetX * pixels, sheet.height - (box.SheetY + box.Height) * pixels, box.Width * pixels, box.Height * pixels);
                var pivot = new Vector2(-box.Left / box.Width, 1f + box.Top / box.Height);
                float end = (WolfPart)i == WolfPart.Limb ? WolfParts.LimbEnd * pixels : 0f;
                _sprites[i] = Sprite.Create(sheet, rect, pivot, pixels, 0, SpriteMeshType.FullRect, new Vector4(end, 0f, end, 0f), false);
            }
            for (int i = 0; i < _looks.Length; i++)
            {
                var part = new GameObject("Part");
                part.transform.SetParent(_go.transform, worldPositionStays: false);
                var look = part.AddComponent<SpriteRenderer>();
                if (material != null) look.sharedMaterial = material;
                look.sortingOrder = i;
                look.enabled = false;
                _looks[i] = look;
            }
        }

        /// <summary>All of him, as he stands now (world). False = he isn't there.</summary>
        public bool TryBounds(out Bounds bounds)
        {
            bounds = default;
            if (!_go.activeInHierarchy) return false;
            bool any = false;
            foreach (var look in _looks)
            {
                if (!look.enabled) continue;
                if (any) bounds.Encapsulate(look.bounds); else { bounds = look.bounds; any = true; }
            }
            return any;
        }

        public void Show(bool on) { if (_go.activeSelf != on) _go.SetActive(on); }

        /// <param name="feet">In the world.</param>
        /// <param name="unit">One of his units, in the world.</param>
        /// <param name="light">What the night makes of his colours.</param>
        public void Draw(WolfActor wolf, Vector2 feet, float unit, Color light, float alpha, int order)
        {
            _rig.Lay(wolf);
            var pose = wolf.Now;
            // He turns round by getting narrow, never to nothing.
            float face = pose.Face >= 0f ? Mathf.Max(0.12f, pose.Face) : Mathf.Min(-0.12f, pose.Face);
            _go.transform.position = new Vector3(feet.x + wolf.RunX * unit, feet.y - (pose.Y + wolf.Sunk) * unit, 0f);
            _go.transform.localScale = new Vector3(face * unit, unit, 1f);
            if (_group.sortingOrder != order) _group.sortingOrder = order;
            var own = Color.Lerp(light, Color.white, 0.55f);
            for (int i = 0; i < _looks.Length; i++)
            {
                ref var piece = ref _rig.Pieces[i];
                var look = _looks[i];
                bool on = piece.Alpha * alpha > 0.003f;
                if (look.enabled != on) look.enabled = on;
                if (!on) continue;
                var sprite = _sprites[(int)piece.Part];
                if (look.sprite != sprite)
                {
                    look.sprite = sprite;
                    look.drawMode = piece.Part == WolfPart.Limb ? SpriteDrawMode.Sliced : SpriteDrawMode.Simple;
                }
                if (piece.Long > 0f) look.size = new Vector2(WolfRig.LimbWidth(piece), WolfParts.Of(WolfPart.Limb).Height);
                look.transform.localPosition = new Vector3(piece.X, piece.Y, 0f);
                look.transform.localRotation = Quaternion.Euler(0f, 0f, piece.Degrees);
                look.transform.localScale = new Vector3(piece.ScaleX, piece.ScaleY, 1f);
                var colour = piece.Tone == WolfTone.Light ? own : light * Colour(piece.Tone);
                colour.a = piece.Alpha * alpha;
                look.color = colour;
            }
        }

        private static Color Colour(WolfTone tone) =>
            tone == WolfTone.Ink ? Ink : tone == WolfTone.Sleeve ? Sleeve : tone == WolfTone.SleeveBehind ? SleeveBehind : Color.white;

        public void Dispose()
        {
            foreach (var sprite in _sprites) if (sprite != null) Object.Destroy(sprite);
            if (_go != null) Object.Destroy(_go);
        }
    }
}
