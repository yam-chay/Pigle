namespace Piglings.Simulation
{
    /// <summary>
    /// Which combo milestone a chain's running robot count reaches (Yam's director, 2026-12-22): the index of the milestone it
    /// equals (5 → 0, 10 → 1), or, past the last milestone, the last tier again every <c>repeatEvery</c> more (15, 20…;
    /// 0 = no repeat). -1 = none. Milestones are expected in rising order.
    ///
    /// Why it lives in Simulation: two things react to the same milestone — the light flash (NightLighting, Presentation)
    /// and the big combo's freeze (ThrowController, Simulation). Simulation can't reference Presentation, so the one copy
    /// of the rule sits here and NightLightBlend.ComboTier forwards to it. Engine-free so Tools/CoreCheck can check it.
    /// </summary>
    public static class ComboMilestones
    {
        public static int Tier(int dropped, int[] milestones, int repeatEvery)
        {
            if (milestones == null || milestones.Length == 0 || dropped <= 0) return -1;
            for (int i = 0; i < milestones.Length; i++) if (milestones[i] == dropped) return i;
            int last = milestones[milestones.Length - 1];
            if (repeatEvery > 0 && dropped > last && (dropped - last) % repeatEvery == 0) return milestones.Length - 1;
            return -1;
        }
    }
}
