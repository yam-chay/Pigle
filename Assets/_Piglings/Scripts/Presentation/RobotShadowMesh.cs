using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using UnityEngine.UI;

namespace Piglings.Presentation
{
    /// <summary>
    /// Every robot's wall shadow, in the pose the robot has this frame (#138; Yam 2026-12-25: static ones break the
    /// immersion). The robot's own part shapes are laid out again from its bones, moved by the shadow's offset, all in one
    /// mesh: two draw calls however many robots there are. A plain class owned by WallShadows.
    ///
    /// Overlapping parts must not get darker, so each pixel is drawn once: the first part marks it in the stencil buffer and
    /// the next one skips it. A second, invisible draw of the same mesh then wipes the marks. That needs no shader of our own: Unity's UI/Default has the stencil settings (UI masks use them).
    ///
    /// What it costs (#183): about 550 points a robot, laid out and sent every frame. So a point is 24 bytes, and the triangles are only sent when
    /// other parts are drawn than the frame before.
    /// </summary>
    public sealed class RobotShadowMesh
    {
        // One bit of the stencil buffer, the highest: masks (UI and sprite) count from the lowest, so wiping it leaves theirs
        // alone. It must be wiped: "visible inside mask" passes on any value from 1 up, so a mark left behind would show the
        // pig's hidden half through a robot's shadow at the hole.
        private const int StencilBit = 128;
        // A part's edge starts at half its alpha, and is doubled to end at full strength. Without this, the nearly clear
        // pixels around the first part would mark the stencil too, and leave a light line where two parts meet.
        private const float EdgeCut = 0.5f;
        // Added to the art's colour (and divided out again), so the shadow is one flat colour and not a dark robot.
        private const float Flatten = 50f;

        // One sprite's outline in the space of what carries it: the bone of a skinned part (every part of this rig follows exactly one bone, so posing
        // it is one matrix), or the part's own transform when it has no skin (the plain wolfbot, PlainWolfbotTool). Shared by all robots.
        private sealed class Shape { public int Id; public Vector2[] Points; public ushort[] U, V, Triangles; public int Bone; }

        // As it goes to the graphics card. The colour in half floats: it is far under 1/255 and its alpha goes over 1 (Flatten, EdgeCut), so bytes can't hold it.
        [StructLayout(LayoutKind.Sequential)]
        private struct Point { public Vector3 At; public ushort R, G, B, A; public ushort U, V; }
        private static readonly VertexAttributeDescriptor[] PointLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2),
        };
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        private const int MostPoints = 65535;   // 16 bit triangles: more than a hundred robots

        private struct Part { public SpriteRenderer Look; public Transform Bone; public Shape Shape; }

        /// <summary>One robot's parts, found once when it spawns.</summary>
        public sealed class Rig
        {
            private readonly List<Part> _parts = new List<Part>();
            internal int Count => _parts.Count;
            internal SpriteRenderer Look(int i) => _parts[i].Look;

            internal static Rig Of(RobotShadowMesh owner, GameObject robot)
            {
                var rig = new Rig();
                // One mesh, one texture: the rig's. What a special wolfbot wears (RobotGear) has its own pictures, so it has no shadow.
                Texture2D sheet = null;
                foreach (var look in robot.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
                    if (look.name == "body" && look.sprite != null) { sheet = look.sprite.texture; break; }
                foreach (var look in robot.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
                {
                    // The eyes lie inside the body's outline, and sparks are light.
                    if (look.sprite == null || look.name == "sparks" || look.name.StartsWith("eye_")) continue;
                    if (sheet != null && look.sprite.texture != sheet) continue;
                    bool hasSkin = look.TryGetComponent(out SpriteSkin skin);
                    var shape = owner.ShapeOf(look.sprite, hasSkin);
                    var bones = hasSkin ? skin.boneTransforms : null;
                    bool skinned = shape.Bone >= 0 && bones != null && shape.Bone < bones.Length && bones[shape.Bone] != null;
                    if (shape.Bone >= 0 && !skinned) continue;   // its points are in a bone's space: without the bone, no place for it
                    var part = new Part { Look = look, Bone = skinned ? bones[shape.Bone] : look.transform, Shape = shape };
                    // The body first: where a fading limb crosses it, the body's full shadow wins.
                    if (look.name == "body") rig._parts.Insert(0, part); else rig._parts.Add(part);
                }
                return rig;
            }

            internal void AddTo(RobotShadowMesh mesh, Vector2 offset, Color colour)
            {
                if (_parts.Count == 0 || _parts[0].Look == null) return;
                // The whole robot is faded in a breach and in a placement round; its shadow has its own rule for that
                // (WallShadows). So only a part's alpha compared to the body's counts: the limbs the Break clip fades out.
                float whole = Mathf.Max(0.01f, _parts[0].Look.color.a);
                foreach (var part in _parts)
                {
                    if (part.Look == null || part.Bone == null || !part.Look.enabled || !part.Look.gameObject.activeInHierarchy) continue;
                    float alpha = Mathf.Clamp01(part.Look.color.a / whole);
                    if (alpha > 0.01f) mesh.Add(part.Shape, part.Bone.localToWorldMatrix, offset, new Color(colour.r, colour.g, colour.b, colour.a * alpha));
                }
            }
        }

        private readonly Dictionary<(Sprite, bool), Shape> _shapes = new Dictionary<(Sprite, bool), Shape>();
        private Point[] _points = new Point[4096];
        private ushort[] _triangles = new ushort[12288];
        private int[] _drawn = new int[256];    // the shapes in the triangles, in order
        private int _pointCount, _triangleCount, _drawnCount, _drawnBefore, _firstNew, _roomForPoints, _roomForTriangles;
        private Vector2 _low, _high;
        private readonly Mesh _mesh;
        private readonly Material _material, _wipeMaterial;
        private readonly MeshRenderer _look, _wipe;
        private Matrix4x4 _toLocal;

        public RobotShadowMesh(Transform parent, string sortingLayer, int sortingOrder)
        {
            _mesh = new Mesh { name = "Robot shadows (runtime)", indexFormat = IndexFormat.UInt16 };
            _mesh.MarkDynamic();

            _material = new Material(Graphic.defaultGraphicMaterial) { name = "Robot shadows (runtime)" };
            _material.SetFloat("_Stencil", StencilBit);
            _material.SetFloat("_StencilComp", (float)CompareFunction.NotEqual);
            _material.SetFloat("_StencilOp", (float)StencilOp.Replace);
            _material.SetFloat("_StencilReadMask", StencilBit);
            _material.SetFloat("_StencilWriteMask", StencilBit);
            _material.EnableKeyword("UNITY_UI_ALPHACLIP");   // a clear pixel must not mark the stencil
            _material.SetVector("_TextureSampleAdd", new Vector4(Flatten, Flatten, Flatten, -EdgeCut));

            _wipeMaterial = new Material(Graphic.defaultGraphicMaterial) { name = "Robot shadows wipe (runtime)" };
            _wipeMaterial.SetFloat("_Stencil", StencilBit);
            _wipeMaterial.SetFloat("_StencilComp", (float)CompareFunction.Always);
            _wipeMaterial.SetFloat("_StencilOp", (float)StencilOp.Zero);
            _wipeMaterial.SetFloat("_StencilReadMask", StencilBit);
            _wipeMaterial.SetFloat("_StencilWriteMask", StencilBit);
            _wipeMaterial.SetFloat("_ColorMask", 0f);   // draws nothing
            _wipeMaterial.DisableKeyword("UNITY_UI_ALPHACLIP");   // the whole shape, so no marked pixel is missed

            _look = NewRenderer(parent, "Robot shadows", _material, sortingLayer, sortingOrder);
            // Its own renderer, one order up: that it comes after every shadow is then a sorting rule, not a guess about how
            // Unity orders two materials on one renderer.
            _wipe = NewRenderer(parent, "Robot shadows wipe", _wipeMaterial, sortingLayer, sortingOrder + 1);
        }

        private MeshRenderer NewRenderer(Transform parent, string name, Material material, string sortingLayer, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.sortingLayerName = sortingLayer;
            look.sortingOrder = sortingOrder;
            look.enabled = false;
            return look;
        }

        public void Dispose()
        {
            if (_mesh != null) Object.Destroy(_mesh);
            if (_material != null) Object.Destroy(_material);
            if (_wipeMaterial != null) Object.Destroy(_wipeMaterial);
        }

        public Rig RigOf(GameObject robot)
        {
            var rig = Rig.Of(this, robot);
            // All the parts are in the rig's one texture.
            if (rig.Count > 0 && _material.mainTexture != rig.Look(0).sprite.texture) _material.mainTexture = rig.Look(0).sprite.texture;
            return rig;
        }

        /// <summary>Each frame: Begin, Draw for every robot, End.</summary>
        public void Begin()
        {
            _drawnBefore = _drawnCount;
            _pointCount = _triangleCount = _drawnCount = 0;
            _firstNew = -1;
            _low = new Vector2(float.MaxValue, float.MaxValue); _high = new Vector2(float.MinValue, float.MinValue);
            _toLocal = _look.transform.worldToLocalMatrix;
        }

        public void Draw(Rig rig, Vector2 offset, Color colour)
        {
            // Unity converts a SpriteRenderer's colour to linear light by itself, but not a mesh's.
            var c = QualitySettings.activeColorSpace == ColorSpace.Linear ? colour.linear : colour;
            // The texture's effect on the colour is at most 1 in Flatten; on the alpha, EdgeCut is given back here.
            rig.AddTo(this, offset, new Color(c.r / Flatten, c.g / Flatten, c.b / Flatten, c.a / (1f - EdgeCut)));
        }

        public void End()
        {
            bool any = _pointCount > 0;
            if (_look.enabled != any) _look.enabled = _wipe.enabled = any;
            if (!any) return;
            if (_roomForPoints < _pointCount)
            {
                _roomForPoints = _points.Length;
                _mesh.SetVertexBufferParams(_roomForPoints, PointLayout);
            }
            _mesh.SetVertexBufferData(_points, 0, 0, _pointCount, 0, Quiet);
            if (_roomForTriangles < _triangleCount)
            {
                _roomForTriangles = _triangles.Length;
                _mesh.SetIndexBufferParams(_roomForTriangles, IndexFormat.UInt16);
                _firstNew = 0;
            }
            if (_firstNew >= 0) _mesh.SetIndexBufferData(_triangles, _firstNew, _firstNew, _triangleCount - _firstNew, Quiet);
            var bounds = new Bounds((_low + _high) / 2f, _high - _low);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _triangleCount) { firstVertex = 0, vertexCount = _pointCount, bounds = bounds }, Quiet);
            _mesh.bounds = bounds;
        }

        private void Add(Shape shape, Matrix4x4 pose, Vector2 offset, Color colour)
        {
            int count = shape.Points.Length, first = _pointCount;
            if (count == 0 || first + count > MostPoints) return;
            pose.m03 += offset.x;
            pose.m13 += offset.y;
            pose = _toLocal * pose;
            // The outline is flat, so of the matrix only these six numbers matter.
            float xx = pose.m00, xy = pose.m01, x0 = pose.m03, yx = pose.m10, yy = pose.m11, y0 = pose.m13;
            if (first + count > _points.Length) System.Array.Resize(ref _points, Mathf.Min(MostPoints, Mathf.Max(first + count, _points.Length * 2)));
            var point = new Point { R = Mathf.FloatToHalf(colour.r), G = Mathf.FloatToHalf(colour.g), B = Mathf.FloatToHalf(colour.b), A = Mathf.FloatToHalf(colour.a) };
            for (int i = 0; i < count; i++)
            {
                var p = shape.Points[i];
                float x = xx * p.x + xy * p.y + x0, y = yx * p.x + yy * p.y + y0;
                point.At = new Vector3(x, y, 0f);
                point.U = shape.U[i]; point.V = shape.V[i];
                _points[first + i] = point;
                if (x < _low.x) _low.x = x;
                if (x > _high.x) _high.x = x;
                if (y < _low.y) _low.y = y;
                if (y > _high.y) _high.y = y;
            }
            _pointCount += count;

            // The same shape at the same place in the row as a frame ago, and all before it too: its triangles are there already.
            int at = _drawnCount++;
            if (at == _drawn.Length) System.Array.Resize(ref _drawn, at * 2);
            if (_firstNew >= 0 || at >= _drawnBefore || _drawn[at] != shape.Id)
            {
                if (_firstNew < 0) _firstNew = _triangleCount;
                _drawn[at] = shape.Id;
                int need = _triangleCount + shape.Triangles.Length;
                if (need > _triangles.Length) System.Array.Resize(ref _triangles, Mathf.Max(need, _triangles.Length * 2));
                for (int i = 0; i < shape.Triangles.Length; i++) _triangles[_triangleCount + i] = (ushort)(first + shape.Triangles[i]);
            }
            _triangleCount += shape.Triangles.Length;
        }

        // Read once per sprite: Unity copies these arrays on every call.
        private Shape ShapeOf(Sprite sprite, bool skinned)
        {
            if (_shapes.TryGetValue((sprite, skinned), out var shape)) return shape;
            var flat = sprite.vertices;
            var uv = sprite.uv;
            shape = new Shape { Id = _shapes.Count + 1, Points = new Vector2[flat.Length], U = new ushort[flat.Length], V = new ushort[flat.Length], Triangles = sprite.triangles, Bone = -1 };
            var toBone = Matrix4x4.identity;
            var binds = sprite.GetBindPoses();
            if (skinned && flat.Length > 0 && binds.Length > 0 && sprite.HasVertexAttribute(VertexAttribute.BlendWeight))
            {
                int bone = sprite.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight)[0].boneIndex0;
                if (bone >= 0 && bone < binds.Length) { shape.Bone = bone; toBone = binds[bone]; }
            }
            for (int i = 0; i < flat.Length; i++)
            {
                shape.Points[i] = toBone.MultiplyPoint3x4(flat[i]);
                shape.U[i] = (ushort)Mathf.RoundToInt(Mathf.Clamp01(uv[i].x) * 65535f);
                shape.V[i] = (ushort)Mathf.RoundToInt(Mathf.Clamp01(uv[i].y) * 65535f);
            }
            _shapes[(sprite, skinned)] = shape;
            return shape;
        }
    }
}
