using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Simulation
{
    /// <summary>
    /// After the night, what it earned lands on the roof (#148): the pile fills up to the stones the night started with, tonight's new ones drop on
    /// it, and each peg type that grew gets its new pegs on the shelf. What wasn't enough for a new one yet is a ghost on the next place: that is the
    /// progress. After a dawn the camera is there for it (NightFlow ▸ RoofNews); after a loss it happens in the night's own picture.
    /// Everything is from the post-run's report, already banked. A touch that skips the end puts it all there at once.
    /// Simulation, because the pile and the shelf hold the real things; RoofNewsView adds the words, the sparkles and the ghosts.
    /// </summary>
    public sealed class RoofNews : MonoBehaviour
    {
        /// <summary>Something not finished yet: where its next one goes, and how far it was and is (0..1).</summary>
        public readonly struct Ghost
        {
            public readonly Vector2 At;
            public readonly SpriteRenderer Like;     // it looks like this one
            public readonly float Before, After;
            public Ghost(Vector2 at, SpriteRenderer like, float before, float after) { At = at; Like = like; Before = before; After = after; }
        }

        [SerializeField] private NightSession session;
        [SerializeField] private NightFlow flow;
        [SerializeField] private StonePile pile;
        [SerializeField] private PegShelf shelf;

        [Header("When (seconds from the camera's start, or from a loss's result)")]
        [SerializeField, Min(0f)] private float fillAt = 0.4f;
        [SerializeField, Min(0f)] private float stonesAt = 1.1f;
        [SerializeField, Min(0f)] private float pegsAt = 1.7f;
        [Tooltip("Between one new stone (or peg type) and the next.")]
        [SerializeField, Min(0f)] private float apart = 0.18f;

        private readonly List<Ghost> _ghosts = new List<Ghost>();
        private int _step, _stonesLeft, _peg;
        private float _next;

        /// <summary>New stones, or new pegs of a type, just dropped here (world; how many; true = stones).</summary>
        public event System.Action<Vector2, int, bool> Landed;
        /// <summary>What's on its way to the next one. Filled once everything has landed.</summary>
        public IReadOnlyList<Ghost> Ghosts => _ghosts;
        /// <summary>Seconds since the ghosts came; below 0 = not yet.</summary>
        public float GhostSeconds => _step < 4 ? -1f : Time.time - _next;

        private void Update()
        {
            if (flow == null || session == null || pile == null || shelf == null || flow.Report == null || _step >= 4) return;
            bool now = flow.State == FlowState.RoofNews || (flow.State == FlowState.PostRun && flow.Lost);
            // It was skipped, or the player is already on the way: everything is there at once.
            if (!now) { if (flow.State == FlowState.Home || flow.State == FlowState.Summary || flow.State == FlowState.Descending) while (_step < 4) Step(true); return; }
            while (_step < 4 && flow.StateSeconds >= _next + (_step == 0 ? fillAt : 0f)) if (!Step(false)) break;
        }

        // One step; false = wait for its time.
        private bool Step(bool atOnce)
        {
            var stone = flow.Report.Stone;
            switch (_step)
            {
                case 0:
                    if (stone != null) pile.ShowForNextNight(stone.Before.Stones);
                    foreach (var peg in flow.Report.Pegs) if (!peg.UnlockedTonight) shelf.ShowForNextNight(peg.PegId, peg.CopiesBefore, out _);
                    _stonesLeft = stone != null ? Mathf.Max(0, stone.After.Stones - stone.Before.Stones) : 0;
                    _next = stonesAt;
                    _step = 1;
                    return atOnce;
                case 1:
                    if (_stonesLeft > 0)
                    {
                        Vector2 at = pile.NextPlace;
                        int all = stone.After.Stones - stone.Before.Stones;
                        pile.ShowForNextNight(stone.After.Stones - --_stonesLeft);
                        if (!atOnce && _stonesLeft == 0) Landed?.Invoke(at, all, true);
                        _next += apart;
                        return atOnce;
                    }
                    _next = Mathf.Max(_next, stone != null && stone.After.Stones > stone.Before.Stones ? pegsAt : stonesAt);
                    _step = 2;
                    return atOnce;
                case 2:
                    // The next type that grew.
                    for (; _peg < flow.Report.Pegs.Count; _peg++)
                    {
                        var peg = flow.Report.Pegs[_peg];
                        if (peg.UnlockedTonight || peg.CopiesAfter <= peg.CopiesBefore) continue;
                        if (!shelf.ShowForNextNight(peg.PegId, peg.CopiesBefore, out var place)) continue;
                        shelf.ShowForNextNight(peg.PegId, peg.CopiesAfter, out _);
                        if (!atOnce) Landed?.Invoke(place, peg.CopiesAfter - peg.CopiesBefore, false);
                        _peg++;
                        _next += apart * 2f;
                        return atOnce;
                    }
                    _step = 3;
                    return atOnce;
                default:
                    FindGhosts();
                    _step = 4;
                    _next = Time.time;     // from here on it's when the ghosts came
                    return true;
            }
        }

        private void FindGhosts()
        {
            var stone = flow.Report.Stone;
            if (stone != null && !stone.Bar.Ready && stone.Bar.Gain > 0f && !stone.After.AtCap && pile.Stones.Count > 0 && pile.Stones[0] != null)
                _ghosts.Add(new Ghost(pile.NextPlace, pile.Stones[0].Look, stone.Bar.Before, stone.Bar.After));
            foreach (var peg in flow.Report.Pegs)
            {
                if (peg.UnlockedTonight || peg.Bar.Ready || peg.Bar.Gain <= 0f || !shelf.ShowForNextNight(peg.PegId, peg.CopiesAfter, out var place)) continue;
                foreach (var like in shelf.ShelfPegs)
                    if (like.name == $"Peg {peg.PegId}") { _ghosts.Add(new Ghost(place, like, peg.Bar.Before, peg.Bar.After)); break; }
            }
        }
    }
}
