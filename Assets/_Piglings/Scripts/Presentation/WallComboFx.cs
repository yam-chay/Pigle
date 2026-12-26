using System.Collections.Generic;
using Piglings.Definitions;
using Piglings.Events;
using Piglings.Simulation;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// How a wall's answer to its peg looks (#149): a burning floor glows warm and small flames run along it from the bomb;
    /// wood and brick puff a little dust where the pieces come out (the pieces draw themselves, WallPiece). The glow rises and
    /// fades: no flash. Plain class owned by PegBoardView, so nothing to wire; its values are on the wall's asset (WallCombo).
    /// </summary>
    public sealed class WallComboFx
    {
        private struct Flame { public float At; public Vector3 Place; public WallCombo Combo; }
        private struct Glow { public SpriteRenderer Look; public WallCombo Combo; public float Age; }

        private readonly NightSession _session;
        private readonly PegBoard _board;
        private readonly FxSprites _fx;
        private readonly Transform _parent;
        private readonly Material _material;
        private readonly List<Flame> _flames = new List<Flame>();
        private readonly List<Glow> _glows = new List<Glow>();
        private float _time;

        public WallComboFx(NightSession session, PegBoard board, FxSprites fx, Transform parent, Material material)
        {
            _session = session; _board = board; _fx = fx; _parent = parent; _material = material;
            session.Bus.Subscribe<WallReacted>(OnReacted);
        }

        public void Dispose() => _session.Bus.Unsubscribe<WallReacted>(OnReacted);

        private void OnReacted(WallReacted e)
        {
            if (e.Socket < 0 || e.Socket >= _board.SocketCount) return;
            var hold = _board.HoldAt(e.Socket);
            if (hold.Wall == null) return;
            var combo = hold.Wall.Combo;
            var at = hold.transform.position;
            if (e.Reaction == WallReaction.Burn) Burn(hold.Floor, combo, at);
            else
                for (int i = 0; i < combo.sparks; i++)
                    Spark(combo, at, Random.insideUnitCircle * 0.3f);
        }

        private void Burn(int floor, WallCombo combo, Vector3 bomb)
        {
            var tower = _session.Tower;
            var slice = tower != null ? tower.SliceLook(floor) : null;
            if (slice == null) return;

            float width = tower.Width.Wall - 0.3f, reach = combo.burnReach * tower.Width.Wall;
            for (int i = 0; i < combo.sparks; i++)
            {
                float x = tower.CentreX + width * ((i + 0.5f) / combo.sparks - 0.5f), away = Mathf.Abs(x - bomb.x);
                if (away > reach) continue;
                // Two rows, so the fire covers the floor and not one line of it.
                float y = tower.SliceBottom(floor) + tower.SliceHeight * (i % 2 == 0 ? 0.25f : 0.6f);
                _flames.Add(new Flame { At = _time + combo.spreadSeconds * away / Mathf.Max(0.01f, width), Place = new Vector3(x, y, bomb.z), Combo = combo });
            }

            if (combo.glow <= 0f) return;
            var look = new GameObject("Floor glow").AddComponent<SpriteRenderer>();
            look.transform.SetParent(_parent, worldPositionStays: false);
            look.transform.SetPositionAndRotation(slice.transform.position, slice.transform.rotation);
            look.sprite = slice.sprite;
            if (_material != null) look.sharedMaterial = _material;
            look.sortingLayerID = slice.sortingLayerID;
            look.sortingOrder = slice.sortingOrder + 2;   // over the wall and its shadows, under the holds and the wolfbots
            look.color = Color.clear;
            _glows.Add(new Glow { Look = look, Combo = combo });
        }

        public void Update(float deltaTime)
        {
            _time += deltaTime;
            for (int i = _flames.Count - 1; i >= 0; i--)
            {
                if (_flames[i].At > _time) continue;
                Spark(_flames[i].Combo, _flames[i].Place, default);
                _flames.RemoveAt(i);
            }
            for (int i = _glows.Count - 1; i >= 0; i--)
            {
                var glow = _glows[i];
                glow.Age += deltaTime;
                float t = glow.Age / Mathf.Max(0.1f, glow.Combo.glowSeconds);
                if (t >= 1f || glow.Look == null)
                {
                    if (glow.Look != null) Object.Destroy(glow.Look.gameObject);
                    _glows.RemoveAt(i);
                    continue;
                }
                // Up over the first quarter, then slowly down.
                float strength = t < 0.25f ? Mathf.SmoothStep(0f, 1f, t / 0.25f) : Mathf.SmoothStep(1f, 0f, (t - 0.25f) / 0.75f);
                var colour = glow.Combo.sparkColour;
                colour.a = glow.Combo.glow * strength;
                glow.Look.color = colour;
                _glows[i] = glow;
            }
        }

        private void Spark(WallCombo combo, Vector3 at, Vector2 drift) =>
            _fx.Spawn(combo.spark, at, combo.sparkColour, combo.sparkMotion, SortingLayer.NameToID("Pig"), 49, drift);   // behind the wolfbots (50)
    }
}
