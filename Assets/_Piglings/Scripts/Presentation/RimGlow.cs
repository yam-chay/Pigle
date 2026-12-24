using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace Piglings.Presentation
{
    /// <summary>
    /// Makes a glow sprite from what a thing looks like right now (#107): draws its sprites as one silhouette into a small
    /// texture, then RimGlowShape gives it an even rim. One silhouette for the whole thing, not one per part: parts of a rig
    /// overlap, and overlapping half-transparent rims would add up to bright blobs at every joint.
    ///
    /// At play, not baked into a file by the editor step: the rug's stones only exist at play (and their number changes with the
    /// save), the pig is posed by its Animator, and a file would go stale whenever the art changes.
    /// Plain class owned by a view (like FxSprites). The sprites it makes belong to the caller: Release them.
    /// </summary>
    public sealed class RimGlow
    {
        private readonly Material _material;   // plain alpha, no lights: only the silhouette matters
        private readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>();
        private readonly List<Vector3[]> _points = new List<Vector3[]>();

        public RimGlow(Shader silhouetteShader)
        {
            if (silhouetteShader != null) _material = new Material(silhouetteShader) { hideFlags = HideFlags.HideAndDontSave };
        }

        /// <summary>
        /// The glow of everything drawn under <paramref name="root"/>, in its pose now. The sprite's pivot is root's position, and
        /// <paramref name="scale"/> is root's size now × its size at rest (a hover pop), taken out — so the caller puts the sprite at
        /// root's position, at that same scale, and it fits through every lift and pop. Null = nothing drawn.
        /// </summary>
        /// <param name="solid">World units from the outline to where the fade starts (negative = inside it).</param>
        /// <param name="reach">World units from the outline to where the glow is gone.</param>
        public Sprite Make(Transform root, float scale, float solid, float reach, float pixelsPerUnit)
        {
            if (_material == null || root == null || scale <= 0f) return null;
            _parts.Clear(); _points.Clear();
            root.GetComponentsInChildren(false, _parts);
            _parts.RemoveAll(p => !p.enabled || p.sprite == null || p.color.a <= 0f);

            // Every part's corners, relative to the root, at rest size.
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (var part in _parts)
            {
                var points = WorldPoints(part);
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = (points[i] - root.position) / scale;
                    min = Vector2.Min(min, points[i]);
                    max = Vector2.Max(max, points[i]);
                }
                _points.Add(points);
            }
            if (_parts.Count == 0 || max.x <= min.x || max.y <= min.y) return null;

            var margin = Vector2.one * (Mathf.Max(0f, reach) + 2f / pixelsPerUnit);
            min -= margin; max += margin;
            // Whole pixels, and never a texture out of proportion to what it is.
            int w = Mathf.Clamp(Mathf.CeilToInt((max.x - min.x) * pixelsPerUnit), 4, 1024);
            int h = Mathf.Clamp(Mathf.CeilToInt((max.y - min.y) * pixelsPerUnit), 4, 1024);
            max = min + new Vector2(w, h) / pixelsPerUnit;

            var texture = Draw(min, max, w, h);
            var pixels = texture.GetPixels32();
            var silhouette = new byte[pixels.Length];
            for (int i = 0; i < pixels.Length; i++) silhouette[i] = pixels[i].a;
            var glow = RimGlowShape.Glow(silhouette, w, h, solid * pixelsPerUnit, reach * pixelsPerUnit);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, glow[i]);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);   // done reading it: only the GPU keeps a copy

            var pivot = new Vector2(-min.x / (max.x - min.x), -min.y / (max.y - min.y));
            return Sprite.Create(texture, new Rect(0f, 0f, w, h), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        public static void Release(Sprite glow)
        {
            if (glow == null) return;
            Object.Destroy(glow.texture);
            Object.Destroy(glow);
        }

        public void Dispose()
        {
            if (_material != null) Object.Destroy(_material);
        }

        private Texture2D Draw(Vector2 min, Vector2 max, int w, int h)
        {
            var target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var before = RenderTexture.active;
            RenderTexture.active = target;
            GL.PushMatrix();
            GL.LoadPixelMatrix(min.x, max.x, min.y, max.y);   // the picture's corners, in the parts' own units
            GL.Clear(true, true, Color.clear);
            for (int p = 0; p < _parts.Count; p++)
            {
                var sprite = _parts[p].sprite;
                var points = _points[p];
                var uv = sprite.uv;
                var triangles = sprite.triangles;
                _material.mainTexture = sprite.texture;
                if (!_material.SetPass(0)) continue;
                GL.Begin(GL.TRIANGLES);
                GL.Color(Color.white);
                foreach (var corner in triangles)
                {
                    GL.TexCoord2(uv[corner].x, uv[corner].y);
                    GL.Vertex3(points[corner].x, points[corner].y, 0f);
                }
                GL.End();
            }
            GL.PopMatrix();
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            return texture;
        }

        // Where a part's corners are in the world. The pig's parts are skinned (SpriteSkin): the Animator moves the BONES and the
        // renderer stays put, so its corners have to go through the bones, the same sum the skinning does.
        private static Vector3[] WorldPoints(SpriteRenderer part)
        {
            var sprite = part.sprite;
            var corners = sprite.vertices;
            var points = new Vector3[corners.Length];
            if (part.TryGetComponent(out SpriteSkin skin) && skin.enabled && sprite.HasVertexAttribute(VertexAttribute.BlendWeight))
            {
                var bones = skin.boneTransforms;
                var bind = sprite.GetBindPoses();
                var weights = sprite.GetVertexAttribute<BoneWeight>(VertexAttribute.BlendWeight);
                if (bones != null && bones.Length > 0 && bones.Length == bind.Length && System.Array.TrueForAll(bones, b => b != null)
                    && weights.Length == corners.Length)
                {
                    var toWorld = new Matrix4x4[bones.Length];
                    for (int b = 0; b < bones.Length; b++) toWorld[b] = bones[b].localToWorldMatrix * bind[b];
                    for (int i = 0; i < corners.Length; i++)
                    {
                        var w = weights[i];
                        Vector3 c = corners[i];
                        points[i] = toWorld[w.boneIndex0].MultiplyPoint3x4(c) * w.weight0 + toWorld[w.boneIndex1].MultiplyPoint3x4(c) * w.weight1
                                  + toWorld[w.boneIndex2].MultiplyPoint3x4(c) * w.weight2 + toWorld[w.boneIndex3].MultiplyPoint3x4(c) * w.weight3;
                    }
                    return points;
                }
            }
            var matrix = part.transform.localToWorldMatrix;
            for (int i = 0; i < corners.Length; i++)
                points[i] = matrix.MultiplyPoint3x4(new Vector3(part.flipX ? -corners[i].x : corners[i].x, part.flipY ? -corners[i].y : corners[i].y, 0f));
            return points;
        }
    }
}
