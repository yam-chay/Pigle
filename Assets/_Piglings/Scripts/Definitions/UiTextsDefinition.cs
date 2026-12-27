using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// Every word the player reads in the UI — what the code writes (the night's scoreboard, the score popups, the post-run,
    /// the night sign, the tutorial cards) and the fixed labels (titles, buttons, tags: see UiTextLabel) — as
    /// templates: words stay as written, {names} are filled in by the code — "HOUR {hour} · ×{mult}" shows "HOUR 3 · ×2".
    /// Leave a {name} out and that value doesn't show; a {name} the code doesn't fill stays as typed (so a typo is visible).
    /// Each field's tooltip lists the {names} it gets.
    /// TextMeshPro rich text works inside them: &lt;b&gt;, &lt;size=80%&gt;, &lt;color=#ffcc00&gt;… (on texts painted by
    /// quality — scoreboard rows, popups — the quality colour paints over &lt;color&gt;).
    /// The game's font (#127) has the Latin letters, digits and × · — › but no arrows: a grown number is "3 › 4". CoreCheck guards the defaults;
    /// Piglings ▸ UI ▸ Set the game's font everywhere reports a missing character in the asset.
    /// Numbers arrive already formatted (thousands separators, mults like 2.5). One asset on NightSession ▸ Ui Texts, read
    /// by every view; unassigned = these defaults (the texts as they were).
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/UI Texts", fileName = "UiTexts")]
    public sealed class UiTextsDefinition : ScriptableObject
    {
        [Header("Shared")]
        [Tooltip("Shown where there's nothing yet (no best throw, no record).")]
        public string nothing = "—";
        [Tooltip("{count} = 1.")]
        public string oneWolf = "1 wolf";
        [Tooltip("{count}")]
        public string manyWolves = "{count} wolves";

        [Header("Scoreboard (the night's chalkboard)")]
        [Tooltip("{hour} {mult} (the hour's multiplier)")]
        public string hourTitle = "HOUR {hour} · ×{mult}";
        public string dawnTitle = "DAWN";
        [Tooltip("The hour ladder (#139), the word next to the sun at its top, until dawn.")]
        public string ladderTop = "DAWN";
        [Tooltip("The hour being played: {left} (what's missing) {hour} (the next one). The number opens the line, so the words after it stay small.")]
        public string leftToHour = "{left}<br><size=44%><color=#b9c4b8>to hour {hour}</color></size>";
        [Tooltip("The same in the last hour: {left}")]
        public string leftToDawn = "{left}<br><size=44%><color=#b9c4b8>to dawn</color></size>";
        [Tooltip("An hour already passed: {hour}")]
        public string rungPassed = "Hour {hour}";
        [Tooltip("An hour's multiplier, ahead of it: {mult}")]
        public string rungMult = "×{mult}";
        [Tooltip("{score} — at dawn there's nothing left: the night's score.")]
        public string scoreAtDawn = "{score}";
        [Tooltip("BEST TONIGHT's result: {total}")]
        public string bestResult = "+{total}";

        [Header("Score popups (on the board)")]
        [Tooltip("At a robot knocked loose — the chain so far: {score} {mult}")]
        public string popupRobot = "{score} ×{mult}";
        [Tooltip("Over a robot knocked off past the warning line: {score} (the bonus it added)")]
        public string popupLineBonus = "+{score} line";
        [Tooltip("At a special peg: {mult} (its bonus)")]
        public string popupPegMult = "+{mult} mult";
        [Tooltip("At a special peg that triggers: {score} (its Score Value at its level)")]
        public string popupPegScore = "+{score}";
        [Tooltip("At a plain hold: {score}")]
        public string popupPlainHold = "+{score}";
        [Tooltip("The chain's close, above the pig: {score} {mult} {hour} {hourMult} {total}")]
        public string popupChain = "{score} ×{mult} ×H{hour} = {total}";

        [Header("Night sign (barn room)")]
        [Tooltip("{night} {hours}")]
        public string nightSign = "NIGHT {night} · {hours} HOURS";
        [Tooltip("The sign over the barn's door and on the tower (#148): {night}")]
        public string signNight = "NIGHT {night}";
        [Tooltip("Under it, over the door only: {hours}")]
        public string signHours = "{hours} hours till dawn";

        [Header("After the night (#148): the ladder is the result")]
        public string resultScore = "Score";
        [Tooltip("The big words as a night ends: won, and lost.")]
        public string shoutDawn = "I SEE DAWN!";
        public string shoutLost = "OUT OF STONES?!";
        [Tooltip("The hour a lost night didn't finish: {left} (what was missing) {hour} (the next one)")]
        public string resultLeftToHour = "{left} <size=75%><color=#b9c4b8>to hour {hour}</color></size>";
        [Tooltip("The same in the last hour: {left}")]
        public string resultLeftToDawn = "{left} <size=75%><color=#b9c4b8>to dawn</color></size>";
        [Tooltip("The ribbon when the score, the best throw or the longest chain is a record.")]
        public string resultBestEver = "NEW BEST EVER!";
        [Tooltip("The tag on what a dawn has just opened.")]
        public string openedNew = "NEW";
        [Tooltip("What a dawn opened, when it's a wall (walls have no names).")]
        public string openedWall = "NEW WALL";
        [Tooltip("On the roof's pile: {count} = 1.")]
        public string roofStone = "+1 stone";
        [Tooltip("{count}")]
        public string roofStones = "+{count} stones";
        [Tooltip("The sign by the wolfbots' heap, under tonight's number: {count} (all time)")]
        public string heapTotal = "{count} in all";

        [Header("The night's summary (#154), in the sky over the barn")]
        [Tooltip("A won night: {count} = 1.")]
        public string summaryOneLeft = "1 STONE LEFT AT DAWN";
        [Tooltip("{count}")]
        public string summaryLeft = "{count} STONES LEFT AT DAWN";
        [Tooltip("A lost night: {count} (the points that were missing) {hour} (the one it didn't reach)")]
        public string summaryShortOfHour = "{count} SHORT OF HOUR {hour}";
        [Tooltip("The same in the last hour: {count}")]
        public string summaryShortOfDawn = "{count} SHORT OF DAWN";
        [Tooltip("Next to it, this night's last result: won both times {count} (the stones left then)")]
        public string summaryLastLeft = "Last time: {count}";
        [Tooltip("Lost tonight, won the last time.")]
        public string summaryLastWon = "Last time: dawn";
        [Tooltip("Lost the last time: {hour}")]
        public string summaryLastLost = "Last time: lost in hour {hour}";
        [Tooltip("Under an hour's stones, what it cost the last time: {count}")]
        public string summaryHourLast = "Last {count}";
        [Tooltip("What the stones on the strings are.")]
        public string summaryThrown = "Thrown";
        public string summaryStolen = "Stolen";
        public string summaryLastTime = "Last time";
        public string summarySources = "WHAT BROUGHT THE POINTS";
        [Tooltip("The points of wolfbots that were knocked off by other wolfbots.")]
        public string summaryWolfbots = "Wolfbots";
        public string summaryGrowing = "HITS TO THE NEXT ONE";
        [Tooltip("{count} = 1.")]
        public string summaryOneHit = "1 more hit";
        [Tooltip("{count}")]
        public string summaryHits = "{count} more hits";
        [Tooltip("New ones earned tonight: {count}")]
        public string summaryGained = "+{count}";
        [Tooltip("What to try next, one of these. A lost night with thefts: {count} (stones) {hour}")]
        public string adviceStolen = "Wolfbots took {count} stones in hour {hour}. Hit the high ones first.";
        [Tooltip("No thefts to speak of: {hour} (the one that cost the most) {count} (stones)")]
        public string adviceCostly = "Hour {hour} cost {count} stones. Hit a wolfbot with others below it.";
        [Tooltip("{hour}; {count} = 1.")]
        public string adviceCostlyOne = "Hour {hour} cost 1 stone. Hit a wolfbot with others below it.";
        [Tooltip("A won night, the next stone is the nearest: {hits} (\"12 more hits\", from above)")]
        public string adviceStone = "{hits} and you get another stone. Hit wolfbots with the stone itself.";
        [Tooltip("A won night, a peg is the nearest: {peg} {hits}")]
        public string advicePeg = "{peg}: {hits} and you get another. Put it on the wall again.";

        [Header("The oak (#164)")]
        [Tooltip("Between two flowers that are one choice.")]
        public string oakOr = "OR";
        [Tooltip("What to do, under the pig: nothing hangs yet, something can be hung, no apples left.")]
        public string oakHintHang = "HANG AN APPLE";
        public string oakHintLook = "TOUCH A FLOWER";
        public string oakHintPull = "PULL AN APPLE OFF";
        [Tooltip("An apple is pulled far enough to come off.")]
        public string oakLetGo = "LET GO";
        [Tooltip("The same, with what hangs because of it: {count}")]
        public string oakLetGoMany = "{count} APPLES COME BACK";
        [Tooltip("Under an ability's demo, the one thing to do. A price of one, then {count}.")]
        public string oakHang = "HANG IT";
        public string oakHangMany = "HANG {count} APPLES";
        public string oakTakeBack = "TAKE IT BACK";
        [Tooltip("{count}")]
        public string oakTakeBackMany = "TAKE BACK {count} APPLES";
        [Tooltip("Not enough apples: one is missing, then {count}.")]
        public string oakFirstOne = "TAKE BACK 1 APPLE FIRST";
        public string oakFirstMany = "TAKE BACK {count} APPLES FIRST";

        [Header("Post-run ▸ the night")]
        [Tooltip("{night}")]
        public string nightTitle = "NIGHT {night}";
        public string resultDawn = "DAWN";
        public string resultOutOfStones = "OUT OF STONES";
        [Tooltip("Each hour dot's label: {hour}")]
        public string hourDot = "{hour}";
        [Tooltip("{reached} {hours}")]
        public string hoursReached = "{reached} / {hours}";
        [Tooltip("{score} (the night's real total, a loss included) {banked} (what the bank keeps: on a loss, the last threshold reached)")]
        public string totalScore = "Total score: {score}";
        [Tooltip("BEST THROW EACH HOUR's row label: {hour}")]
        public string hourRow = "H{hour}";
        [Tooltip("The biggest chain with depth: {wolves} (\"3 wolves\", from the wolf texts above) {depth}")]
        public string biggestChain = "{wolves} · depth {depth}";
        [Tooltip("{thrown} {stolen}")]
        public string stones = "{thrown} · {stolen}";

        [Header("Post-run ▸ records")]
        [Tooltip("The deepest chain: {depth}")]
        public string recordDepth = "Depth {depth}";

        [Header("Post-run ▸ progress")]
        [Tooltip("{count}")]
        public string wolvesTonight = "+{count}";
        [Tooltip("{count}")]
        public string wolvesTotal = "{count} all time";
        [Tooltip("{hits}")]
        public string stoneHits = "+{hits} hits";
        [Tooltip("The pile grew tonight: {before} {after}")]
        public string stonesGrew = "{before} › {after} stones";
        [Tooltip("{count}")]
        public string stoneCount = "{count} stones";
        public string fullyEvolved = "Fully evolved";
        [Tooltip("{stones} (the stone count of the next evolution)")]
        public string nextEvolution = "Next: {stones} · evolve";
        [Tooltip("Each evolution point's label on the track: {stones}")]
        public string evolutionPoint = "{stones}";
        [Tooltip("A peg's copies grew tonight: {before} {after}")]
        public string copiesGrew = "{before} › {after}";
        [Tooltip("{count}")]
        public string copies = "{count}";
        [Tooltip("{night}")]
        public string pegUnlocked = "Unlocked by dawn on night {night}";
        [Tooltip("{copies} (the next step) {count} (follow-ups in a row there)")]
        public string pegNextFollowUp = "{copies} = {count} in a row";
        public string pegAtMax = "Max";

        // Text pass 01 (#85): the words that lived elsewhere — in a view's Inspector, in code, or typed straight into a
        // scene label — moved here so every word the player reads has one home (and one place to translate). Each default
        // is today's text, so nothing changes on screen until the asset says otherwise.

        [Header("Post-run ▸ buttons")]
        [Tooltip("The button that replays the night (after a loss).")]
        public string buttonRetry = "Retry night";
        [Tooltip("The button that goes down to the barn.")]
        public string buttonToBarn = "To the barn";
        [Tooltip("The button that starts the next night (after a dawn in the campaign).")]
        public string buttonNextNight = "Next night";

        [Header("Tutorial cards (depth, hours)")]
        [Tooltip("A depth row's multiplier: {mult}")]
        public string depthCardMult = "×{mult}";
        [Tooltip("A depth row's name: {depth}")]
        public string depthCardDepth = "Depth {depth}";
        [Tooltip("The last depth row — that deep or deeper: {depth}")]
        public string depthCardDeepest = "Depth {depth}+";
        [Tooltip("An hour dot's multiplier: {mult}")]
        public string hoursCardMult = "×{mult}";
        [Tooltip("An hour dot's number: {hour}")]
        public string hoursCardHour = "{hour}";

        [Header("Fixed labels (a UiTextLabel on the text picks one)")]
        public string labelStartNight = "Start night";
        public string labelBackToBarn = "Back to the barn";
        public string labelLastThrows = "LAST THROWS";
        public string labelBestTonight = "BEST TONIGHT";
        public string labelRecordsTitle = "ALL-TIME RECORDS";
        public string labelBestThrow = "Best throw";
        public string labelLongestChain = "Longest chain";
        public string labelDeepestChain = "Deepest chain";
        public string labelBestNight = "Best night";
        public string labelNewRecord = "NEW RECORD";
        public string labelProgressTitle = "PROGRESS";
        public string labelStones = "Stones";
        public string labelBarnFooter = "Upgrades are waiting in the barn";
        public string labelBestPerHour = "Best score per hour";
        public string labelHoursReached = "Hours reached";
        public string labelReady = "Ready";
        public string labelLevelUp = "Level up";
        public string labelEvolved = "Evolved";
        [Tooltip("The stone hits bar's tag when it fills. A full bar gives +1 stone (stones evolve, they never level), so it has its own key; the default is today's \"Level up\" so nothing changes until the asset does.")]
        public string labelStoneGained = "Level up";
        [Tooltip("The night map's title (#108).")]
        public string labelNightMapTitle = "THE NIGHTS";
        [Tooltip("The peg picker's title (#107).")]
        public string labelPegPickerTitle = "PEGS";
        [Tooltip("The main-weapon picker's title (#107).")]
        public string labelWeaponPickerTitle = "WEAPONS";
        [Tooltip("The night map's tag on the night the barn is getting ready for.")]
        public string labelTonight = "Tonight";
        [Tooltip("The weapon picker's tag on the weapon the pig throws.")]
        public string labelEquipped = "Equipped";
        [Tooltip("The peg picker's tag on a type that goes into the night.")]
        public string labelPegIn = "In";

        // #107 / #108: the barn's pickers. Narrator voice (UI chrome, Yam's hybrid pick on #85); "wolfbots" on screen.
        [Header("Barn pickers ▸ the night map (#108)")]
        [Tooltip("A night's name: {night}")]
        public string nightMapName = "Night {night}";
        [Tooltip("What's in it: {hours} {slices} (its tower's height) {wolfbots} (its robot's name, from the Robot asset)")]
        public string nightMapContents = "{hours} hours · {slices} slices · {wolfbots}";
        [Tooltip("An open night, what a dawn on it gives: {rewards}")]
        public string nightMapRewardOpen = "Dawn unlocks {rewards}";
        [Tooltip("An open night whose dawn gives nothing new.")]
        public string nightMapNothingNew = "Dawn unlocks nothing new";
        [Tooltip("A won night: {rewards} (what its dawn unlocked)")]
        public string nightMapRewardWon = "Dawn reached · unlocked {rewards}";
        [Tooltip("A won night whose dawn gave nothing new.")]
        public string nightMapWon = "Dawn reached";
        [Tooltip("A locked night: {night} (the night to win first)")]
        public string nightMapLocked = "Locked · dawn on night {night} opens it";
        [Tooltip("Between two rewards (a peg and slices).")]
        public string rewardJoin = " + ";
        [Tooltip("A peg reward: {peg} (its name)")]
        public string rewardPeg = "{peg}";
        [Tooltip("{count} = 1.")]
        public string rewardOneSlice = "1 slice";
        [Tooltip("{count}")]
        public string rewardSlices = "{count} slices";

        [Header("Barn pickers ▸ pegs and weapons (#107)")]
        [Tooltip("{count} = 1.")]
        public string pickerOneCopy = "1 copy";
        [Tooltip("{count}")]
        public string pickerCopies = "{count} copies";
        [Tooltip("A locked peg or weapon's detail line.")]
        public string pickerLocked = "Locked";
        [Tooltip("A locked peg: {night} (the night whose dawn unlocks it)")]
        public string pickerUnlockOn = "Unlocks at dawn, night {night}";

        [Tooltip("The peg picker's title line: {title} (the title above) {count} (how many types go into the night)")]
        public string pegPickerPick = "{title} · pick {count} for the night";
        [Tooltip("A place on the shelf with no peg type in it.")]
        public string pegPlaceEmpty = "Empty";
        [Tooltip("The shelf is full and another type was clicked: nothing changed.")]
        public string pegShelfFull = "Take one off first";
        [Tooltip("The only type on the shelf was clicked: it can't come off.")]
        public string pegLastOne = "At least one goes in";
        [Tooltip("The mark on a type a dawn unlocked, until the player has been in the peg picker (its row, and the barn's pegboard).")]
        public string pegNew = "New";

        [Header("The stone choice (#159): the six bars. Titles, so all capitals")]
        [Tooltip("Stones in one throw.")]
        public string stonePieces = "PIECES";
        [Tooltip("What a throw's chain starts with.")]
        public string stonePoints = "POINTS";
        public string stoneSize = "SIZE";
        public string stoneWeight = "WEIGHT";
        [Tooltip("How many lie on the pile as a night starts.")]
        public string stonePile = "PILE";
        [Tooltip("How many the pile gets back every hour.")]
        public string stonePerHour = "PER HOUR";
        [Tooltip("The sign under a locked sack.")]
        public string stoneLocked = "?";

        [Header("Title screen (its scene isn't built yet — M11.T8-c)")]
        public string titlePlay = "Play";
        public string titleContinue = "Continue";
        public string titleResetSave = "Reset save";
        public string titleResetQuestion = "Start over? Your progress is lost.";
        public string titleResetConfirm = "Reset";
        public string titleResetCancel = "Cancel";
        public string titleNextTip = "Next";

        /// <summary>The fixed label a UiTextLabel asked for.</summary>
        public string Label(UiLabel key)
        {
            switch (key)
            {
                case UiLabel.StartNight: return labelStartNight;
                case UiLabel.BackToBarn: return labelBackToBarn;
                case UiLabel.LastThrows: return labelLastThrows;
                case UiLabel.BestTonight: return labelBestTonight;
                case UiLabel.RecordsTitle: return labelRecordsTitle;
                case UiLabel.BestThrow: return labelBestThrow;
                case UiLabel.LongestChain: return labelLongestChain;
                case UiLabel.DeepestChain: return labelDeepestChain;
                case UiLabel.BestNight: return labelBestNight;
                case UiLabel.NewRecord: return labelNewRecord;
                case UiLabel.ProgressTitle: return labelProgressTitle;
                case UiLabel.Stones: return labelStones;
                case UiLabel.BarnFooter: return labelBarnFooter;
                case UiLabel.BestPerHour: return labelBestPerHour;
                case UiLabel.HoursReached: return labelHoursReached;
                case UiLabel.Ready: return labelReady;
                case UiLabel.LevelUp: return labelLevelUp;
                case UiLabel.Evolved: return labelEvolved;
                case UiLabel.TitlePlay: return titlePlay;
                case UiLabel.TitleContinue: return titleContinue;
                case UiLabel.TitleResetSave: return titleResetSave;
                case UiLabel.TitleResetQuestion: return titleResetQuestion;
                case UiLabel.TitleResetConfirm: return titleResetConfirm;
                case UiLabel.TitleResetCancel: return titleResetCancel;
                case UiLabel.TitleNextTip: return titleNextTip;
                case UiLabel.StoneGained: return labelStoneGained;
                case UiLabel.NightMapTitle: return labelNightMapTitle;
                case UiLabel.PegPickerTitle: return labelPegPickerTitle;
                case UiLabel.WeaponPickerTitle: return labelWeaponPickerTitle;
                case UiLabel.Tonight: return labelTonight;
                case UiLabel.Equipped: return labelEquipped;
                case UiLabel.PegIn: return labelPegIn;
                default: return null;
            }
        }
    }

    /// <summary>
    /// Which fixed label a UiTextLabel shows. Saved in scenes as a number: only ever ADD at the end — inserting or
    /// reordering would make every placed label show a different text.
    /// </summary>
    public enum UiLabel
    {
        StartNight, BackToBarn, LastThrows, BestTonight, RecordsTitle, BestThrow, LongestChain, DeepestChain, BestNight,
        NewRecord, ProgressTitle, Stones, BarnFooter, BestPerHour, HoursReached, Ready, LevelUp, Evolved,
        TitlePlay, TitleContinue, TitleResetSave, TitleResetQuestion, TitleResetConfirm, TitleResetCancel, TitleNextTip,
        StoneGained,
        NightMapTitle, PegPickerTitle, WeaponPickerTitle, Tonight, Equipped,   // #107 / #108
        PegIn,   // #107
    }
}
