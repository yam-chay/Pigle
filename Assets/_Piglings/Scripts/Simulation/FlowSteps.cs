namespace Piglings.Simulation
{
    /// <summary>When the floating arrow shows (#148).</summary>
    public enum ArrowWhen { Never, Always, AfterWait }

    /// <summary>What Enter does.</summary>
    public enum ForwardStep { None, ToTheSky, HoldTheMoon }

    /// <summary>
    /// The loop without buttons (#148), as rules over the flow's states: the moon is the night, the barn is home. NightFlow does the moving,
    /// WorldTouch reads the hand and the keys; both ask here. Engine-free (CoreCheck).
    /// </summary>
    public static class FlowSteps
    {
        /// <summary>A close-up inside the barn: the camera is on one thing and home is out of the picture.</summary>
        public static bool IsCloseUp(FlowState s) => s == FlowState.Tower || s == FlowState.PegPicker || s == FlowState.WeaponPicker;

        /// <summary>Esc, the arrow or the barn itself lead back into the barn room from here.</summary>
        public static bool CanGoToBarn(FlowState s) => IsCloseUp(s) || s == FlowState.NightMap;

        /// <summary>The night starts from the sky only, so nobody starts one without seeing which night it is.</summary>
        public static bool CanStartNight(FlowState s) => s == FlowState.NightMap;

        public static ForwardStep Forward(FlowState s) =>
            s == FlowState.BarnRoom ? ForwardStep.ToTheSky : s == FlowState.NightMap ? ForwardStep.HoldTheMoon : ForwardStep.None;

        /// <summary>Always there only in a close-up. Where the next thing is in the picture it waits: the thing itself is what's touched.</summary>
        public static ArrowWhen Arrow(FlowState s) =>
            IsCloseUp(s) ? ArrowWhen.Always : Forward(s) != ForwardStep.None ? ArrowWhen.AfterWait : ArrowWhen.Never;

        /// <param name="quiet">Seconds since the last touch or key.</param>
        /// <param name="wait">How long the arrow waits.</param>
        public static bool ArrowShows(ArrowWhen when, float quiet, float wait) =>
            when == ArrowWhen.Always || (when == ArrowWhen.AfterWait && quiet >= wait);
    }
}
