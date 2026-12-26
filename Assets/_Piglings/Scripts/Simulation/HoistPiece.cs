using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// The picture of one loose piece of wall (#153): the game's own slice art on a slab that gives it an outline and a thickness.
    /// A plain class: SliceHoist makes them (hanging, in the crate, falling) and SlicePicker holds one under the hand. Its middle is its origin.
    /// </summary>
    public sealed class HoistPiece
    {
        public readonly Transform Root;
        private readonly SpriteRenderer _rim, _slab, _wall, _lock;
        private readonly Vector2 _rimSize, _slabSize;
        private readonly float _wallHeight;

        /// <summary>What every piece shares, read from the tower's slices: the same material (so the same light), sorting layer and size.</summary>
        public struct Style
        {
            public Material Material;
            public int Layer;
            public float WallHeight, WallScale;
            public Sprite Slab, Rim;
        }

        public HoistPiece(string name, Transform parent, Style like, int order)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, worldPositionStays: false);
            _wallHeight = like.WallHeight;
            _rim = Child("Rim", like.Rim, like, order);
            _slab = Child("Slab", like.Slab, like, order + 1);
            _wall = Child("Wall", null, like, order + 2);
            _lock = Child("Lock", null, like, order + 3);
            // Sliced: a wider barn's slice gets a longer slab with the same edges.
            _rimSize = Slice(_rim);
            _slabSize = Slice(_slab);
            _wall.transform.localPosition = new Vector3(0f, -_wallHeight / 2f, 0f);   // a slice's pivot is its bottom edge
            _wall.transform.localScale = Vector3.one * like.WallScale;
            Glow = 0f;
        }

        /// <summary>Which wall it shows. <paramref name="wider"/>: how much wider than the narrow slice the sprite is (world units).</summary>
        public void Dress(Sprite wall, float wider)
        {
            _wall.sprite = wall;
            if (_slab.sprite != null) _slab.size = _slabSize + new Vector2(wider, 0f);
            if (_rim.sprite != null) _rim.size = _rimSize + new Vector2(wider, 0f);
        }

        /// <summary>Not won yet: sunk in the dark, under a lock.</summary>
        public void ShowLocked(Color tint, Sprite icon, float share)
        {
            _wall.color = _slab.color = tint;
            _lock.sprite = icon;
            if (icon != null && icon.bounds.size.y > 0f)
            {
                float size = _wallHeight * share / icon.bounds.size.y;
                _lock.transform.localScale = Vector3.one * size;
                _lock.transform.localPosition = -icon.bounds.center * size;   // by its middle, wherever its pivot is
            }
        }

        /// <summary>0..1: the rim that says it can be taken.</summary>
        public float Glow { set { var c = _rim.color; c.a = Mathf.Clamp01(value); _rim.color = c; _rim.enabled = c.a > 0.01f; } }

        public bool Shown { get => Root.gameObject.activeSelf; set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        /// <param name="squeeze">× its width only (a wide barn's slice on its way into the crate).</param>
        public void Place(Vector2 at, float degrees, float scale, float squeeze = 1f)
        {
            Root.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, degrees));
            Root.localScale = new Vector3(scale * squeeze, scale, 1f);
        }

        private static Vector2 Slice(SpriteRenderer look)
        {
            if (look.sprite == null) return Vector2.zero;
            look.drawMode = SpriteDrawMode.Sliced;
            return look.size = look.sprite.bounds.size;
        }

        private SpriteRenderer Child(string name, Sprite sprite, Style like, int order)
        {
            var look = new GameObject(name).AddComponent<SpriteRenderer>();
            look.transform.SetParent(Root, worldPositionStays: false);
            look.sprite = sprite;
            look.sharedMaterial = like.Material;
            look.sortingLayerID = like.Layer;
            look.sortingOrder = order;
            return look;
        }
    }
}
