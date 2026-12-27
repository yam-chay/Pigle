using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The little wooden tag (#162, Yam's pick): a thing's name and one short sentence, tied to the thing with a cord. TipHand says when, a TipSource
    /// what and where, TipPlace where it hangs; this hangs the one tag there is (WoodTag). It pops out swinging a little, follows its thing (a wolfbot
    /// climbs, the camera breathes) and is gone at once when the hand moves.
    /// It stands on an overlay canvas of its own with no scaler, so one unit is one pixel of the screen, and with no raycaster: it never takes a touch.
    /// Words and seconds: Definitions/Tips.asset. Reads only.
    /// </summary>
    public sealed class TipsView : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [SerializeField] private TipHand hand;
        [SerializeField] private Camera cam;
        [SerializeField] private TipsDefinition definition;

        [Header("Art")]
        [SerializeField] private Sprite board;      // tip_tag, with borders
        [SerializeField] private Sprite cord;       // tip_cord, upright
        [SerializeField] private Sprite post;       // tip_post: it stands on the thing
        [SerializeField] private Sprite pin;        // tip_pin
        [Tooltip("The title's: the game font's dark outline. Set by Piglings ▸ UI ▸ 3. Empty = plain.")]
        [SerializeField] private Material wordMaterial;

        [Header("Colours")]
        [SerializeField] private Color title = new Color(1f, 0.83f, 0.37f);
        [SerializeField] private Color words = new Color(1f, 0.965f, 0.90f);
        [SerializeField] private Color shadow = new Color(0.08f, 0.04f, 0.06f, 0.34f);

        [Header("Moves")]
        [SerializeField, Min(0.01f)] private float popSeconds = 0.24f;
        [SerializeField, Min(0.01f)] private float goSeconds = 0.09f;
        [Tooltip("How hard it swings as it comes out (degrees), hanging.")]
        [SerializeField, Range(0f, 30f)] private float swing = 7f;

        private readonly List<TipSource> _sources = new List<TipSource>();
        private readonly HashSet<string> _wordless = new HashSet<string>();
        private WoodTag _tag;
        private TipSpot _spot;             // under the hand the last time it was asked
        private int _key, _shown;          // its number, and the one whose tag is out
        private TipPlace _place;
        private Vector2 _hand;
        private float _gone = 1f;
        private Rect _area;

        public void Add(TipSource source) { if (!_sources.Contains(source)) _sources.Add(source); }
        public void Remove(TipSource source) => _sources.Remove(source);

        /// <summary>A tag of the same wood on the same canvas, for one that no hand brings out (WayTags, #181). The caller moves it.</summary>
        public WoodTag NewTag(string name) => new WoodTag(transform, name, new WoodTagLook { Board = board, Cord = cord, Post = post, Pin = pin, WordMaterial = wordMaterial, Title = title, Words = words, Shadow = shadow });
        /// <summary>A tag is out under the hand.</summary>
        public bool Out => _shown != 0;

        private void OnEnable() { if (hand != null) hand.ThingAt = ThingAt; }
        private void OnDisable()
        {
            if (hand != null && hand.ThingAt == ThingAt) hand.ThingAt = null;
            _shown = 0;
            _tag?.Show(false);
        }

        // ---------- what is under the hand ----------

        private int ThingAt(Vector2 screen)
        {
            _key = 0;
            var point = new TipPoint(cam, screen, hand.IsFinger);
            foreach (var source in _sources)
            {
                if (!source.TryTip(point, out var spot) || string.IsNullOrEmpty(spot.Id) || spot.Area.width <= 0f || (point.Finger && spot.MouseOnly)) continue;
                if (!TryWords(spot, out _, out _)) return 0;
                _spot = spot;
                unchecked { _key = spot.Id.GetHashCode() * 397 ^ spot.Nth; }
                if (_key == 0) _key = 1;
                return _key;
            }
            return 0;
        }

        private bool TryWords(in TipSpot spot, out string name, out string line)
        {
            name = spot.Title; line = spot.Line;
            if (!string.IsNullOrEmpty(name) || !string.IsNullOrEmpty(line)) return true;
            if (definition != null && definition.TryFind(spot.Id, out name, out line)) return true;
            if (_wordless.Add(spot.Id)) Debug.LogWarning($"tips: no words for \"{spot.Id}\" in Tips.asset, so it has no tag. Run Piglings ▸ UI ▸ Set up the tooltips.", this);
            return false;
        }

        // ---------- every frame ----------

        private void LateUpdate()
        {
            if (hand == null || cam == null || session == null) return;
            int open = hand.Open;
            if (open != _shown)
            {
                if (open != 0 && open == _key && Show()) _shown = open;
                else _shown = 0;
            }
            if (_tag == null) return;
            float dt = Time.unscaledDeltaTime;
            if (_shown == 0)
            {
                _gone = Mathf.MoveTowards(_gone, 1f, dt / goSeconds);
                if (_gone >= 1f) { _tag.Show(false); return; }
            }
            // After a finger has lifted nobody asks any more: then it stays where it was.
            else if (_key == _shown && _spot.Area != _area) Hang();

            _tag.Step(dt, popSeconds, _gone);
        }

        // Writes the tag and hangs it. False = there is no room for it anywhere (then none is better than one over its thing).
        private bool Show()
        {
            if (_tag == null) _tag = NewTag("Tag");
            TryWords(_spot, out var name, out var line);
            var picture = cam.pixelRect;
            _hand = hand.Point;
            _tag.Show(true);
            float letters = TipPlace.LetterSize(picture.width, Screen.dpi);
            for (int tries = 0; tries < 4; tries++, letters *= 0.88f)
            {
                _tag.Write(Fill(name) ?? "", Fill(line) ?? "", letters, TipPlace.MostWide(picture.width, letters));
                _place = Place();
                if (_place.Clear) break;
            }
            if (!_place.Clear) { _tag.Show(false); _gone = 1f; return false; }
            _tag.Lay(_place);
            _gone = 0f;
            // It swings away from the nearer side of the picture.
            _tag.Start(swing * (_place.KnotX < picture.center.x ? 1f : -1f));
            return true;
        }

        private string Fill(string text) => string.IsNullOrEmpty(text) || text.IndexOf('{') < 0 ? text : UiText.Fill(text,
            ("night", _spot.Night.ToString()), ("hour", _spot.Hour.ToString()), ("mult", Numbers.Mult(_spot.Mult)), ("name", _spot.Name ?? ""));

        private TipPlace Place()
        {
            _area = _spot.Area;
            var picture = cam.pixelRect;
            return TipPlace.For(TipPoint.Box(picture), TipPoint.Box(_area), _hand.x, _hand.y, hand.IsFinger, _spot.Row, _tag.Size.x, _tag.Size.y, _tag.Letters);
        }

        // The thing moved: the tag goes with it, and only looks for another place when it would leave the picture or cover something.
        private void Hang()
        {
            var place = Place();
            if (place.Clear) _place = place;
            _tag.Lay(_place);
        }
    }
}
