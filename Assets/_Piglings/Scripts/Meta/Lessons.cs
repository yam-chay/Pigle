using System;
using System.Collections.Generic;

namespace Piglings.Meta
{
    /// <summary>
    /// The onboarding's lessons (#190): each one shows once, one at a time, and ends when the player does the thing. Which are behind him is in the save
    /// ("learned", beside Ways'), so the ids are never renamed. The TIPS sign has no say here: a lesson isn't a tip.
    /// What he can be taught right now is the scene's business (LessonGuide); which of those comes first, and what an old save already did, is here.
    /// </summary>
    public static class Lessons
    {
        // The barn and the sky.
        public const string PullCord = "pullCord";
        // Night 1.
        public const string Throw = "throw", Points = "points", Steals = "steals";
        // Dawn 1: to the oak, hang, and it can come back.
        public const string ToOak = "toOak", HangApple = "hangApple", TakeBack = "takeBack";
        // Night 2, and the wolf's tree at its dawn.
        public const string ThrowPeg = "throwPeg", SamePeg = "samePeg", ToWolfTree = "toWolfTree";
        // Night 3, and straw and Bomb at its dawn.
        public const string Jumper = "jumper", PlaceFloor = "placeFloor", HangPeg = "hangPeg";
        // Night 4, and the first time there are more peg types than places.
        public const string BombOnStraw = "bombOnStraw", SwapPeg = "swapPeg";

        /// <summary>Every lesson, the more pressing first: when two could show, the earlier one does.</summary>
        public static readonly IReadOnlyList<string> All = new[]
        {
            Throw, Steals, Points, Jumper, ThrowPeg, SamePeg, BombOnStraw,
            HangApple, TakeBack, ToOak, ToWolfTree, PlaceFloor, HangPeg, SwapPeg, PullCord, Ways.HoldMoon,
        };

        // Ids the deeds of an old save are read by. They are in the saves, so they never change.
        private const string JumperId = "wolfbot_jumper", BombId = "peg_bomb";

        /// <summary>It is behind him: done, or a save from before the lessons shows that he did it.</summary>
        public static bool Knows(PlayerProfile profile, string lesson) => profile.Learned.Contains(lesson);

        /// <summary>The lesson to show now: the first of All that <paramref name="fits"/> this moment and isn't behind him. Null = none.</summary>
        /// <param name="showing">The one that shows already. It stays while it fits, so two never take turns.</param>
        public static string Next(PlayerProfile profile, string showing, Func<string, bool> fits)
        {
            if (showing != null && !Ways.Knows(profile, showing) && fits(showing)) return showing;
            for (int i = 0; i < All.Count; i++) if (!Ways.Knows(profile, All[i]) && fits(All[i])) return All[i];      // every frame: no enumerator
            return null;
        }

        /// <summary>
        /// A save's start on the onboarding, once: false = it had it already. A save with something in it keeps what the old order had given it
        /// (CampaignPlan.KeepFromBefore) and isn't taught what it did. Call it before anything is derived from the save.
        /// </summary>
        /// <param name="mostOnShelf">Campaign ▸ Peg Types On Shelf.</param>
        public static bool Begin(PlayerProfile profile, CampaignPlan plan, int mostOnShelf)
        {
            if (profile.LessonsBegun) return false;
            profile.LessonsBegun = true;
            if (!profile.HasProgress) return true;
            plan?.KeepFromBefore(profile, mostOnShelf);
            FromDeeds(profile, plan);
            return true;
        }

        /// <summary>Everything once more, from the first lesson. The save keeps all that was won; only what was learned is forgotten.</summary>
        public static void Again(PlayerProfile profile)
        {
            profile.LessonsBegun = profile.LessonsAgain = true;
            foreach (var lesson in All) profile.Learned.Remove(lesson);
        }

        /// <summary>Marks what this save's own numbers show he did.</summary>
        public static void FromDeeds(PlayerProfile profile, CampaignPlan plan)
        {
            void Did(bool it, params string[] lessons) { if (it) foreach (var l in lessons) profile.Learned.Add(l); }
            Did(profile.LastNights.Count > 0 || profile.Dawns.Count > 0 || profile.Weapons.Count > 0, PullCord, Ways.HoldMoon, Throw, Points, Steals);
            Did(profile.Oak.Count > 0, ToOak, HangApple, TakeBack);
            bool fired = false, merged = false;
            foreach (var peg in profile.Pegs)
                for (int i = 0; i < peg.Value.Triggers.Count; i++)
                    if (peg.Value.Triggers[i] > 0) { fired = true; merged |= i > 0; }
            Did(fired, ThrowPeg);
            Did(merged, SamePeg);
            Did(profile.Wolf.Guests.Count > 0, ToWolfTree);
            Did(profile.Robots.TryGetValue(JumperId, out var jumper) && jumper.Dropped > 0, Jumper);
            Did(profile.Tower.Count > 0, PlaceFloor);
            Did(profile.Shelf.Count > 0 || (plan != null && plan.UnlockedPegs(profile).Count > plan.StartingPegs.Count), HangPeg);
            Did(profile.Pegs.TryGetValue(BombId, out var bomb) && bomb.TriggersAt(1) + bomb.TriggersAt(2) + bomb.TriggersAt(3) > 0, BombOnStraw);
            Did(profile.KeptShelfPlace || profile.Shelf.Count > 2, SwapPeg);
        }
    }
}
