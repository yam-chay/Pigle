using System.Collections.Generic;
using Piglings.Events;
using Piglings.Runtime;

namespace Piglings.Meta
{
    /// <summary>
    /// Owns the player's progress (PlayerProfile) and the rules for applying a banked night to it.
    /// Subscribes to NightBanked, which NightReferee publishes once per mastery target just before NightEnded — so by
    /// NightEnded the profile is complete, and NightSession saves it then.
    ///
    /// Barn (the banked score) isn't kept: it's a result, not a cause. The best night's score is, as one of the all-time
    /// records (RecordNight, called by the scene with tonight's bests — a record is the one kind of result the save keeps).
    /// </summary>
    public sealed class Progression
    {
        private readonly EventBus _bus;

        public PlayerProfile Profile { get; private set; }

        public Progression(EventBus bus, PlayerProfile profile)
        {
            _bus = bus;
            Profile = profile ?? new PlayerProfile();
            _bus.Subscribe<NightBanked>(Apply);
        }

        public void Dispose() => _bus.Unsubscribe<NightBanked>(Apply);

        /// <summary>Debug (playtesting): forget everything. The caller saves.</summary>
        public void Reset() => Profile = new PlayerProfile();

        // ---------- the campaign (called by the scene's flow; plain writes, nothing derived is stored) ----------

        /// <summary>A night ended: a dawn is the cause behind unlocks. A lost night records nothing here (its hits still bank).</summary>
        public void RecordNightResult(string nightId, bool dawn)
        {
            if (!dawn || string.IsNullOrEmpty(nightId)) return;
            Profile.Dawns.TryGetValue(nightId, out int n);
            Profile.Dawns[nightId] = AddClamped(n, 1);
        }

        /// <summary>How the night went, both outcomes, in the place of the time before (#154). Call it once the night has ended.</summary>
        public void RecordLastNight(string nightId, NightState state)
        {
            if (string.IsNullOrEmpty(nightId) || state == null) return;
            var last = new LastNight { Won = state.Result == NightResult.Won, StonesLeft = state.StonesLeft, Hour = state.Hour };
            for (int i = 0; i < System.Math.Max(state.Hour, state.Hours.Count); i++)
                last.Stones.Add(i < state.Hours.Count ? state.Hours[i].Throws + state.Hours[i].Stolen : 0);
            Profile.LastNights[nightId] = last;
        }

        /// <summary>
        /// Tonight's bests go into the all-time records (each only if it beats the record). Returns which broke — the
        /// post-run's NEW RECORD tags. Called by the scene once the night is banked, before it saves.
        /// </summary>
        public RecordsBroken RecordNight(int bestThrow, int longestChain, int deepestChain, int nightScore, int wolves = 0)
        {
            var r = Profile.Records;
            var broken = new RecordsBroken(bestThrow > r.BestThrow, longestChain > r.LongestChain, deepestChain > r.DeepestChain,
                                           nightScore > r.BestNightScore, wolves > r.MostWolves);
            if (broken.BestThrow) r.BestThrow = bestThrow;
            if (broken.LongestChain) r.LongestChain = longestChain;
            if (broken.DeepestChain) r.DeepestChain = deepestChain;
            if (broken.BestNightScore) r.BestNightScore = nightScore;
            if (broken.MostWolves) r.MostWolves = wolves;
            return broken;
        }

        /// <summary>Fast Retry: the next scene load starts straight in the night (set before saving + reloading).</summary>
        public void SetStartInNight(bool on) => Profile.StartInNight = on;

        /// <summary>Where the player is in the campaign (0 = the first night). Retry keeps it; Next moves it on.</summary>
        /// <paramref name="id"/>: the same night's id, so the save finds it again if the campaign's order changes.
        public void SetCurrentNight(int index, string id = null)
        {
            Profile.CurrentNight = index < 0 ? 0 : index;
            Profile.CurrentNightId = id ?? "";
        }

        /// <summary>
        /// The player's tower (R3: one tower for the whole campaign): tonight's slices, bottom → top, overwrite the bottom of
        /// the saved tower. Slots above tonight's height are kept — a shorter night never forgets what was built higher up.
        /// </summary>
        public void SetTower(IReadOnlyList<string> bottom)
        {
            if (bottom == null) return;
            for (int i = 0; i < bottom.Count; i++)
            {
                if (string.IsNullOrEmpty(bottom[i])) continue;
                if (i < Profile.Tower.Count) Profile.Tower[i] = bottom[i];
                else Profile.Tower.Add(bottom[i]);
            }
        }

        /// <summary>The player has seen these peg types in the peg picker: they aren't new any more.</summary>
        public void MarkPegsSeen(IReadOnlyList<string> pegIds)
        {
            if (pegIds == null) return;
            foreach (var id in pegIds) if (!string.IsNullOrEmpty(id) && !Profile.SeenPegs.Contains(id)) Profile.SeenPegs.Add(id);
        }

        /// <summary>The peg types picked for the shelf (#107). Replaces the pick.</summary>
        public void SetShelf(IReadOnlyList<string> pegIds)
        {
            if (pegIds == null) return;
            Profile.Shelf.Clear();
            foreach (var id in pegIds) if (!string.IsNullOrEmpty(id)) Profile.Shelf.Add(id);
        }

        /// <summary>The weapon picked at the stone pile (#149), by id.</summary>
        public void SetWeapon(string weaponId) => Profile.EquippedWeapon = weaponId ?? "";

        /// <summary>The little wooden tags (#162), on or off.</summary>
        public void SetTips(bool on) => Profile.TipsOff = !on;

        /// <summary>How loud the whole game and its music are (#182), 0..100.</summary>
        public void SetSound(int all, int music)
        {
            Profile.SoundLevel = System.Math.Max(0, System.Math.Min(100, all));
            Profile.MusicLevel = System.Math.Max(0, System.Math.Min(100, music));
        }

        /// <summary>Where the night's music goes on after a fast Retry (#182). Zeros = from its start.</summary>
        public void SetMusicAt(int pass, int milliseconds)
        {
            Profile.MusicPass = System.Math.Max(0, pass);
            Profile.MusicMilliseconds = System.Math.Max(0, milliseconds);
        }

        /// <summary>The player has done this himself (Ways): its tag doesn't come again. False = he knew it.</summary>
        public bool Learn(string way) => Ways.Learn(Profile, way);

        /// <summary>The onboarding once more (#190).</summary>
        public void LearnAgain() => Lessons.Again(Profile);

        private void Apply(NightBanked e)
        {
            if (string.IsNullOrEmpty(e.Id) || e.Amount <= 0) return;
            int gained = (int)System.Math.Min(int.MaxValue, (long)e.Amount * System.Math.Max(0, e.Multiplier));

            switch (e.Stat)
            {
                case MasteryStat.DirectHits:
                    var w = Profile.Weapon(e.Id);
                    w.DirectHits = AddClamped(w.DirectHits, gained);
                    break;
                case MasteryStat.BallKnocks:
                    var knocker = Profile.Robot(e.Id);
                    knocker.BallKnocks = AddClamped(knocker.BallKnocks, gained);
                    break;
                case MasteryStat.KnockedByBall:
                    var knocked = Profile.Robot(e.Id);
                    knocked.KnockedByBall = AddClamped(knocked.KnockedByBall, gained);
                    break;
                case MasteryStat.PegTriggers:
                    var triggers = Profile.Peg(e.Id).Triggers;
                    int i = e.Level < 1 ? 0 : e.Level - 1;
                    while (triggers.Count <= i) triggers.Add(0);
                    triggers[i] = AddClamped(triggers[i], gained);
                    break;
                case MasteryStat.Dropped:
                    var robot = Profile.Robot(e.Id);
                    robot.Dropped = AddClamped(robot.Dropped, gained);
                    break;
                case MasteryStat.Swept:
                    var sweptRobot = Profile.Robot(e.Id);
                    sweptRobot.Swept = AddClamped(sweptRobot.Swept, gained);
                    break;
                case MasteryStat.PegKnocks:
                    var peg = Profile.Peg(e.Id);
                    peg.Knocks = AddClamped(peg.Knocks, gained);
                    break;
                // Score (Barn): not kept, see above.
            }
        }

        // Saturate rather than wrap into a negative count (which the loader would then reject as corrupt).
        private static int AddClamped(int a, int b) => (int)System.Math.Min(int.MaxValue, (long)a + b);
    }

    /// <summary>Which all-time records a night broke (it beat them; a tie doesn't count).</summary>
    public readonly struct RecordsBroken
    {
        public readonly bool BestThrow, LongestChain, DeepestChain, BestNightScore, MostWolves;

        public RecordsBroken(bool bestThrow, bool longestChain, bool deepestChain, bool bestNightScore, bool mostWolves = false)
        {
            BestThrow = bestThrow; LongestChain = longestChain; DeepestChain = deepestChain; BestNightScore = bestNightScore;
            MostWolves = mostWolves;
        }

        public bool Any => BestThrow || LongestChain || DeepestChain || BestNightScore || MostWolves;
    }
}
