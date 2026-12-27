namespace Piglings.Simulation
{
    /// <summary>When the floating arrow shows (#148).</summary>
    public enum ArrowWhen { Never, Always, AfterWait }

    /// <summary>What Enter does.</summary>
    public enum ForwardStep { None, ToTheSky, HoldTheMoon, Skip, IntoTheBarn, TryAgain }

    /// <summary>
    /// The loop without buttons (#148), as rules over the flow's states: the moon is the night, the barn is home. NightFlow does the moving,
    /// WorldTouch reads the hand and the keys; both ask here. Engine-free (CoreCheck).
    /// </summary>
    public static class FlowSteps
    {
        /// <summary>A close-up, inside the barn, at the oak or at the wolf's tree: the camera is on one thing and home is out of the picture.</summary>
        public static bool IsCloseUp(FlowState s) => s == FlowState.Tower || s == FlowState.PegPicker || s == FlowState.WeaponPicker || s == FlowState.Oak
                                                  || s == FlowState.WolfTree;

        /// <summary>Esc, the arrow or the barn itself lead back from here: into the barn room, from the two trees to the night map.</summary>
        public static bool CanGoToBarn(FlowState s) => IsCloseUp(s) || s == FlowState.NightMap;

        /// <summary>The night starts from the sky only, so nobody starts one without seeing which night it is.</summary>
        public static bool CanStartNight(FlowState s) => s == FlowState.NightMap;

        /// <param name="lost">The night just played was lost (it matters only after it).</param>
        public static ForwardStep Forward(FlowState s, bool lost = false)
        {
            switch (s)
            {
                case FlowState.BarnRoom: return ForwardStep.ToTheSky;
                case FlowState.NightMap: return ForwardStep.HoldTheMoon;
                case FlowState.PostRun: return lost ? ForwardStep.TryAgain : ForwardStep.Skip;
                case FlowState.WhatOpened: case FlowState.RoofNews: case FlowState.Home: return ForwardStep.Skip;
                case FlowState.Summary: return lost ? ForwardStep.TryAgain : ForwardStep.IntoTheBarn;
                default: return ForwardStep.None;
            }
        }

        /// <summary>The night is over and the player hasn't gone on yet.</summary>
        public static bool IsAfterNight(FlowState s) => s == FlowState.PostRun || s == FlowState.WhatOpened || s == FlowState.RoofNews || s == FlowState.Home
                                                     || s == FlowState.Summary;

        /// <summary>
        /// What comes after a step of the night's end, by itself. A step with nothing to show is passed over. A lost night goes
        /// straight to its summary, and there it's the player's turn.
        /// </summary>
        /// <param name="opened">The dawn opened something new. <paramref name="news"/>: a stone or a peg got somewhere tonight.</param>
        public static FlowState AfterNight(FlowState s, bool lost, bool opened, bool news)
        {
            if (!IsAfterNight(s)) return s;
            if (lost || s == FlowState.Home || s == FlowState.Summary) return FlowState.Summary;
            if (s == FlowState.PostRun && opened) return FlowState.WhatOpened;
            if ((s == FlowState.PostRun || s == FlowState.WhatOpened) && news) return FlowState.RoofNews;
            return FlowState.Home;
        }

        /// <summary>
        /// A resting hand may bring out a tag here (#162): where the player stands and looks. Never while something plays by itself. In the night
        /// TipHand also waits until nothing flies or falls.
        /// </summary>
        public static bool TagsMayShow(FlowState s) => s == FlowState.BarnRoom || CanGoToBarn(s) || s == FlowState.Night || s == FlowState.Home || s == FlowState.Summary;

        /// <summary>Always there only in a close-up. Where the next thing is in the picture it waits: the thing itself is what's touched.</summary>
        public static ArrowWhen Arrow(FlowState s, bool lost = false)
        {
            if (IsCloseUp(s)) return ArrowWhen.Always;
            if (s == FlowState.PostRun) return ArrowWhen.Never;      // it goes on by itself
            var forward = Forward(s, lost);
            return forward == ForwardStep.None || forward == ForwardStep.Skip ? ArrowWhen.Never : ArrowWhen.AfterWait;
        }

        /// <param name="quiet">Seconds since the last touch or key.</param>
        /// <param name="wait">How long the arrow waits.</param>
        public static bool ArrowShows(ArrowWhen when, float quiet, float wait) =>
            when == ArrowWhen.Always || (when == ArrowWhen.AfterWait && quiet >= wait);
    }
}
