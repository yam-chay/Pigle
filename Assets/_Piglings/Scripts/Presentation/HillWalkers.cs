using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Piglings.Presentation
{
    /// <summary>
    /// The renderers of the wolfbots on the path (#170): made once, all from one sheet and one material, so they draw together. WolfbotWalk says who
    /// walks and how each one looks; this only copies it. A plain class owned by WolfHillView; dispose of it with the view.
    /// </summary>
    public sealed class HillWalkers : IDisposable
    {
        private readonly GameObject _go;
        private readonly Sprite[] _sprites = new Sprite[WolfbotWalk.Rows * WolfbotWalk.Steps];
        private readonly SpriteRenderer[] _looks = new SpriteRenderer[WolfbotWalk.Most];

        public HillWalkers(Transform parent, Texture2D sheet, Material material, int order)
        {
            _go = new GameObject("Wolfbots on the path");
            _go.transform.SetParent(parent, worldPositionStays: false);
            // By the sheet's real size: the importer may have made it smaller. One world unit of a sprite is one unit of the wolfbot's drawing.
            float wide = sheet.width / (float)WolfbotWalk.Steps, tall = sheet.height / (float)WolfbotWalk.Rows;
            var feet = new Vector2(0.5f, 1f - WolfbotWalk.FeetUnder / WolfbotWalk.CellTall);
            for (int i = 0; i < _sprites.Length; i++)
            {
                int row = i / WolfbotWalk.Steps, step = i % WolfbotWalk.Steps;
                var rect = new Rect(step * wide, sheet.height - (row + 1) * tall, wide, tall);
                _sprites[i] = Sprite.Create(sheet, rect, feet, wide / WolfbotWalk.CellWide, 0, SpriteMeshType.FullRect);
            }
            for (int i = 0; i < _looks.Length; i++)
            {
                var one = new GameObject("Wolfbot");
                one.transform.SetParent(_go.transform, worldPositionStays: false);
                // The one ahead is nearer to us, so it is in front.
                one.transform.localPosition = new Vector3(0f, 0f, -0.01f * (_looks.Length - i));
                var look = one.AddComponent<SpriteRenderer>();
                if (material != null) look.sharedMaterial = material;
                look.sortingOrder = order;
                look.enabled = false;
                _looks[i] = look;
            }
        }

        public void Show(bool on) { if (_go.activeSelf != on) _go.SetActive(on); }

        public void Hide(int i) { if (_looks[i].enabled) _looks[i].enabled = false; }

        /// <param name="at">Its feet, in the world.</param>
        /// <param name="unit">A point of the picture, in the world.</param>
        public void Draw(int i, in WolfbotWalk.Look pose, int row, Vector2 at, float unit, Color light)
        {
            var look = _looks[i];
            var sprite = _sprites[row * WolfbotWalk.Steps + pose.Step];
            if (look.sprite != sprite) look.sprite = sprite;
            if (!look.enabled) look.enabled = true;
            if (look.flipX != pose.Uphill) look.flipX = pose.Uphill;
            float size = pose.Size * unit;
            var place = look.transform;
            place.SetPositionAndRotation(new Vector3(at.x, at.y, place.position.z), Quaternion.Euler(0f, 0f, pose.Degrees));
            place.localScale = new Vector3(size, size, 1f);
            light.a *= pose.Alpha;
            look.color = light;
        }

        public void Dispose()
        {
            foreach (var sprite in _sprites) if (sprite != null) Object.Destroy(sprite);
            if (_go != null) Object.Destroy(_go);
        }
    }
}
