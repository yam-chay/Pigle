using System;
using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the oak on the night map and close up (#164, OakGarden): OakPicture is the picture, StagePainter the renderers, one sheet (oak_sheet) all the
    /// drawings. The room's own pig comes out with the basket: a copy of him, and the one in the doorway is gone meanwhile. Everything stands on one root
    /// at the trunk's foot, in front of the barn and behind the map's moon; the root is off whenever the map's sky isn't there. Reads only.
    /// Set up by Piglings ▸ Oak ▸ Set up the oak's screen.
    /// </summary>
    public sealed class OakView : MonoBehaviour, IOakPaint
    {
        [SerializeField] private OakGarden garden;
        [SerializeField] private NightSession session;
        [Tooltip("The barn room's pig. A copy of him comes to the oak.")]
        [SerializeField] private Transform roomPig;

        [Header("Drawing")]
        [Tooltip("oak_sheet. Its pieces' places are OakSheet, written by Tools/Art/oak_sheet.py with the picture.")]
        [SerializeField] private Texture2D sheet;
        [Tooltip("Sprite-Unlit-Default: the night's lights never touch it.")]
        [SerializeField] private Material material;
        [Tooltip("The game font's outline. Set by Piglings > UI > 3.")]
        [SerializeField] private Material wordMaterial;
        [Tooltip("How thick the letters' outline is here.")]
        [SerializeField, Range(0f, 0.5f)] private float wordOutline = 0.4f;
        [SerializeField] private string sortingLayer = "PopUp";
        [Tooltip("In front of the barn, behind the map's moon (0) and the floating arrow (120). It takes up to about 250 from here on.")]
        [SerializeField] private int firstOrder = -500;

        private Sprite[] _pieces;
        private Transform _root;
        private StagePainter _paint;
        private Material _words;
        private OakBrush _brush;
        private OakPicture _picture;
        private OakPlay _pictureOf;
        private SpriteMask _wall;
        private GameObject _pig;
        private SortingGroup _pigOrder;
        private float _pigTall = 1f; private Vector2 _pigFeet;     // his height and his feet from his own pivot, at scale 1 (world units)
        private Renderer[] _inRoom = Array.Empty<Renderer>();
        private bool _drawing, _roomHidden, _warned;

        private void OnDisable() => Leave();
        private void OnDestroy()
        {
            if (_pieces != null) foreach (var piece in _pieces) if (piece != null) Destroy(piece);
            if (_words != null) Destroy(_words);
        }

        // After OakGarden's step and the camera's.
        private void LateUpdate()
        {
            bool shown = garden != null && garden.Shown && garden.Play != null && garden.Alpha > 0.002f;
            if (shown && sheet == null)
            {
                if (!_warned) { _warned = true; Debug.LogWarning("OakView: no sheet. Copy the art in and run Piglings > Oak > Set up the oak's screen.", this); }
                shown = false;
            }
            if (!shown) { Leave(); return; }
            if (!_drawing) Enter();

            for (float left = Mathf.Min(Time.deltaTime, 0.1f); left > 1e-5f; left -= 1f / 60f) _picture.Step(Mathf.Min(left, 1f / 60f));
            HideRoomPig(garden.Play.Zoom > 0.001f);
            // The demo's wall cuts what is on it. Only while there is one: nothing else under this sky may meet the mask.
            bool wall = garden.Play.Dim > 0.01f;
            if (_wall.gameObject.activeSelf != wall) _wall.gameObject.SetActive(wall);

            _paint.Begin();
            _paint.StartAt(firstOrder);
            _picture.Draw(garden.Alpha);
            _paint.End();
        }

        private void Enter()
        {
            _drawing = true;
            if (_root == null) Make();
            if (_pictureOf != garden.Play)
            {
                _pictureOf = garden.Play;
                _brush = new OakBrush { Paint = this };
                _picture = new OakPicture(garden.Play, _brush, WordsOf(session.Texts)) { Pig = PutPig };
            }
            _root.gameObject.SetActive(true);
            _root.position = new Vector3(garden.Foot.x, garden.Foot.y, 0f);
            _root.localScale = Vector3.one * OakStage.Pixel;
            if (roomPig == null || !BarnBounds.TryOf(roomPig, out var there)) return;
            // He starts exactly where he stands in the doorway.
            var feet = garden.ToStage(new Vector2(there.center.x, there.min.y));
            _picture.PigDoorX = feet.x; _picture.PigDoorY = feet.y;
            _picture.PigTallAtDoor = there.size.y / OakStage.Pixel;
        }

        private void Leave()
        {
            if (!_drawing) return;
            _drawing = false;
            HideRoomPig(false);
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private static OakWords WordsOf(UiTextsDefinition t) => new OakWords
        {
            Or = t.oakOr, HintHang = t.oakHintHang, HintLook = t.oakHintLook, HintPull = t.oakHintPull, LetGo = t.oakLetGo, LetGoMany = t.oakLetGoMany,
            Hang = t.oakHang, HangMany = t.oakHangMany, TakeBack = t.oakTakeBack, TakeBackMany = t.oakTakeBackMany, FirstOne = t.oakFirstOne, FirstMany = t.oakFirstMany,
        };

        private void Make()
        {
            _root = new GameObject("Oak (made at play)").transform;
            _root.SetParent(transform, worldPositionStays: false);
            _pieces = new Sprite[OakSheet.Count];
            // The sheet may be imported smaller than it was drawn.
            float share = sheet.width / (float)OakSheet.Wide;
            for (int i = 0; i < _pieces.Length; i++)
            {
                var (x, y, wide, high) = OakSheet.RectOf((OakPiece)i);
                var rect = new Rect(x * share, (OakSheet.High - y - high) * share, wide * share, high * share);
                _pieces[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), wide / OakSheet.WideOf((OakPiece)i) * share, 0, SpriteMeshType.FullRect);
                _pieces[i].name = ((OakPiece)i).ToString();
            }
            if (wordMaterial != null)
            {
                _words = new Material(wordMaterial) { name = "Oak words" };
                _words.SetFloat("_OutlineWidth", wordOutline);
                _words.SetFloat("_FaceDilate", wordOutline);
            }
            else Debug.LogWarning("OakView: no Word Material, so the letters have no outline. Run Piglings > UI > 3. Set the game's font everywhere.", this);
            int layer = SortingLayer.NameToID(sortingLayer);
            _paint = new StagePainter(_root, material, _words, layer, OakStage.TreeX, OakStage.GroundY);

            _wall = new GameObject("The demo's wall").AddComponent<SpriteMask>();
            _wall.transform.SetParent(_root, worldPositionStays: false);
            _wall.sprite = _pieces[(int)OakPiece.Square];
            Vector2 size = _wall.sprite.bounds.size;
            _wall.transform.localPosition = new Vector3(OakStage.DemoX - OakStage.TreeX, OakStage.GroundY - OakStage.DemoBottom + OakStage.DemoTall / 2f, 0f);
            _wall.transform.localScale = new Vector3(OakStage.DemoWide / size.x, OakStage.DemoTall / size.y, 1f);
            _wall.gameObject.SetActive(false);
            MakePig(layer);
        }

        // The room's own pig again, as beside the stones (#159): he breathes, and he is sharp up close.
        private void MakePig(int layer)
        {
            if (roomPig == null || !BarnBounds.TryOf(roomPig, out var b) || b.size.y <= 0f) return;
            float own = Mathf.Max(1e-4f, Mathf.Abs(roomPig.lossyScale.y));
            _inRoom = roomPig.GetComponentsInChildren<Renderer>(true);
            _pig = Instantiate(roomPig.gameObject, _root);
            _pig.name = "Pig at the oak";
            _pig.transform.localRotation = Quaternion.identity;
            _pigTall = b.size.y / own;
            _pigFeet = new Vector2(b.center.x - roomPig.position.x, b.min.y - roomPig.position.y) / own;
            _pigOrder = _pig.TryGetComponent(out SortingGroup group) ? group : _pig.AddComponent<SortingGroup>();
            _pigOrder.sortingLayerID = layer;
            _pig.SetActive(false);
        }

        // Not enabled: his own scripts use that.
        private void HideRoomPig(bool on)
        {
            if (_roomHidden == on) return;
            _roomHidden = on;
            foreach (var one in _inRoom) if (one != null) one.forceRenderingOff = on;
        }

        // From the picture, at his turn between the tree and the flowers.
        private void PutPig(float x, float y, float tall)
        {
            if (_pig == null) return;
            bool there = tall > 0f;
            if (_pig.activeSelf != there) _pig.SetActive(there);
            if (!there) return;
            _pigOrder.sortingOrder = _paint.TakeOrder();
            float scale = tall / _pigTall;
            _pig.transform.localScale = Vector3.one * scale;
            _pig.transform.localPosition = new Vector3(x - OakStage.TreeX - _pigFeet.x * scale, OakStage.GroundY - y - _pigFeet.y * scale, 0f);
        }

        // ---------- IOakPaint ----------

        void IOakPaint.Piece(OakPiece piece, float x, float y, float wide, float high, float turn, OakTint tint) =>
            _paint.Picture(_pieces[(int)piece], x, y, wide, high, turn, new Color(tint.R, tint.G, tint.B, tint.A));
        void IOakPaint.Words(string says, float x, float y, float size, OakTint tint) => _paint.Words(says, x, y, size, new Color(tint.R, tint.G, tint.B, tint.A));
        float IOakPaint.WidthOf(string says, float size) => _paint.WidthOf(says, size);
        void IOakPaint.OnWall(bool on) => _paint.Masked = on;
    }
}
