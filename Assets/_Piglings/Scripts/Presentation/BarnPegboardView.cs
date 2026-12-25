using System.Collections.Generic;
using System.Globalization;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Piglings.Presentation
{
    /// <summary>
    /// The barn room's wall pegboard (M10.F; stage 2 PR P): a group of slots per peg type of the campaign, in campaign order
    /// (starting types, then each night's unlock: Bouncy, Bomb, Splitter). v2 board: 8 slots per type in two rows of 4;
    /// the second row only shows once the type owns more than 4 copies. An unlocked type hangs one peg per copy owned (empty
    /// slots = copies still to earn); a locked type shows its first row as dim ghosts under icon_lock. No text: the board
    /// itself says how many you own. Built once, at Start (copies don't change by day). Reads only.
    ///
    /// The board shows the pick for the night too (#107): the types on the shelf hang bright and full size, the owned ones that
    /// stay behind are faint and smaller. A type put in hops up into place one peg after another; one taken off sinks back
    /// (Visuals ▸ Picking). A type a dawn unlocked carries a "New" mark, and its pegs glow and fade, until the player has been in
    /// the peg picker: it doesn't push its way onto a full shelf, so it has to be seen.
    ///
    /// Hole positions: the Holes File (one "x,y" per line, pixels from the PNG's top-left, group order type 1 row 1,
    /// type 1 row 2, type 2 row 1…), else the Hole Pixels list. With a Hole Sprite the code draws a hole at every slot that
    /// shows (use it with board art that has no holes painted); without one the art's own holes are the slots.
    /// </summary>
    public sealed class BarnPegboardView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The pegboard's SpriteRenderer (room_pegboard). Pegs are placed on its holes and drawn above it.")]
        [SerializeField] private SpriteRenderer pegboard;
        [Tooltip("The board's holes file (room_pegboard_holes.txt): one \"x,y\" per line, pixels from the PNG's top-left. " +
                 "Wins over Hole Pixels when set.")]
        [SerializeField] private TextAsset holesFile;
        [Tooltip("Hole centres in pixels from the PNG's top-left, hole 1 first (the v1 board's 12; used without a Holes File). " +
                 "Converted with the sprite's own pivot and pixels per unit, so any import settings work.")]
        [SerializeField] private Vector2[] holePixels =
        {
            new Vector2(44.7f, 88f), new Vector2(102f, 88f), new Vector2(159.3f, 88f), new Vector2(216.7f, 88f),
            new Vector2(274f, 88f), new Vector2(331.3f, 88f), new Vector2(388.7f, 88f), new Vector2(446f, 88f),
            new Vector2(503.3f, 88f), new Vector2(560.7f, 88f), new Vector2(618f, 88f), new Vector2(675.3f, 88f),
        };
        [Tooltip("Slots per peg type, in the holes' order (v2 board: 8; the v1 board: 4).")]
        [FormerlySerializedAs("holesPerGroup")]
        [SerializeField, Min(1)] private int slotsPerType = 8;
        [Tooltip("Slots per row: a row past the first only shows once the type owns more copies than the rows above hold.")]
        [SerializeField, Min(1)] private int slotsPerRow = 4;
        [Tooltip("A hanging peg's scale (1 = the peg sprite's own size).")]
        [SerializeField, Min(0.01f)] private float pegScale = 1f;
        [Tooltip("Offset of a hanging peg from its hole's centre (world units): a peg hangs a little below the hole.")]
        [SerializeField] private Vector2 pegOffset = Vector2.zero;
        [Tooltip("Optional: a hole drawn at every slot that shows (for board art without holes). Empty = the art's own holes.")]
        [SerializeField] private Sprite holeSprite;
        [SerializeField, Min(0.01f)] private float holeScale = 1f;

        [Header("Locked types")]
        [SerializeField] private Sprite lockIcon;   // icon_lock
        [SerializeField, Min(0.01f)] private float lockScale = 1f;
        [Tooltip("A locked type's ghost pegs: this tint (alpha = how faint).")]
        [SerializeField] private Color lockedTint = new Color(0.15f, 0.12f, 0.12f, 0.45f);

        [Header("Owned, but not on the shelf for the night")]
        [SerializeField] private Color restingTint = new Color(1f, 1f, 1f, 0.4f);
        [Tooltip("Its pegs' size × Peg Scale.")]
        [SerializeField, Range(0.1f, 1f)] private float restingScale = 0.8f;

        [Header("A new type, until the player has been in the peg picker")]
        [Tooltip("The mark (UI Texts ▸ Peg New) sits in the middle of the type's second row, which a new type hasn't filled yet.")]
        [SerializeField] private Color newColour = new Color(1f, 0.85f, 0.42f, 1f);
        [Tooltip("The word's height on the board (world units), and its pulses per second.")]
        [SerializeField, Min(0.01f)] private float newSize = 0.13f;
        [SerializeField, Min(0f)] private float newPulse = 0.8f;

        private readonly Dictionary<string, TextMeshPro> _newMarks = new Dictionary<string, TextMeshPro>();   // by peg id

        // One hanging peg of an owned type.
        private sealed class Hanging
        {
            public string Id;
            public int Place;                 // in its type's row: the hop runs along it
            public SpriteRenderer Renderer;
            public Vector3 Home, FullScale;   // local
            public float OnShelf;             // 0 resting … 1 on the shelf, what's drawn
            public float From, To;            // the change being played
            public float Hop;                 // × the hop's height; 0 = no hop
            public float StartsAt;
        }

        private readonly List<Hanging> _hanging = new List<Hanging>();
        private bool _moving;

        private Vector2[] _holes;

        private void Start()
        {
            if (pegboard == null || pegboard.sprite == null)
            {
                Debug.LogWarning("BarnPegboardView: set Pegboard (a SpriteRenderer with room_pegboard).", this);
                return;
            }
            _holes = holesFile != null ? ParseHoles(holesFile.text) : holePixels;
            var types = session.CampaignPegTypes();
            int groups = Mathf.Min(types.Count, _holes.Length / slotsPerType);
            for (int g = 0; g < groups; g++)
            {
                var peg = types[g];
                bool unlocked = session.IsPegUnlocked(peg);
                int copies = unlocked ? session.CopiesOwned(peg) : 0;
                var firstRowCentre = Vector3.zero;
                int firstRow = Mathf.Min(slotsPerRow, slotsPerType);
                for (int k = 0; k < slotsPerType; k++)
                {
                    int row = k / slotsPerRow;
                    var hole = HoleWorld(g * slotsPerType + k);
                    if (row == 0) firstRowCentre += hole;
                    // A row past the first shows once the rows above are full of copies.
                    bool shows = row == 0 || copies > row * slotsPerRow;
                    if (!shows) continue;
                    if (holeSprite != null) Place(holeSprite, hole, Color.white, holeScale, 1, "Hole");
                    if (unlocked && k < copies) Keep(peg, k, Hang(peg, hole, Color.white, 2));
                    else if (!unlocked && row == 0) Hang(peg, hole, lockedTint, 2);
                }
                if (!unlocked && lockIcon != null) Place(lockIcon, firstRowCentre / firstRow, Color.white, lockScale, 4, "Lock");
            }
            foreach (var id in session.Plan != null ? session.Plan.NewPegs(session.Profile) : new List<string>())
            {
                int g = types.FindIndex(t => t.Id == id);
                if (g >= 0 && g < groups) MarkNew(id, g);
            }
            session.ShelfChanged += OnShelfPicked;
            session.PegsSeen += ClearNew;
            CheckCopies();
            if (types.Count * slotsPerType > _holes.Length)
                Debug.LogWarning($"BarnPegboardView: the campaign has {types.Count} peg types but the board has holes for only " +
                                 $"{_holes.Length / slotsPerType} ({_holes.Length} holes, {slotsPerType} per type) — the rest aren't shown.", this);
        }

        private void OnDestroy()
        {
            if (session == null) return;
            session.ShelfChanged -= OnShelfPicked;
            session.PegsSeen -= ClearNew;
        }

        // The mark in the middle of the group's last row (row 2 on the v2 board).
        private void MarkNew(string id, int group)
        {
            int last = group * slotsPerType + slotsPerType - 1, first = last - Mathf.Min(slotsPerRow, slotsPerType) + 1;
            var go = new GameObject($"New ({id})");
            go.transform.SetParent(pegboard.transform, worldPositionStays: false);
            go.transform.position = (HoleWorld(first) + HoleWorld(last)) / 2f;
            var board = pegboard.transform.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(board.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(board.y)), 1f);
            var mark = go.AddComponent<TextMeshPro>();
            mark.rectTransform.sizeDelta = new Vector2(Mathf.Abs(HoleWorld(last).x - HoleWorld(first).x) * 1.2f, newSize * 1.5f);
            mark.text = session.Texts.pegNew;
            mark.fontSize = newSize * 10f;   // a world-space text's size is in tenths of a unit
            mark.fontStyle = FontStyles.Bold;
            mark.alignment = TextAlignmentOptions.Center;
            mark.textWrappingMode = TextWrappingModes.NoWrap;
            mark.color = newColour;
            mark.sortingLayerID = pegboard.sortingLayerID;
            mark.sortingOrder = pegboard.sortingOrder + 4;
            _newMarks[id] = mark;
        }

        private void ClearNew()
        {
            foreach (var mark in _newMarks.Values) if (mark != null) Destroy(mark.gameObject);
            _newMarks.Clear();
            _moving = true;   // one more pass, so their pegs end on their own colour
        }


        private void Keep(PegDefinition peg, int place, SpriteRenderer drawn)
        {
            if (drawn == null) return;
            var on = Contains(session.ShelfTypes, peg.Id) ? 1f : 0f;
            var h = new Hanging { Id = peg.Id, Place = place, Renderer = drawn, Home = drawn.transform.localPosition,
                                  FullScale = drawn.transform.localScale, OnShelf = on, From = on, To = on };
            _hanging.Add(h);
            Draw(h, 0f);
        }

        // Only real changes get here (a click that changed nothing is answered on its row, and the board stays still).
        private void OnShelfPicked(ShelfPickResult pick)
        {
            var feel = session.Visuals.Picking;
            foreach (var h in _hanging)
            {
                h.From = h.OnShelf;
                h.To = Contains(pick.Shelf, h.Id) ? 1f : 0f;
                h.Hop = pick.Kind == ShelfPickKind.PutIn && h.Id == pick.Peg ? 1f : 0f;
                h.StartsAt = Time.unscaledTime + h.Place * feel.hopStagger;
            }
            _moving = true;
        }

        private void LateUpdate()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * newPulse * 2f * Mathf.PI);
            foreach (var mark in _newMarks.Values) mark.color = new Color(newColour.r, newColour.g, newColour.b, newColour.a * Mathf.Lerp(0.55f, 1f, pulse));
            if (!_moving && _newMarks.Count == 0) return;
            var feel = session.Visuals.Picking;
            _moving = false;
            foreach (var h in _hanging)
            {
                float since = Time.unscaledTime - h.StartsAt;
                if (since < feel.hopSeconds) _moving = true;
                h.OnShelf = Mathf.Lerp(h.From, h.To, since / feel.hopSeconds);
                Draw(h, feel.HopAt(since) * h.Hop);
                if (_newMarks.ContainsKey(h.Id)) h.Renderer.color = Color.Lerp(h.Renderer.color, Color.white, pulse);
            }
        }

        private void Draw(Hanging h, float hop)
        {
            // The hop is in world units; the board may be scaled.
            float board = Mathf.Max(0.0001f, Mathf.Abs(pegboard.transform.lossyScale.y));
            h.Renderer.transform.localPosition = h.Home + Vector3.up * (hop / board);
            h.Renderer.transform.localScale = h.FullScale * Mathf.Lerp(restingScale, 1f, h.OnShelf);
            h.Renderer.color = Color.Lerp(restingTint, Color.white, h.OnShelf);
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return true;
            return false;
        }

        // A copy past Slots Per Type has no hole to hang on, so the board would show fewer copies than the player owns.
        // Warned in the editor (on this component's edit — Max Copies lives on each peg) and once at play start.
        private void OnValidate() => CheckCopies();

        private void CheckCopies()
        {
            // Unity validates switched-off objects too, on every play: a board nobody sees (the peg drum took its place, #125) has nothing to warn about.
            if (session == null || !enabled || !gameObject.activeInHierarchy || pegboard == null || !pegboard.gameObject.activeInHierarchy) return;
            foreach (var peg in session.CampaignPegTypes())
                if (peg.MaxCopies > slotsPerType)
                    Debug.LogWarning($"BarnPegboardView: {peg.name} ▸ Max Copies is {peg.MaxCopies} but the pegboard has {slotsPerType} " +
                                     "slots per type — copies past the slots won't show. Lower Max Copies or raise Slots Per Type.", this);
        }

        // "x,y" per line (spaces, tabs or ';' also separate); blank and unreadable lines are skipped.
        private Vector2[] ParseHoles(string text)
        {
            var holes = new System.Collections.Generic.List<Vector2>();
            foreach (var raw in text.Split('\n'))
            {
                var parts = raw.Trim().Split(new[] { ',', ';', ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                    float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                    holes.Add(new Vector2(x, y));
            }
            if (holes.Count == 0) Debug.LogWarning($"BarnPegboardView: no \"x,y\" lines in {holesFile.name}.", this);
            return holes.ToArray();
        }

        // A hole's world position: pixels from the PNG's top-left → the sprite's local units (its pivot, its PPU) → world.
        private Vector3 HoleWorld(int hole)
        {
            var sprite = pegboard.sprite;
            var px = _holes[hole];
            var local = new Vector3((px.x - sprite.pivot.x) / sprite.pixelsPerUnit,
                                    (sprite.rect.height - px.y - sprite.pivot.y) / sprite.pixelsPerUnit, 0f);
            return pegboard.transform.TransformPoint(local);
        }

        private SpriteRenderer Hang(PegDefinition peg, Vector3 hole, Color tint, int orderAbove) =>
            Place(peg.Sprite, hole + (Vector3)pegOffset, tint, pegScale, orderAbove, peg.Id);

        private SpriteRenderer Place(Sprite sprite, Vector3 position, Color tint, float scale, int orderAbove, string name)
        {
            if (sprite == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(pegboard.transform, worldPositionStays: false);
            go.transform.position = position;
            // World size = the sprite's own × scale, whatever the pegboard's own scale is.
            float parent = Mathf.Max(0.0001f, Mathf.Abs(pegboard.transform.lossyScale.x));
            go.transform.localScale = Vector3.one * (scale / parent);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerID = pegboard.sortingLayerID;
            sr.sortingOrder = pegboard.sortingOrder + orderAbove;
            return sr;
        }
    }
}
