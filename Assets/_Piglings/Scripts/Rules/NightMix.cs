using System;
using System.Collections.Generic;

namespace Piglings.Rules
{
    /// <summary>
    /// Which kind of wolfbot comes next tonight (#163, Yam: one kind leads, about 80%, and 2 or 3 random guests share the rest).
    ///
    /// Drawn like cards from a shuffled pack, not rolled one by one: a pack has one card for each guest and enough of the lead for its
    /// share (two guests = 8 + 1 + 1). So every pack holds the whole mix: the lead can never go missing, and no guest can either. The
    /// first wolfbot of the night is always the lead, so the night says at once what it is.
    /// The guests are chosen when the night starts, from the kinds met so far. The same seed gives the same night (CoreCheck).
    ///
    /// Who the player invited (the wolf's tree, #164) is a guest for certain, in the place of a random one, with a share of his own: about
    /// invitedShare of the pack, taken from the lead's cards, who keeps at least half. Nobody invited = the very same night as before.
    /// </summary>
    public sealed class NightMix
    {
        private readonly Random _random;
        private readonly List<string> _guests = new List<string>();   // the invited ones first
        private readonly List<string> _pack = new List<string>();
        private readonly List<string> _ahead = new List<string>();   // dealt already because somebody looked, in the order they come
        private int _next;

        public string Lead { get; }
        public IReadOnlyList<string> Guests => _guests;

        /// <param name="lead">The id of the kind that leads.</param>
        /// <param name="kinds">The kinds that may be guests. The lead and doubles are skipped.</param>
        /// <param name="leadShare">The lead's part of the swarm, 0.5 to 1. The guests share the rest evenly.</param>
        /// <param name="fewest">Fewer kinds than this to choose from = all of them come.</param>
        /// <param name="invited">Kinds that come for certain (ids). They needn't be among the kinds; the lead and doubles are skipped.</param>
        /// <param name="invitedShare">Each invited kind's part of the swarm.</param>
        public NightMix(string lead, IEnumerable<string> kinds, float leadShare, int fewest, int most, int seed,
                        IReadOnlyList<string> invited = null, float invitedShare = 0.2f)
        {
            Lead = lead;
            _random = new Random(seed);
            var open = new List<string>();
            if (kinds != null)
                foreach (var kind in kinds)
                    if (!string.IsNullOrEmpty(kind) && kind != lead && !open.Contains(kind)) open.Add(kind);
            Shuffle(open);
            fewest = Math.Max(0, fewest);
            int wanted = _random.Next(fewest, Math.Max(fewest, most) + 1);
            leadShare = Math.Max(0.5f, Math.Min(1f, leadShare));
            // 1 = no guests. Just under it would need a pack too big to ever finish in a night, so it counts as 1.
            // The lots are drawn first and as always, so an invitation changes who comes and nothing else about the night.
            if (invited != null)
                foreach (var kind in invited)
                    if (!string.IsNullOrEmpty(kind) && kind != lead && !_guests.Contains(kind)) _guests.Add(kind);
            int came = _guests.Count;
            if (leadShare < 0.99f) for (int i = 0; i < open.Count && _guests.Count < wanted; i++) if (!_guests.Contains(open[i])) _guests.Add(open[i]);
            LeadCards = _guests.Count == 0 ? 1 : leadShare >= 0.99f ? 9 : Math.Max(1, (int)Math.Round(_guests.Count * leadShare / (1f - leadShare)));
            foreach (var guest in _guests) _guestCards.Add(guest);
            if (came == 0) return;
            int pack = LeadCards + _guests.Count;
            int more = Math.Max(1, (int)Math.Round(pack * Math.Max(0f, Math.Min(0.5f, invitedShare)))) - 1;   // on top of the one card each has
            for (int i = 0; i < came; i++) for (int k = 0; k < more; k++) _guestCards.Add(_guests[i]);
            LeadCards = Math.Max(pack - _guestCards.Count, _guestCards.Count);
        }

        private readonly List<string> _guestCards = new List<string>();
        /// <summary>How many of each pack are the lead's; the rest are one card for each guest, and more for an invited one.</summary>
        public int LeadCards { get; }

        /// <summary>The next wolfbot's kind (its id).</summary>
        public string Next()
        {
            if (_ahead.Count == 0) return Draw();
            string kind = _ahead[0];
            _ahead.RemoveAt(0);
            return kind;
        }

        /// <summary>
        /// A look at who comes, without taking him: 0 = the very next (#170: they walk down the hill first). It only deals sooner, from the same
        /// pack in the same order, so looking never changes who comes.
        /// </summary>
        public string Peek(int ahead)
        {
            while (_ahead.Count <= ahead) _ahead.Add(Draw());
            return _ahead[ahead];
        }

        private string Draw()
        {
            if (_guests.Count == 0) return Lead;
            if (_next >= _pack.Count) Deal();
            return _pack[_next++];
        }

        private void Deal()
        {
            bool first = _pack.Count == 0;
            _pack.Clear();
            _pack.AddRange(_guestCards);
            for (int i = 0; i < LeadCards; i++) _pack.Add(Lead);
            Shuffle(_pack);
            if (first)
            {
                int at = _pack.IndexOf(Lead);
                _pack[at] = _pack[0];
                _pack[0] = Lead;
            }
            _next = 0;
        }

        private void Shuffle(List<string> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
