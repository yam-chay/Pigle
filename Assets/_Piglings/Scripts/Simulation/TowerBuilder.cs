using System.Collections.Generic;
using Piglings.Definitions;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// Builds the night's tower from its slices (campaign scene). The bottom piece, the spawn line and the ground stay put
    /// (the tower grows upward); slices stack every Slice Height above First Slice Y, each with a Hold at its layout
    /// points; then the tower top (Barn_Top with the pig, the perch + TopZone + breach slots, DangerZone, the shelf…, all
    /// under one Tower Top parent) moves to sit on the top slice, and the side walls grow to the new height. Last, the
    /// PegBoard re-reads its Holds — the sockets are the built holds, bottom slice first.
    ///
    /// Every position is absolute (computed from the slice count, never nudged from where things were), so building
    /// twice — or previewing in edit mode and then playing — always lands in the same place.
    /// Called by NightSession in Awake (before the sockets are counted) and, in the day phase, when a slice changes.
    /// "Preview tower" (context menu) builds a night's tower in edit mode; preview objects are never saved in the scene.
    /// </summary>
    public sealed class TowerBuilder : MonoBehaviour
    {
        [Tooltip("Where the built slices go (e.g. Barn). Its built children are replaced on every build.")]
        [SerializeField] private Transform container;
        [Tooltip("A slice's look: a SpriteRenderer (sorting as the original slices). Its sprite is replaced by the slice's.")]
        [SerializeField] private SpriteRenderer slicePrefab;
        [Tooltip("One hold: a Hold with its collider (layer Holds) and sprite, as in the original slices.")]
        [SerializeField] private Hold holdPrefab;
        [Tooltip("Re-reads the built holds as sockets after each build.")]
        [SerializeField] private PegBoard board;

        [Header("Layout (world units)")]
        [Tooltip("The first slice's position (its pivot), just above the bottom piece. (3.0)")]
        [SerializeField] private float firstSliceY = 3f;
        [SerializeField, Min(0.1f)] private float sliceHeight = 1.6f;

        [Header("What moves with the height")]
        [Tooltip("Parent of everything on top of the tower: Barn_Top (with the pig), TopZone (perch, breach slots, stone pile), " +
                 "DangerZone, the peg shelf, ChainPopupAnchor… It's placed at First Slice Y + slices × Slice Height + Top Offset.")]
        [SerializeField] private Transform towerTop;
        [Tooltip("Tower Top's y above the top slice's top edge (0 when its pivot sits where Barn_Top was: 6.2 with 2 slices).")]
        [SerializeField] private float topOffset = 0f;
        [Tooltip("The side walls (BoxCollider2D, layer BarnWalls). Their bottom stays put; their top follows the tower.")]
        [SerializeField] private BoxCollider2D[] walls = new BoxCollider2D[0];
        [Tooltip("The walls' bottom edge (world y), e.g. -0.25.")]
        [SerializeField] private float wallBottom = -0.25f;
        [Tooltip("How far the walls reach above Tower Top's position, e.g. 1.25.")]
        [SerializeField] private float wallAboveTop = 1.25f;

        [Header("What gets wider (#129, wired by Piglings ▸ Wide barn)")]
        [Tooltip("The pictures that change with the barn's width: Barn_Top and the door floor's. The scene holds the narrow ones.")]
        [SerializeField] private SpriteRenderer[] wideLooks = new SpriteRenderer[0];
        [Tooltip("The roof's collider (on Barn_Top).")]
        [SerializeField] private PolygonCollider2D roofCollider;
        [Tooltip("Zones across the whole wall: DangerZone and TopZone.")]
        [SerializeField] private BoxCollider2D[] wideZones = new BoxCollider2D[0];
        [Tooltip("The danger line's picture (a plain sprite, scaled).")]
        [SerializeField] private Transform dangerLine;

        [Header("Edit-mode preview")]
        [Tooltip("Preview: this night's Tower Height…")]
        [SerializeField] private NightDefinition previewNight;
        [Tooltip("…filled with this slice (nights don't own slices since R3 — the player's tower does).")]
        [SerializeField] private WallSliceDefinition previewSlice;

        private readonly List<GameObject> _built = new List<GameObject>();
        private readonly List<SpriteRenderer> _looks = new List<SpriteRenderer>();   // slice i's look (null for a missing slice)

        /// <summary>The wide barn's data, set by NightSession before it builds (the Campaign owns it). Null = the narrow barn.</summary>
        public WideBarnDefinition Wide { get; set; }

        /// <summary>
        /// How wide the built barn is (#129). THE width: holds, walls, spawns, zones, lights and the slice picker all read this.
        /// </summary>
        public BarnWidth Width { get; private set; }
        /// <summary>How wide it is drawn right now: another width only while the tower changes in the day phase.</summary>
        public BarnWidth WidthDrawn => _pictured ? _pictureWidth : Width;
        /// <summary>How much longer the danger line is right now, in units: it stretches with the walls, under the hand too (#135).</summary>
        public float LineGrow => (_easedWall > 0f ? _easedWall : WidthDrawn.Wall) - BarnWidth.Narrow;
        /// <summary>A slice's picture as wide as the built barn (the slice being dragged).</summary>
        public Sprite SpriteFor(Sprite narrow) => Wide != null ? Wide.SpriteFor(narrow, Width) : narrow;

        /// <summary>The top of the built tower (Tower Top's y): the Tower camera frame and the views use it.</summary>
        public float TopY { get; private set; }
        public int SliceCount { get; private set; }

        /// <summary>Where the top would be with this many slices (the night map's change, before it's built).</summary>
        public float TopFor(float slices) => firstSliceY + slices * sliceHeight + topOffset;

        /// <summary>
        /// Day phase only: draws the roof (Tower Top and everything on it) at another height while the tower changes. TopY, the
        /// walls and the layout don't move — put it back with PoseRoof(TopY).
        /// </summary>
        public void PoseRoof(float y)
        {
            if (towerTop != null) towerTop.position = new Vector3(towerTop.position.x, y, towerTop.position.z);
        }

        /// <summary>Where the roof is drawn right now (it's off TopY only while the tower changes): the night's sign hangs from it.</summary>
        public float RoofY => towerTop != null ? towerTop.position.y : TopY;

        private readonly List<GameObject> _spare = new List<GameObject>();

        /// <summary>
        /// Day phase only (#125): floors above the built ones, as pictures: a slice's look and its holds' sprites, no Hold and no collider,
        /// so the board, the Rules and the physics never see them. The hand can then pull the tower taller than it is; the real
        /// floors replace them on the next Build. <paramref name="slices"/> is the whole tower, bottom first; what's built already is skipped.
        /// </summary>
        public void ShowSpare(IReadOnlyList<WallSliceDefinition> slices)
        {
            _spareSlices = slices;
            ShowPictures(slices, SliceCount, Width);
        }

        // From this floor up, as wide as asked.
        private void ShowPictures(IReadOnlyList<WallSliceDefinition> slices, int from, BarnWidth width)
        {
            DropPictures();
            if (container == null || slicePrefab == null || holdPrefab == null) return;
            _firstSpare = from;
            var holdLook = holdPrefab.GetComponentInChildren<SpriteRenderer>(true);
            for (int i = from; i < slices.Count; i++)
            {
                var look = Instantiate(slicePrefab, container);
                look.name = $"Spare floor {i + 1}";
                look.transform.position = SliceHome(i);
                if (slices[i] != null && slices[i].Sprite != null) look.sprite = Widened(SpriteOf(slices, i), width);   // the same side the build will show
                _spare.Add(look.gameObject);
                if (slices[i] == null || holdLook == null) continue;
                foreach (var point in slices[i].HoldsFor(width))
                {
                    var hold = new GameObject("Hold (picture)").AddComponent<SpriteRenderer>();
                    hold.transform.SetParent(look.transform, worldPositionStays: false);
                    hold.transform.localPosition = point;
                    hold.transform.localScale = holdPrefab.transform.localScale;
                    hold.sprite = holdLook.sprite;
                    hold.color = holdLook.color;
                    hold.sharedMaterial = holdLook.sharedMaterial;
                    hold.sortingLayerID = holdLook.sortingLayerID;
                    hold.sortingOrder = holdLook.sortingOrder;
                }
            }
        }

        public void ClearSpare()
        {
            DropPictures();
            _spareSlices = null;
            if (!_pictured) return;
            _pictured = false;   // the night didn't change after all: the built barn is back
            ShowBuilt(true);
            FitLooks(Width);
            StretchLine();
        }

        private void DropPictures()
        {
            foreach (var go in _spare) if (go != null) Destroy(go);
            _spare.Clear();
            _firstSpare = SliceCount;
        }

        // ---------- the width while the tower changes (day phase only, #129) ----------

        private IReadOnlyList<WallSliceDefinition> _spareSlices;   // the tallest tower the hand may pull it to
        private int _firstSpare;           // the floor the pictures start at: above the built ones, or 0 when they stand in for all
        private bool _pictured;            // drawn at another width than the built one: pictures only, the built floors are hidden
        private BarnWidth _pictureWidth;
        private float _easedWall;          // the width the eye sees (wall to wall), on its way to the drawn one; 0 = at rest

        private Sprite Widened(Sprite narrow, BarnWidth width) => Wide != null ? Wide.SpriteFor(narrow, width) : narrow;

        /// <summary>
        /// Under the hand: draws the barn as wide as another night's. The built floors, their holds and every collider stay
        /// as they are; they are only hidden while pictures of another width stand in for them.
        /// </summary>
        public void DrawWidth(BarnWidth width)
        {
            if (_spareSlices == null || width.Extra == WidthDrawn.Extra) return;
            if (_easedWall <= 0f) _easedWall = WidthDrawn.Wall;
            _pictured = width.Extra != Width.Extra;
            _pictureWidth = width;
            ShowBuilt(!_pictured);
            ShowPictures(_spareSlices, _pictured ? 0 : SliceCount, width);
            FitLooks(width);
        }

        private void ShowBuilt(bool shown)
        {
            foreach (var look in _looks) if (look != null) look.gameObject.SetActive(shown);
        }

        /// <summary>The tower is about to be rebuilt in view: from here its width grows or shrinks to the new one instead of jumping.</summary>
        public void HoldWidth() => _easedWall = _easedWall > 0f ? _easedWall : WidthDrawn.Wall;

        /// <summary>One frame of that. A new width's pictures start squeezed (or pulled) to the old width, and open up.</summary>
        public void EaseWidth(float deltaTime, float seconds)
        {
            if (_easedWall <= 0f) return;
            float goal = WidthDrawn.Wall, step = Mathf.Max(0.1f, WidthDrawn.Column) * deltaTime / Mathf.Max(0.01f, seconds);
            _easedWall = Mathf.MoveTowards(_easedWall, goal, step);
            Squeeze(_easedWall / goal);
            if (_easedWall == goal) _easedWall = 0f;
            StretchLine();
        }

        /// <summary>At rest: every picture at its own size.</summary>
        public void SettleWidth() { _easedWall = 0f; Squeeze(1f); StretchLine(); }

        private void Squeeze(float share)
        {
            for (int i = 0; i < FloorsDrawn; i++) Squeeze(FloorLook(i), slicePrefab != null ? slicePrefab.transform.localScale.x : 1f, share);
            for (int i = 0; i < _narrowLooks.Count; i++)
                if (wideLooks[i] != null && !MovesWithAnother(wideLooks[i].transform)) Squeeze(wideLooks[i].transform, _narrowLooks[i].scaleX, share);
        }

        // The danger line: a picture with no collider, so unlike the zones it may follow what's drawn.
        private void StretchLine()
        {
            if (dangerLine != null && _narrowRoof != null)
                dangerLine.localScale = new Vector3(_narrowDanger + LineGrow, dangerLine.localScale.y, dangerLine.localScale.z);
        }

        // The doors are children of the door floor, which is squeezed itself: once is enough.
        private bool MovesWithAnother(Transform look)
        {
            foreach (var other in wideLooks)
                if (other != null && other.transform != look && look.IsChildOf(other.transform)) return true;
            return false;
        }

        private static void Squeeze(Transform look, float own, float share)
        {
            if (look != null) look.localScale = new Vector3(own * share, look.localScale.y, look.localScale.z);
        }

        // ---------- what the scene holds for the narrow barn, read once before anything is changed ----------

        private readonly List<(Sprite sprite, float scaleX)> _narrowLooks = new List<(Sprite, float)>();
        private readonly List<float> _narrowZones = new List<float>();
        private Vector2[] _narrowRoof;
        private float _narrowDanger;
        private bool _warnedUnwired;

        private void ReadNarrow()
        {
            if (_narrowRoof != null) return;
            foreach (var look in wideLooks) _narrowLooks.Add(look != null ? (look.sprite, look.transform.localScale.x) : (null, 1f));
            foreach (var zone in wideZones) _narrowZones.Add(zone != null ? zone.size.x : 0f);
            _narrowRoof = roofCollider != null ? roofCollider.GetPath(0) : new Vector2[0];
            _narrowDanger = dangerLine != null ? dangerLine.localScale.x : 0f;
        }

        // Only once the barn has been wide: until then nothing here runs, and the scene plays as it is.
        private void FitWidth()
        {
            if (_narrowRoof == null && Width.Extra == 0) return;
            ReadNarrow();
            if (!_warnedUnwired && (roofCollider == null || wideLooks.Length == 0 || wideZones.Length == 0 || dangerLine == null))
            {
                _warnedUnwired = true;
                Debug.LogWarning("TowerBuilder: the wide barn is on, but the roof, the door floor or the zones aren't wired, so they stay narrow. " +
                                 "Run Piglings ▸ Wide barn ▸ Set up open scene.", this);
            }
            FitLooks(Width);
            for (int i = 0; i < wideZones.Length; i++)
                if (wideZones[i] != null) wideZones[i].size = new Vector2(_narrowZones[i] + 2f * Width.Grow, wideZones[i].size.y);
            StretchLine();
            if (roofCollider == null) return;
            var roof = new Vector2[_narrowRoof.Length];
            for (int i = 0; i < roof.Length; i++) roof[i] = new Vector2(Width.Roof(_narrowRoof[i].x), _narrowRoof[i].y);
            roofCollider.SetPath(0, roof);
        }

        private void FitLooks(BarnWidth width)
        {
            ReadNarrow();   // the hand may pull night 1's narrow tower up before anything wide was ever built
            for (int i = 0; i < wideLooks.Length; i++)
                if (wideLooks[i] != null) wideLooks[i].sprite = Widened(_narrowLooks[i].sprite, width);
        }

        /// <summary>Floors that can be drawn: the built ones and the spare ones above them.</summary>
        public int FloorsDrawn => _firstSpare + _spare.Count;
        /// <summary>Floor i's transform, built or spare. Null if there's none.</summary>
        public Transform FloorLook(int index)
        {
            if (index < _firstSpare) { var look = SliceLook(index); return look != null ? look.transform : null; }
            int k = index - _firstSpare;
            return k < _spare.Count && _spare[k] != null ? _spare[k].transform : null;
        }

        /// <summary>Slice i's look (its holds are children). Null if out of range. The day phase jiggles and drags it.</summary>
        public SpriteRenderer SliceLook(int index) => index >= 0 && index < _looks.Count ? _looks[index] : null;

        /// <summary>Where slice i's look belongs (world): the day phase brings a jiggled or dragged slice back here.</summary>
        public Vector3 SliceHome(int index) =>
            new Vector3(CentreX, firstSliceY + index * sliceHeight, container != null ? container.position.z : 0f);

        /// <summary>Puts slice i's look back exactly where the build put it (position and rotation).</summary>
        public void ResetSlice(int index)
        {
            var look = SliceLook(index);
            if (look == null) return;
            look.transform.position = SliceHome(index);
            look.transform.localRotation = slicePrefab != null ? slicePrefab.transform.localRotation : Quaternion.identity;
        }

        // The layout, for the day phase's slice picker and its view (TowerLayout does the maths).
        public float SliceHeight => sliceHeight;
        public float CentreX => container != null ? container.position.x : transform.position.x;
        /// <summary>The bottom edge of slice i (world y).</summary>
        public float SliceBottom(int index) => TowerLayout.SliceBottom(index, firstSliceY, sliceHeight);
        /// <summary>The slice under a world point, within <paramref name="halfWidth"/> of the tower's centre; -1 = none.</summary>
        public int SliceAt(Vector2 world, float halfWidth) =>
            TowerLayout.SliceAt(world.x, world.y, CentreX, halfWidth, firstSliceY, sliceHeight, SliceCount);

        /// <summary>Tonight's tower, bottom first, and how wide the barn is tonight (Campaign.WidthOf).</summary>
        public void Build(IReadOnlyList<WallSliceDefinition> slices, BarnWidth width) => Build(slices, width, preview: false);

        // The same wall stacked: its repair changes sides on every other floor (#128). A second sprite, not flipX: the 2D lights'
        // normal maps don't turn with a flipped sprite.
        private static Sprite SpriteOf(IReadOnlyList<WallSliceDefinition> slices, int i)
        {
            bool otherSide = false;
            for (int k = i; k > 0 && slices[k - 1] == slices[i]; k--) otherSide = !otherSide;
            return otherSide ? slices[i].OtherSideSprite : slices[i].Sprite;
        }

        private void Build(IReadOnlyList<WallSliceDefinition> slices, BarnWidth width, bool preview)
        {
            Clear();
            if (container == null || slicePrefab == null || holdPrefab == null)
            {
                Debug.LogError("TowerBuilder: set Container, Slice Prefab and Hold Prefab — no tower was built.", this);
                return;
            }

            _pictured = false;
            Width = width;
            int expectedHolds = -1;
            for (int i = 0; i < slices.Count; i++)
            {
                var slice = slices[i];
                if (slice == null) { _looks.Add(null); continue; }
                var look = Instantiate(slicePrefab, container);
                _looks.Add(look);
                look.name = $"Slice_{i + 1:00} ({slice.Id})";
                look.transform.position = new Vector3(container.position.x, firstSliceY + i * sliceHeight, container.position.z);
                if (slice.Sprite != null) look.sprite = Widened(SpriteOf(slices, i), Width);
                Track(look.gameObject, preview);

                foreach (var point in slice.HoldsFor(Width))
                {
                    var hold = Instantiate(holdPrefab, look.transform);
                    hold.SetWall(slice, SliceBottom(i), sliceHeight);
                    hold.transform.localPosition = point;
                    if (slice.HoldMaterial != null && hold.TryGetComponent(out Collider2D collider)) collider.sharedMaterial = slice.HoldMaterial;
                    Track(hold.gameObject, preview);
                }
                if (expectedHolds >= 0 && slice.Holds.Length != expectedHolds)
                    Debug.LogWarning($"{slice.name} has {slice.Holds.Length} holds, the slice below has {expectedHolds}: every slice should " +
                                     "have the same layout (7).", slice);
                expectedHolds = slice.Holds.Length;
            }

            SliceCount = slices.Count;
            TopY = TopFor(slices.Count);
            if (towerTop != null) towerTop.position = new Vector3(towerTop.position.x, TopY, towerTop.position.z);
            foreach (var wall in walls) FitWall(wall);
            if (!preview) FitWidth();
            if (_spare.Count == 0) _firstSpare = SliceCount;

            if (!preview && board != null) board.Rebuild();
        }

        // The wall's bottom stays at Wall Bottom; its top follows the tower. Collider only: the walls are invisible.
        private void FitWall(BoxCollider2D wall)
        {
            if (wall == null) return;
            if (Wide != null)   // no wide barn: the walls stand where the scene put them
            {
                var at = wall.transform.position;
                wall.transform.position = new Vector3(CentreX + (at.x < CentreX ? -Width.Wall : Width.Wall) / 2f, at.y, at.z);
            }
            float top = TopY + wallAboveTop;
            float scaleY = Mathf.Max(0.0001f, wall.transform.lossyScale.y);
            var size = wall.size;
            size.y = (top - wallBottom) / scaleY;
            wall.size = size;
            var offset = wall.offset;
            offset.y = ((top + wallBottom) / 2f - wall.transform.position.y) / scaleY;
            wall.offset = offset;
        }

        // Built objects are owned here and replaced on every build. Unparented before Destroy (which waits for the end of
        // the frame), so the PegBoard re-reading its holds right after never sees the old ones.
        private void Clear()
        {
            foreach (var go in _built)
            {
                if (go == null) continue;
                go.transform.SetParent(null);
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            _built.Clear();
            _looks.Clear();

            // A preview left over from before a script reload (this list doesn't survive one): never-saved slices.
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i).gameObject;
                if ((child.hideFlags & HideFlags.DontSave) == 0) continue;
                child.transform.SetParent(null);
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        // Only the slices are tracked (their holds go with them); a preview is never saved into the scene.
        private void Track(GameObject go, bool preview)
        {
            if (preview) go.hideFlags = HideFlags.DontSave;
            if (go.GetComponent<Hold>() == null) _built.Add(go);
        }

        [ContextMenu("Preview tower (edit mode)")]
        private void PreviewTower()
        {
            if (Application.isPlaying) { Debug.LogWarning("Preview tower is for edit mode; in play the night builds its own.", this); return; }
            if (previewNight == null || previewSlice == null) { Debug.LogWarning("Set Preview Night and Preview Slice first.", this); return; }
            var slices = new List<WallSliceDefinition>();
            for (int i = 0; i < previewNight.TowerHeight; i++) slices.Add(previewSlice);
            Build(slices, default, preview: true);
            Debug.Log($"TowerBuilder: previewing {previewNight.name} — {SliceCount} slices, top at {TopY:0.##}. " +
                      "Tower Top and the walls moved with it (they're scene objects: undo or rebuild to put them back).", this);
        }

        [ContextMenu("Clear preview")]
        private void ClearPreview() => Clear();
    }
}
