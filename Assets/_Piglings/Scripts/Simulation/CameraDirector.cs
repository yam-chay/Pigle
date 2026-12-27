using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>The named places the camera can be (PROTOTYPE_V2.md, "Camera frames").</summary>
    public enum CameraFrame
    {
        Night,      // fitted to tonight's built tower
        Doors,      // the barn's doors, from outside: the post-run
        BarnRoom,   // inside the open doorway: the day loadout
        Tower,      // the whole built tower, wide: slice placement
        // #107: the barn's other pickers, each framed on its thing (append only — a frame is never saved, but keep the order).
        PegShelf,   // the pegboard: the peg picker
        Stones,     // the stone pile on the rug: the main-weapon picker
        Pig,        // the pig: the night map (#108)
        Roof,       // the roof, close: tonight's stones and pegs land there (#148)
        Home,       // the whole barn from the ground up, with sky over it: the end of a won night (#148)
        Summary,    // the whole barn, small under a big sky: the night's summary is written there (#154)
        Oak,        // the oak left of the barn, from the night map (#164)
        WolfTree,   // the wolf's tree right of the barn, from the night map (#164)
    }

    /// <summary>
    /// A picker spot in the barn (#107): framed on a thing's sprites (all the renderers under <see cref="target"/>), so the
    /// frame follows the art wherever it's placed. The whole thing, its width too, is kept in the free part beside the picker's panel.
    /// </summary>
    [System.Serializable]
    public sealed class SpotFrame
    {
        [Tooltip("The thing to frame: every renderer under it counts (the pegboard, the rug's stones, the room's pig).")]
        public Transform target;
        [Tooltip("Room around the thing, as a share of its height (0.6 = 60% more than the thing itself).")]
        [Min(0f)] public float padding = 0.6f;
        [Tooltip("Never closer than this orthographic size, so a small thing doesn't fill the screen.")]
        [Min(0.1f)] public float minSize = 0.6f;
        [Tooltip("The part of the picture the panel leaves free, from the left edge (0) to the right (1). The thing is fitted into " +
                 "it and centred in it. The menu step sets the end from the panel it builds.")]
        [Range(0f, 1f)] public float freeFrom = 0.03f;
        [Range(0f, 1f)] public float freeTo = 0.53f;
    }

    /// <summary>
    /// Moves the camera between named frames (M10.C). Put it on the camera. It only moves when told to (NightFlow, between
    /// phases), with an ease in-out; nothing in play ever moves it, so the aim never fights it.
    ///
    /// Order with CameraShake: the shake puts the camera back early in Update (-900), this sets the pose (-800), gameplay
    /// reads the camera after (ThrowController, default order), and the shake adds its offset in LateUpdate on top of
    /// whatever pose this left. So a shake during a move still shakes around the moving camera.
    ///
    /// On its own (no NightFlow) it starts on the night's frame, so per-night frames apply in any scene that has it.
    /// x: every whole-barn frame is centred where the camera stands in the scene, but the Night's (#168: the barn stands in the middle of
    /// the free part between the board and the moon); the picker spots (#107) sit to one side too. Whatever is painted to the Night frame
    /// reads its pose, X included.
    /// </summary>
    [DefaultExecutionOrder(-800)]
    public sealed class CameraDirector : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The camera this moves. Empty = the Camera on this object.")]
        [SerializeField] private Camera cam;
        [Tooltip("The built tower: the Night and Tower frames fit it. Empty (or nothing built) = the Night frame stays where the camera is.")]
        [SerializeField] private TowerBuilder tower;

        [Header("Fixed frames (centre y, orthographic size)")]
        [SerializeField] private float doorsY = 2f;
        [SerializeField, Min(0.1f)] private float doorsSize = 2f;
        [SerializeField] private float barnRoomY = 1.16f;
        [SerializeField, Min(0.1f)] private float barnRoomSize = 1.15f;

        [Header("Night frame (fitted to the built tower)")]
        [Tooltip("The bottom of the Night frame (world y), the same on every night: a taller tower zooms out upward. " +
                 "3 = the first floor's foot (#139).")]
        [SerializeField] private float nightBottomY = 3f;
        [Tooltip("The share of the picture kept free over the roof in the Night frame, for the stars and the moon (#139: 0.15). " +
                 "More = the camera stands further back.")]
        [SerializeField, Range(0f, 0.5f)] private float nightSkyShare = 0.15f;

        [Tooltip("How close the camera is (#168). 0 = the whole wall is in the picture. 1 = the roof is as wide as the free part below, and the wall's " +
                 "foot is under the picture. The roof always stays whole. It steps over a row of holds, never through one. F2 in the game has a slider for it.")]
        [SerializeField, Range(0f, 1f)] private float nightFill = 0f;
        [Tooltip("At most this many floors may leave the picture at the bottom. The top floor always stays.")]
        [SerializeField, Range(0, 4)] private int nightFloorsCut = 1;
        [Tooltip("The part of the picture that is the barn's, from the left edge (0) to the right (1): after the board, before the moon's stars. " +
                 "The barn stands in its middle. 0 and 1 = the middle of the picture, as before #168.")]
        [SerializeField, Range(0f, 1f)] private float nightFreeFrom = 0f;
        [SerializeField, Range(0f, 1f)] private float nightFreeTo = 1f;

        [Header("Tower frame (fitted to the built tower)")]
        [Tooltip("The lowest thing to show: the ground under the barn (world y).")]
        [SerializeField] private float towerBottomY = 0f;
        [Tooltip("The roof: how far Barn_Top and the pig reach above the tower's top (TowerBuilder.TopY). The Night frame's top too.")]
        [SerializeField] private float towerAboveTop = 1.5f;
        [Tooltip("Half the narrow barn's width with its roof (6 units); a wider barn adds its own. The frame is never narrower than this + the margin.")]
        [SerializeField, Min(0f)] private float towerHalfWidth = 3f;
        [Tooltip("Space kept around the tower on every side.")]
        [SerializeField, Min(0f)] private float towerMargin = 0.3f;

        [Tooltip("The night map (#125): sky kept free over the roof, for the moon (world units).")]
        [SerializeField, Min(0f)] private float skyAboveRoof = 2.8f;
        [Tooltip("The night map: ground kept free under the barn (world units).")]
        [SerializeField, Min(0f)] private float groundUnderSky = 0.45f;

        [Header("After a won night (#148)")]
        [Tooltip("The roof close-up: its middle above the tower's top, and its size.")]
        [SerializeField] private float roofAboveTop = 1.6f;
        [SerializeField, Min(0.1f)] private float roofSize = 2.2f;
        [Tooltip("The whole barn at dawn: the bottom of the picture (world y), and the share kept free over the roof.")]
        [SerializeField] private float homeBottomY = -0.7f;
        [SerializeField, Range(0f, 0.5f)] private float homeSkyShare = 0.2f;

        [Header("The night's summary (#154)")]
        [Tooltip("The shares of the picture kept free over the barn's roof and under the ground. The page (SummaryPage) is laid out for these.")]
        [SerializeField, Range(0f, 0.6f)] private float summarySkyShare = 0.43f;
        [SerializeField, Range(0f, 0.3f)] private float summaryGroundShare = 0.10f;

        [Header("Picker spots in the barn (#107)")]
        [SerializeField] private SpotFrame pegShelfSpot = new SpotFrame();
        [SerializeField] private SpotFrame stonesSpot = new SpotFrame();
        [SerializeField] private SpotFrame pigSpot = new SpotFrame();
        [Tooltip("The stone choice (#159): it knows its own frame. Empty = the Stones Spot above.")]
        [SerializeField] private StoneChoice stoneChoice;
        [Tooltip("The oak (#164): it knows its own frame. Empty = the Tower frame.")]
        [SerializeField] private OakGarden oak;
        [Tooltip("The wolf's tree (#164): it knows its own frame. Empty = the Tower frame.")]
        [SerializeField] private WolfGarden wolfTree;

        [Header("Nudge (hovering something in the barn)")]
        [Tooltip("Seconds to ease into a nudge and back out of it.")]
        [SerializeField, Min(0.01f)] private float nudgeSeconds = 0.25f;

        private const float PanelAspect = 16f / 9f;   // the frame the panels are laid out in (GameFrameRect, 1920×1080)

        private float _x;
        private CameraPose _rest;        // the frame's own pose, without the nudge
        private Vector2 _nudge, _nudgeTarget, _nudgeVelocity;   // a small pan on top of the frame
        private float _zoom, _zoomTarget, _zoomVelocity;        // a small zoom-in (0.05 = 5% closer)
        private bool _placed;            // a frame was set (by NightFlow, or Start's default)
        private CameraPose _from, _to;
        private float _seconds, _elapsed;
        private CameraEase _ease;
        private bool _dive;              // into the stone choice or to a tree, or back out (CameraFraming.Dive)
        private bool _warnedNoTower;
        private bool _warnedNoSpot;

        /// <summary>True while easing between frames. NightFlow keeps its buttons off meanwhile.</summary>
        public bool IsMoving { get; private set; }
        /// <summary>The frame the camera is at, or heading to.</summary>
        public CameraFrame Target { get; private set; }
        /// <summary>The bottom of tonight's picture (world y): the wall's foot, or higher when the camera is closer (#168).</summary>
        public float NightBottomY { get { var night = PoseOf(CameraFrame.Night); return night.Y - night.Size; } }

        // ---------- the night's fill (#168), live for the debug panel: a play session's change is never saved ----------

        public float NightFill { get => nightFill; set => nightFill = Mathf.Clamp01(value); }
        public int NightFloorsCut { get => nightFloorsCut; set => nightFloorsCut = Mathf.Clamp(value, 0, 4); }
        /// <summary>How much of the wall is under the night's picture (world units).</summary>
        public float NightCut => tower != null && tower.SliceCount > 0
            ? CameraFraming.NightCut(nightBottomY, tower.TopY + towerAboveTop, nightSkyShare, tower.Width.Eaves, Fill, tower.SliceCount, tower.SliceHeight, Aspect) : 0f;
        private PictureFill Fill => new PictureFill(nightFreeFrom, nightFreeTo, nightFill, nightFloorsCut);
        private float Aspect => cam != null ? cam.aspect : PanelAspect;
        /// <summary>0..1 through the current move (1 when still), before the ease. For views that follow a move (the moon).</summary>
        public float Progress => IsMoving && _seconds > 0f ? Mathf.Clamp01(_elapsed / _seconds) : 1f;

        /// <summary>Seconds until the current move is over (0 when still).</summary>
        public float SecondsLeft => IsMoving ? Mathf.Max(0f, _seconds - _elapsed) : 0f;

        private void Awake()
        {
            if (cam == null) TryGetComponent(out cam);
            _x = transform.position.x;
        }

        private void Start()
        {
            if (cam == null) { Debug.LogWarning("CameraDirector: no Camera on this object and none assigned — it can't move anything.", this); return; }
            // NightFlow (default order, so its Start runs after this one) snaps to the Doors right after: same frame, never drawn.
            if (!_placed) SnapTo(CameraFrame.Night);
        }

        /// <summary>The pose of a frame right now (Night and Tower from the built tower).</summary>
        public CameraPose PoseOf(CameraFrame frame)
        {
            switch (frame)
            {
                case CameraFrame.Doors: return new CameraPose(doorsY, doorsSize);
                case CameraFrame.BarnRoom: return new CameraPose(barnRoomY, barnRoomSize);
                case CameraFrame.Tower: return TowerPose();
                case CameraFrame.PegShelf: return SpotPose(pegShelfSpot);
                case CameraFrame.Stones: return stoneChoice != null ? stoneChoice.Frame(cam != null ? cam.aspect : PanelAspect, _x) : SpotPose(stonesSpot);
                case CameraFrame.Pig: return SpotPose(pigSpot);
                case CameraFrame.Oak: return oak != null ? oak.Frame(Aspect, _x) : TowerPose();
                case CameraFrame.WolfTree: return wolfTree != null ? wolfTree.Frame(Aspect, _x) : TowerPose();
                case CameraFrame.Roof: return tower != null && tower.SliceCount > 0 ? new CameraPose(tower.TopY + roofAboveTop, roofSize) : NightPose();
                case CameraFrame.Home: return tower != null && tower.SliceCount > 0 ? CameraFraming.Night(homeBottomY, tower.TopY + towerAboveTop, homeSkyShare) : NightPose();
                case CameraFrame.Summary: return tower != null && tower.SliceCount > 0 ? CameraFraming.Summary(tower.TopY + towerAboveTop, summarySkyShare, summaryGroundShare) : NightPose();
                default: return NightPose();
            }
        }

        // Top at the roof of tonight's tower, bottom at the wall's foot or a bit up the wall (Night Fill): CameraDirector frames every night (no per-night override).
        // Without a built tower there's nothing to fit (NightSession already logged why): stay where the camera is.
        private CameraPose NightPose() =>
            tower != null && tower.SliceCount > 0
                ? CameraFraming.Night(nightBottomY, tower.TopY + towerAboveTop, nightSkyShare, tower.Width.Eaves, Fill, tower.SliceCount, tower.SliceHeight, Aspect)
                : cam != null ? Current() : new CameraPose(transform.position.y, 5f);

        /// <summary>
        /// How far (world units) the camera is from a frame right now — for timing a move by its speed. Up / down and, since
        /// the picker spots (#107), sideways too: leaving the night map for the doors slides back to the middle as it goes down.
        /// </summary>
        public float DistanceTo(CameraFrame frame) => cam != null ? CameraFraming.Distance(Current(), PoseOf(frame)) : 0f;

        /// <summary>Jump to a frame, no move (the boot after a reload: the same view as before it, so the cut is invisible).</summary>
        public void SnapTo(CameraFrame frame)
        {
            _placed = true;
            Target = frame;
            IsMoving = false;
            _rest = PoseOf(frame);
            _nudge = _nudgeTarget = _nudgeVelocity = Vector2.zero;
            _zoom = _zoomTarget = _zoomVelocity = 0f;
            Apply(_rest);
        }

        /// <summary>
        /// A small, eased pan (<paramref name="pan"/>, world units) and zoom-in (<paramref name="zoom"/>, 0.05 = 5% closer)
        /// on top of the frame the camera rests on — hovering the materials pile leans the camera toward it. (0, 0) eases
        /// back. Ignored while moving: a move always lands on the plain frame.
        /// </summary>
        public void Nudge(Vector2 pan, float zoom)
        {
            _nudgeTarget = pan;
            _zoomTarget = Mathf.Clamp(zoom, -0.5f, 0.5f);
        }

        /// <summary>
        /// Ease from wherever the camera is now (mid-move too) to a frame over <paramref name="seconds"/>.
        /// The target pose is read now: a frame that changes later (a rebuilt tower) needs another MoveTo.
        /// </summary>
        public void MoveTo(CameraFrame frame, float seconds) => MoveTo(frame, seconds, CameraEase.InOut);

        /// <summary>A move with a given ease shape (M10.S: In / Out let two moves join at full speed across a reload).</summary>
        public void MoveTo(CameraFrame frame, float seconds, CameraEase ease) => MoveTo(frame, PoseOf(frame), seconds, ease);

        /// <summary>
        /// The Tower frame, but fitted to a tower with its top at <paramref name="topY"/>: the night map changes the tower while the
        /// camera is on it, so the frame must already fit the taller of the two.
        /// </summary>
        public void MoveToTower(float topY, float seconds) =>
            MoveTo(CameraFrame.Tower, tower != null && tower.SliceCount > 0 ? TowerPoseAt(topY) : PoseOf(CameraFrame.Tower), seconds, CameraEase.InOut);

        /// <summary>
        /// The night map (#125): the Tower frame with room over the roof for the moon, fitted to a tower with its top at <paramref name="topY"/>
        /// (the tallest one the moon can reach, so the picture stands still while the tower changes).
        /// </summary>
        public void MoveToSky(float topY, float seconds) =>
            MoveTo(CameraFrame.Tower, tower != null && tower.SliceCount > 0 ? TowerPoseAt(topY + skyAboveRoof, groundUnderSky) : PoseOf(CameraFrame.Tower), seconds, CameraEase.InOut);

        /// <summary>The frame's own pose: where the camera rests, or is going to (no nudge).</summary>
        public CameraPose Goal => IsMoving ? _to : _rest;
        /// <summary>The picture's size now, without the nudge.</summary>
        public float RestSize => cam != null ? Current().Size : 0f;
        /// <summary>The x every whole-barn frame is centred on.</summary>
        public float HomeX => _x;

        private void MoveTo(CameraFrame frame, CameraPose pose, float seconds, CameraEase ease)
        {
            _ease = ease;
            _dive = (stoneChoice != null && (frame == CameraFrame.Stones || Target == CameraFrame.Stones)) || frame == CameraFrame.Oak || Target == CameraFrame.Oak
                    || frame == CameraFrame.WolfTree || Target == CameraFrame.WolfTree;
            if (seconds <= 0f || cam == null) { SnapTo(frame); return; }
            _placed = true;
            Target = frame;
            _from = Current();   // the frame under any nudge; the nudge itself eases out during the move
            _nudgeTarget = Vector2.zero;
            _zoomTarget = 0f;
            _to = pose;
            _seconds = seconds;
            _elapsed = 0f;
            IsMoving = true;
        }

        private void Update()
        {
            FollowFill();
            bool nudging = _nudge.sqrMagnitude > 1e-8f || _nudgeTarget.sqrMagnitude > 1e-8f
                           || Mathf.Abs(_zoom) > 1e-5f || Mathf.Abs(_zoomTarget) > 1e-5f;
            if (!IsMoving && !nudging) return;

            var pose = _rest;
            if (IsMoving)
            {
                _nudgeTarget = Vector2.zero;
                _zoomTarget = 0f;
                _elapsed += Time.deltaTime;
                float t = _elapsed / _seconds;
                float eased = CameraFraming.Ease(t, _ease);
                pose = _dive ? CameraFraming.Dive(_from, _to, eased) : CameraFraming.Between(_from, _to, eased);
                if (t >= 1f) { IsMoving = false; _rest = _to; }
            }
            _nudge = Vector2.SmoothDamp(_nudge, _nudgeTarget, ref _nudgeVelocity, nudgeSeconds);
            _zoom = Mathf.SmoothDamp(_zoom, _zoomTarget, ref _zoomVelocity, nudgeSeconds);
            Apply(pose);
        }

        // The debug panel or the Inspector changed the night's picture while it's on: it's there at once. Not while anything moves the camera.
        private void FollowFill()
        {
            if (IsMoving || Target != CameraFrame.Night || tower == null || tower.SliceCount == 0) return;
            var night = NightPose();
            if (Mathf.Abs(night.Size - _rest.Size) < 1e-4f && Mathf.Abs(night.Y - _rest.Y) < 1e-4f && Mathf.Abs(night.X - _rest.X) < 1e-4f) return;
            _rest = night;
            Apply(night);
        }

        // A spot frame from its thing's sprites right now (the rug's stones are spawned at Start, so read it when asked).
        // No target or nothing drawn under it: the barn room's frame, with a warning once — the flow still works.
        private CameraPose SpotPose(SpotFrame spot)
        {
            if (spot != null && spot.target != null && BarnBounds.TryOf(spot.target, out var b))
                return CameraFraming.SpotBeside(b.center.x, b.center.y, b.extents.x, b.extents.y, spot.padding, spot.minSize, _x,
                                                spot.freeFrom, spot.freeTo, cam != null ? cam.aspect : PanelAspect, PanelAspect);
            if (!_warnedNoSpot)
            {
                _warnedNoSpot = true;
                Debug.LogWarning("CameraDirector: a picker spot has no Target (or nothing drawn under it) — it uses the barn room's frame. " +
                                 "Run Piglings ▸ Barn ▸ Add barn hub pickers to open scene.", this);
            }
            return PoseOf(CameraFrame.BarnRoom);
        }

        private CameraPose TowerPose()
        {
            if (tower != null && tower.SliceCount > 0)
                return TowerPoseAt(tower.TopY);
            if (!_warnedNoTower)
            {
                _warnedNoTower = true;
                Debug.LogWarning("CameraDirector: no built tower (Tower unset, or the night has no slices) — the Tower frame is the night's frame.", this);
            }
            return PoseOf(CameraFrame.Night);
        }

        private CameraPose TowerPoseAt(float topY, float below = 0f) =>
            CameraFraming.Tower(towerBottomY - below, topY + towerAboveTop, towerHalfWidth + tower.Width.Grow, towerMargin, cam != null ? cam.aspect : 16f / 9f);

        // The pose without the nudge (what a move starts from).
        private CameraPose Current() => new CameraPose(transform.position.y - _nudge.y, cam.orthographicSize / Mathf.Max(0.01f, 1f - _zoom),
                                                       transform.position.x - _x - _nudge.x);

        // The frame's pose, with the nudge on top (zero unless something in the barn is hovered).
        private void Apply(CameraPose pose)
        {
            if (cam == null) return;
            transform.position = new Vector3(_x + pose.X + _nudge.x, pose.Y + _nudge.y, transform.position.z);
            cam.orthographicSize = pose.Size * (1f - _zoom);
        }

        // Tuning in play mode: right-click the component's header, change a frame's numbers, show it again.
        [ContextMenu("Show frame/Night")] private void ShowNight() => DebugShow(CameraFrame.Night);
        [ContextMenu("Show frame/Doors")] private void ShowDoors() => DebugShow(CameraFrame.Doors);
        [ContextMenu("Show frame/Barn room")] private void ShowBarnRoom() => DebugShow(CameraFrame.BarnRoom);
        [ContextMenu("Show frame/Tower")] private void ShowTower() => DebugShow(CameraFrame.Tower);
        [ContextMenu("Show frame/Peg shelf")] private void ShowPegShelf() => DebugShow(CameraFrame.PegShelf);
        [ContextMenu("Show frame/Stones")] private void ShowStones() => DebugShow(CameraFrame.Stones);
        [ContextMenu("Show frame/Roof")] private void ShowRoof() => DebugShow(CameraFrame.Roof);
        [ContextMenu("Show frame/Home")] private void ShowHome() => DebugShow(CameraFrame.Home);
        [ContextMenu("Show frame/Summary")] private void ShowSummary() => DebugShow(CameraFrame.Summary);
        [ContextMenu("Show frame/Pig")] private void ShowPig() => DebugShow(CameraFrame.Pig);

        private void DebugShow(CameraFrame frame)
        {
            if (!Application.isPlaying || session == null || session.State == null)
            {
                Debug.LogWarning("Show frame works in play mode only (the Night and Tower frames need tonight's night and tower).", this);
                return;
            }
            SnapTo(frame);
            Debug.Log($"CameraDirector: {frame} — {PoseOf(frame)}", this);
        }

        // The two fixed frames as boxes in the Scene view (select the camera), at the camera's aspect.
        private void OnDrawGizmosSelected()
        {
            var c = cam != null ? cam : GetComponent<Camera>();
            float aspect = c != null ? c.aspect : 16f / 9f;
            float x = Application.isPlaying ? _x : transform.position.x;
            DrawFrame(x, new CameraPose(doorsY, doorsSize), aspect, new Color(1f, 0.8f, 0.2f));
            DrawFrame(x, new CameraPose(barnRoomY, barnRoomSize), aspect, new Color(0.4f, 0.9f, 1f));
        }

        private static void DrawFrame(float x, CameraPose pose, float aspect, Color colour)
        {
            Gizmos.color = colour;
            Gizmos.DrawWireCube(new Vector3(x, pose.Y, 0f), new Vector3(pose.Size * 2f * aspect, pose.Size * 2f, 0f));
        }
    }
}
