using Piglings.Definitions;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// Draws the wolf's tree on the night map and close up (#164, WolfGarden), the way OakView draws the oak: WolfPicture is the picture, StagePainter the
    /// renderers. Its own drawings are wolftree_sheet; the demo's wall, pegs and stones are the oak's sheet again. Everything stands on one root at the
    /// tower's foot, off whenever the map's sky isn't there. Reads only. Set up by Piglings ▸ Wolfbots ▸ Set up the wolf's tree's screen.
    /// </summary>
    public sealed class WolfTreeView : MonoBehaviour, IWolfPaint
    {
        [SerializeField] private WolfGarden garden;
        [SerializeField] private NightSession session;

        [Header("Drawing")]
        [Tooltip("wolftree_sheet. Its pieces' places are WolfTreeSheet, written by Tools/Art/wolftree_sheet.py with the picture.")]
        [SerializeField] private Texture2D sheet;
        [Tooltip("oak_sheet: the demo's wall, its pegs and its stone.")]
        [SerializeField] private Texture2D oakSheet;
        [Tooltip("Sprite-Unlit-Default: the night's lights never touch it.")]
        [SerializeField] private Material material;
        [Tooltip("The game font's outline. Set by Piglings > UI > 3.")]
        [SerializeField] private Material wordMaterial;
        [Tooltip("How thick the letters' outline is here.")]
        [SerializeField, Range(0f, 0.5f)] private float wordOutline = 0.4f;
        [SerializeField] private string sortingLayer = "PopUp";
        [Tooltip("In front of the barn, behind the map's moon (0) and the floating arrow (120). It takes up to about 200 from here on.")]
        [SerializeField] private int firstOrder = -500;

        private Sprite[] _own, _oak;
        private Transform _root;
        private StagePainter _paint;
        private Material _words;
        private WolfPicture _picture;
        private WolfPlay _pictureOf;
        private SpriteMask _wall;
        private bool _drawing, _warned;

        private void OnDisable() => Leave();
        private void OnDestroy()
        {
            Clear(_own); Clear(_oak);
            if (_words != null) Destroy(_words);
        }
        private static void Clear(Sprite[] pieces) { if (pieces != null) foreach (var piece in pieces) if (piece != null) Destroy(piece); }

        // After WolfGarden's step and the camera's.
        private void LateUpdate()
        {
            bool shown = garden != null && garden.Shown && garden.Play != null && garden.Alpha > 0.002f;
            if (shown && (sheet == null || oakSheet == null))
            {
                if (!_warned) { _warned = true; Debug.LogWarning("WolfTreeView: no sheet. Copy the art in and run Piglings > Wolfbots > Set up the wolf's tree's screen.", this); }
                shown = false;
            }
            if (!shown) { Leave(); return; }
            if (!_drawing) Enter();

            for (float left = Mathf.Min(Time.deltaTime, 0.1f); left > 1e-5f; left -= 1f / 60f) _picture.Step(Mathf.Min(left, 1f / 60f));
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
                _picture = new WolfPicture(garden.Play, this, WordsOf(session != null ? session.Texts : null));
            }
            _root.gameObject.SetActive(true);
            _root.position = new Vector3(garden.Foot.x, garden.Foot.y, 0f);
            _root.localScale = Vector3.one * OakStage.Pixel;
        }

        private void Leave()
        {
            if (!_drawing) return;
            _drawing = false;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private static WolfWords WordsOf(UiTextsDefinition t) => t == null ? new WolfWords() : new WolfWords
        {
            HintDrag = t.wolfHintDrag, HintLook = t.wolfHintLook, LetGo = t.wolfLetGo, LetGoHome = t.wolfLetGoHome, Invite = t.wolfInvite, SendHome = t.wolfSendHome,
            Leads = t.wolfLeads, NoGuests = t.wolfNoGuests, KnockHimOff = t.wolfKnockHimOff, LetHimClimb = t.wolfLetHimClimb,
        };

        private void Make()
        {
            _root = new GameObject("Wolf's tree (made at play)").transform;
            _root.SetParent(transform, worldPositionStays: false);
            _own = new Sprite[WolfTreeSheet.Count];
            for (int i = 0; i < _own.Length; i++) _own[i] = Cut(sheet, WolfTreeSheet.Wide, WolfTreeSheet.High, WolfTreeSheet.RectOf((TowerPiece)i), WolfTreeSheet.WideOf((TowerPiece)i), ((TowerPiece)i).ToString());
            _oak = new Sprite[OakSheet.Count];
            for (int i = 0; i < _oak.Length; i++) _oak[i] = Cut(oakSheet, OakSheet.Wide, OakSheet.High, OakSheet.RectOf((OakPiece)i), OakSheet.WideOf((OakPiece)i), ((OakPiece)i).ToString());
            if (wordMaterial != null)
            {
                _words = new Material(wordMaterial) { name = "Wolf's tree words" };
                _words.SetFloat("_OutlineWidth", wordOutline);
                _words.SetFloat("_FaceDilate", wordOutline);
            }
            else Debug.LogWarning("WolfTreeView: no Word Material, so the letters have no outline. Run Piglings > UI > 3. Set the game's font everywhere.", this);
            int layer = SortingLayer.NameToID(sortingLayer);
            _paint = new StagePainter(_root, material, _words, layer, WolfStage.TreeX, WolfStage.GroundY);

            _wall = new GameObject("The demo's wall").AddComponent<SpriteMask>();
            _wall.transform.SetParent(_root, worldPositionStays: false);
            _wall.sprite = _oak[(int)OakPiece.Square];
            Vector2 size = _wall.sprite.bounds.size;
            _wall.transform.localPosition = new Vector3(WolfStage.DemoX - WolfStage.TreeX, WolfStage.GroundY - WolfStage.DemoBottom + WolfStage.DemoTall / 2f, 0f);
            _wall.transform.localScale = new Vector3(WolfStage.DemoWide / size.x, WolfStage.DemoTall / size.y, 1f);
            _wall.gameObject.SetActive(false);
        }

        // The sheet may be imported smaller than it was drawn.
        private static Sprite Cut(Texture2D from, int fullWide, int fullHigh, (float x, float y, float wide, float high) at, float units, string name)
        {
            float share = from.width / (float)fullWide;
            var rect = new Rect(at.x * share, (fullHigh - at.y - at.high) * share, at.wide * share, at.high * share);
            var sprite = Sprite.Create(from, rect, new Vector2(0.5f, 0.5f), at.wide / units * share, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        // ---------- IWolfPaint ----------

        void IWolfPaint.Piece(TowerPiece piece, float x, float y, float wide, float high, float turn, OakTint tint) =>
            _paint.Picture(_own[(int)piece], x, y, wide, high, turn, new Color(tint.R, tint.G, tint.B, tint.A));
        void IOakPaint.Piece(OakPiece piece, float x, float y, float wide, float high, float turn, OakTint tint) =>
            _paint.Picture(_oak[(int)piece], x, y, wide, high, turn, new Color(tint.R, tint.G, tint.B, tint.A));
        void IOakPaint.Words(string says, float x, float y, float size, OakTint tint) => _paint.Words(says, x, y, size, new Color(tint.R, tint.G, tint.B, tint.A));
        float IOakPaint.WidthOf(string says, float size) => _paint.WidthOf(says, size);
        void IOakPaint.OnWall(bool on) => _paint.Masked = on;
    }
}
