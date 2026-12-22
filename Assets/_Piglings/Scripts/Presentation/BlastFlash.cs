using Piglings.Definitions;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Piglings.Presentation
{
    /// <summary>
    /// The bomb's impact frame (#98, Yam: a freeze frame with a change of light): the wall goes dark behind the robots and a
    /// light bursts from the bomb. Then the light spreads and both fade. Plain class owned by a view, like FxSprites.
    ///
    /// Runs on game time on purpose: the bomb's freeze stops it on its first, strongest frame, and the slow return
    /// to speed plays the spread slowly. The settings are the bomb's own (BombEffect ▸ Look).
    /// Visual only: a sprite and a 2D light, made on the first blast; nothing reads them.
    /// </summary>
    public sealed class BlastFlash
    {
        private readonly Transform _parent;
        private SpriteRenderer _dark;
        private Light2D _light;
        private Texture2D _texture;
        private Sprite _sprite;
        private BombEffect _bomb;
        private float _radius, _age = -1f;

        public BlastFlash(Transform parent) { _parent = parent; }

        /// <param name="darkOrder">Sorting order of the dark layer: above the wall and its pegs, below the robots and the blast.</param>
        public void Play(BombEffect bomb, Vector3 at, float blastRadius, int sortingLayerId, int darkOrder)
        {
            if (!(bomb.flashSeconds > 0f)) return;
            if (_dark == null) Create();
            _bomb = bomb; _radius = blastRadius; _age = 0f;
            _dark.transform.position = at;
            _dark.sortingLayerID = sortingLayerId;
            _dark.sortingOrder = darkOrder;
            _light.transform.position = at;
            _light.color = bomb.lightColour;
            _dark.enabled = _light.enabled = true;
            Apply(0f);
        }

        public void Update(float deltaTime)
        {
            if (_age < 0f) return;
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
    }
}
