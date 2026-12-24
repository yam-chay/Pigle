using System;
using Piglings.Definitions;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Piglings.Presentation
{
    /// <summary>
    /// The bomb's impact frame (#98, Yam: a freeze frame with a change of light): the wall goes dark behind the robots and a
    /// light bursts from the bomb. Then the light spreads and both fade. Plain class owned by a view, like FxSprites.
    ///
    /// First comes the mark: one white star with a dark outline over everything, on a darker wall. It slams in and starts with
    /// its colours swapped, as in a hand-drawn impact frame. The blast itself (its star and ring) waits until the mark is
    /// gone: all at once, with the score popups, the eye couldn't find the bomb.
    ///
    /// Runs on game time on purpose: the bomb's freeze stops it on its first, strongest frame, and the slow return
    /// to speed plays the spread slowly. The settings are the bomb's own (BombEffect ▸ Look).
    /// Visual only: a sprite and a 2D light, made on the first blast; nothing reads them.
    /// </summary>
    public sealed class BlastFlash
    {
        private readonly Transform _parent;
        private readonly Material _material;
        private SpriteRenderer _dark, _mark, _outline, _back;
        private Light2D _light;
        private Texture2D _texture;
        private Sprite _sprite;
        private BombEffect _bomb;
        private float _radius, _age = -1f;
        private float _markLeft;      // game seconds the mark still shows; > 0 = showing, the blast waits
        private float _markAge;       // real seconds: the mark moves while the freeze holds the game
        private int _startFrame;
        private Action _blast;

        /// <param name="material">The mark's material, or null for the default sprite one. Unlit, like the other effects
        /// (FxSprites): at night (#92) a lit white star would come out dark. The dark layer stays as it is: black either way.</param>
        public BlastFlash(Transform parent, Material material = null) { _parent = parent; _material = material; }

        /// <param name="darkOrder">Sorting order of the dark layer: above the wall and its pegs, below the robots and the blast.</param>
        /// <param name="blast">Shows the blast itself. Called when the mark is gone; at once if there is no mark.</param>
        public void Play(BombEffect bomb, Vector3 at, float blastRadius, int sortingLayerId, int darkOrder, Action blast)
        {
            EndMark();   // another bomb during this one's mark: its blast must not get lost
            if (!(bomb.flashSeconds > 0f)) { blast(); return; }
            if (_dark == null) Create();
            _bomb = bomb; _radius = blastRadius; _age = 0f;
            _dark.transform.position = at;
            _dark.sortingLayerID = sortingLayerId;
            _dark.sortingOrder = darkOrder;
            _light.transform.position = at;
            _light.color = bomb.lightColour;
            _dark.enabled = _light.enabled = true;
            Apply(0f);
            _startFrame = Time.frameCount;
            _blast = blast;
            if (bomb.markSeconds > 0f && bomb.star != null) ShowMark(at);
            else EndMark();
        }

        private void ShowMark(Vector3 at)
        {
            _markLeft = _bomb.markSeconds;
            _markAge = 0f;
            var layers = SortingLayer.layers;
            int top = layers[layers.Length - 1].id;   // over the robots and the score popups too
            Set(_back, 32000);
            Set(_outline, 32001);
            Set(_mark, 32002);
            _back.color = _bomb.colour;
            // Half a point round, so the back star's points show between the front one's.
            _back.transform.rotation = Quaternion.Euler(0f, 0f, 22.5f);
            ApplyMark();
            _dark.color = new Color(0f, 0f, 0f, _bomb.markDarkness);

            void Set(SpriteRenderer r, int order)
            {
                r.sprite = _bomb.star;
                r.transform.position = at;
                r.sortingLayerID = top;
                r.sortingOrder = order;
                r.enabled = true;
            }
        }

        private void ApplyMark()
        {
            float t = _bomb.markSlamSeconds > 0f ? Mathf.Clamp01(_markAge / _bomb.markSlamSeconds) : 1f;
            float scale = 2f * _radius * _bomb.markSize / _bomb.star.bounds.size.x * Mathf.Lerp(_bomb.markSlamScale, 1f, t);
            _mark.transform.localScale = Vector3.one * scale;
            _outline.transform.localScale = Vector3.one * (scale * _bomb.markOutlineSize);
            _back.transform.localScale = Vector3.one * (scale * _bomb.markBackSize);
            bool swapped = _markAge < _bomb.markSwapSeconds;
            _mark.color = swapped ? _bomb.markOutline : _bomb.markColour;
            _outline.color = swapped ? _bomb.markColour : _bomb.markOutline;
        }

        private void EndMark()
        {
            _markLeft = 0f;
            if (_mark != null) _mark.enabled = _outline.enabled = _back.enabled = false;
            var blast = _blast;
            _blast = null;
            blast?.Invoke();
        }

        public void Update(float deltaTime)
        {
            if (_age < 0f) return;
            // The blast comes in a physics step, before this frame's Update and before the freeze is in force: this frame's
            // time passed before the blast, and counting it would skip the mark.
            if (Time.frameCount == _startFrame) return;
            if (_markLeft > 0f)
            {
                _markLeft -= deltaTime;
                _markAge += Time.unscaledDeltaTime;
                if (_markLeft <= 0f) EndMark();
                else ApplyMark();
                return;
            }
            _age += deltaTime;
            float t = Mathf.Clamp01(_age / _bomb.flashSeconds);
            Apply(t);
            if (t < 1f) return;
            _age = -1f;
            _dark.enabled = _light.enabled = false;
        }

        /// <summary>The texture and sprite are made here, so they must be freed here (the objects go with their parent).</summary>
        public void Dispose()
        {
            if (_sprite != null) Object.Destroy(_sprite);
            if (_texture != null) Object.Destroy(_texture);
        }

        private void Apply(float t)
        {
            float left = (1f - t) * (1f - t);
            _dark.color = new Color(0f, 0f, 0f, _bomb.darkness * left);
            _light.intensity = _bomb.lightIntensity * left;
            _light.pointLightOuterRadius = _radius * Mathf.Lerp(_bomb.lightStartRadius, _bomb.lightEndRadius, 1f - left);
        }

        private void Create()
        {
            _texture = new Texture2D(1, 1);
            _texture.SetPixel(0, 0, Color.white);
            _texture.Apply();
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            _dark = new GameObject("Blast dark").AddComponent<SpriteRenderer>();
            _dark.transform.SetParent(_parent, worldPositionStays: false);
            _dark.transform.localScale = new Vector3(60f, 60f, 1f);   // past the camera's edges, wherever the bomb is
            _dark.sprite = _sprite;

            _back = Star("Blast mark back");
            _outline = Star("Blast mark outline");
            _mark = Star("Blast mark");

            _light = new GameObject("Blast light").AddComponent<Light2D>();
            _light.transform.SetParent(_parent, worldPositionStays: false);
            _light.lightType = Light2D.LightType.Point;
            _light.pointLightInnerRadius = 0f;
            // Set by hand: a light added in code only gets its layers by itself inside the editor.
            var layers = SortingLayer.layers;
            var ids = new int[layers.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = layers[i].id;
            _light.targetSortingLayers = ids;
        }

        private SpriteRenderer Star(string name)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(_parent, worldPositionStays: false);
            if (_material != null) r.sharedMaterial = _material;
            r.enabled = false;
            return r;
        }
    }
}
