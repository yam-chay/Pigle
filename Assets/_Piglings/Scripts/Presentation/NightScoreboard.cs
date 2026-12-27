using System.Collections.Generic;
using Piglings.Events;
using Piglings.Simulation;
using TMPro;
using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The night's board: a ladder of hours (#139, Yam's pick), left of the barn. Hour 1 is at the foot and dawn, the sun, at the top.
    ///  - The hour being played is the tall rung: its name and multiplier, how much is left to the next hour, and what the next hour gives.
    ///  - The hours ahead show what each of them takes, by itself, and its multiplier; the ones passed are gold. One unit on the whole ladder (#181):
    ///    the big number is what is left of the played hour, and the rung over it is what the next one will ask for.
    ///  - Under the ladder: the best throw tonight.
    ///  - Dawn: the last bar fills up, then the sun has its moment (LadderSun) and the tall rung says dawn, with the night's score.
    ///  - After the night the ladder is its result (#148): the score at the top, every hour with its best throw, the night's best throw and longest
    ///    chain at the foot, and a ribbon if one of them is a record. A lost night's ladder says how much was missing.
    ///  - All night the dawn rung shows what this dawn will open; after the dawn it flies out from there (DawnGiftView).
    /// Everything moves only when a chain closes (M11.T6), together with its popup: the number climbs, the bar glides (HourClock, which the
    /// moon follows too). The hour turns when the night turns it, inside the freeze.
    /// Piglings ▸ Night ▸ Set up the board and the stars builds the parts and wires them. Every field is optional. Reads only.
    /// </summary>
    public sealed class NightScoreboard : MonoBehaviour
    {
        [SerializeField] private NightSession session;
        [Tooltip("The post-run waits for this board's sunrise.")]
        [SerializeField] private NightFlow flow;

        [Header("The ladder")]
        [Tooltip("One rung, laid out once; cloned per hour and placed by code (its parent must NOT have a Layout Group).")]
        [SerializeField] private HourRung rung;
        [Tooltip("The ladder's top and foot, down from the board's top; the tall rung; the most a small rung may take (canvas units).")]
        [SerializeField] private float ladderTop = 118f;
        [SerializeField] private float ladderFoot = 762f;
        [SerializeField, Min(1f)] private float tallRung = 240f;
        [SerializeField, Min(1f)] private float mostSmallRung = 120f;

        [Header("The hour being played (moves with the tall rung)")]
        [SerializeField] private CanvasGroup now;
        [Tooltip("\"HOUR 3 · ×2\", in the hour's colour.")]
        [SerializeField] private TMP_Text hourText;
        [Tooltip("\"1,250 to hour 4\": the number big, the words small (UI Texts).")]
        [SerializeField] private TMP_Text leftText;
        [Tooltip("The next hour's multiplier and icons; hidden in the last hour.")]
        [SerializeField] private GameObject gifts;
        [SerializeField] private TMP_Text giftMult;
        [Tooltip("The stones the next hour adds: tonight's stone.")]
        [SerializeField] private UnityEngine.UI.Image giftStone;
        [Tooltip("The peg the next hour gives.")]
        [SerializeField] private GameObject giftPeg;

        [Header("Dawn")]
        [SerializeField] private LadderSun sun;
        [Tooltip("The word next to the waiting sun; it goes when the sun rises.")]
        [SerializeField] private TMP_Text topText;

        [Tooltip("The sunrise has this long before the post-run may come (seconds).")]
        [SerializeField, Min(0f)] private float dawnHoldSeconds = 2.4f;

        [Header("Best tonight")]
        [SerializeField] private TMP_Text bestLabel;
        [SerializeField] private TMP_Text bestText;

        [Header("The night's result (#148)")]
        [Tooltip("The ladder's top in the result, down from the board's top (canvas units): over it stands the score.")]
        [SerializeField] private float resultTop = 284f;
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text throwLabel;
        [SerializeField] private TMP_Text throwText;
        [SerializeField] private TMP_Text chainLabel;
        [SerializeField] private TMP_Text chainText;
        [Tooltip("The NEW BEST EVER ribbon, and its words.")]
        [SerializeField] private CanvasGroup ribbon;
        [SerializeField] private TMP_Text ribbonText;
        [Tooltip("On the dawn rung: what this dawn opens.")]
        [SerializeField] private UnityEngine.UI.Image dawnGift;
        [Tooltip("The big words over the barn as the result comes: how the night ended. They pop in, stay for Shout Seconds and go.")]
        [SerializeField] private TMP_Text shout;
        [SerializeField, Min(0.1f)] private float shoutSeconds = 2.4f;
        [SerializeField] private Color lostShout = new Color(1f, 0.53f, 0.45f);
        [Tooltip("I SEE DAWN! comes this long into the sunrise, when the sun is in the middle of the picture (seconds): how much lower than OUT OF STONES?! and how much bigger.")]
        [SerializeField, Min(0f)] private float dawnShoutAt = 1.25f;
        [SerializeField] private float dawnShoutLower = 200f;
        [SerializeField, Min(0.1f)] private float dawnShoutScale = 1.35f;
        [Tooltip("The ladder turning into the result; then the hours' throws come one after the other, this far apart; the score counts up for this long.")]
        [SerializeField, Min(0.01f)] private float resultSeconds = 0.55f;
        [SerializeField, Min(0f)] private float throwsApart = 0.12f;
        [SerializeField, Min(0.01f)] private float countSeconds = 1f;
        [Tooltip("When the ribbon comes, from the result's start.")]
        [SerializeField, Min(0f)] private float ribbonAt = 1.9f;
        [Tooltip("A lost night: the hour that wasn't reached.")]
        [SerializeField] private Color lostHour = new Color(1f, 0.5f, 0.45f);

        [Header("Feel")]
        [Tooltip("How long the bar takes to glide to a new score (about; 0 = snap).")]
        [SerializeField, Min(0f)] private float barEaseSeconds = 0.35f;
        [Tooltip("The number climbs to a new total in about this many seconds. 0 = snap.")]
        [SerializeField, Min(0f)] private float scoreClimbSeconds = 0.4f;
        [Tooltip("The hour turns: the tall rung moves up to the next hour.")]
        [SerializeField, Min(0.01f)] private float turnSeconds = 1.1f;
        [Tooltip("A new gain lights the bar up for this long.")]
        [SerializeField, Min(0.01f)] private float flashSeconds = 0.8f;

        [Header("Colours")]
        [Tooltip("The hour colours are dark on the board: this much white in them.")]
        [SerializeField, Range(0f, 1f)] private float lighten = 0.35f;
        [SerializeField] private Color cream = new Color(0.953f, 0.925f, 0.875f);
        [SerializeField] private Color aheadText = new Color(0.66f, 0.70f, 0.66f);
        [SerializeField] private Color passedText = new Color(0.73f, 0.62f, 0.32f);
        [SerializeField] private Color ruleFaint = new Color(0.953f, 0.925f, 0.875f, 0.28f);

        private readonly List<HourRung> _rungs = new List<HourRung>();
        private readonly HourClock _clock = new HourClock();
        private ScoreStyles _styles;
        private int _boardScore;                    // the score as of the last chain close (or the night's end), not the raw one mid-chain
        private float _climbShown, _climbRate, _flash;
        private int _bestTotal, _bestHour;
        // What the texts say now: they are rebuilt only when something changed (TMP rebuilds are not free).
        private int _saidHour = -1, _saidLeft = -1;
        private bool _saidDawn, _saidResult;
        private float _result, _resultSeconds;      // 0..1 into the result, and how long it has been one
        private int _saidScore = -1, _bestOfNight;
        private bool _shoutLowered;

        /// <summary>The hour the board shows, and how far through it. The moon follows it (HourStarsView).</summary>
        public HourClock Clock => _clock;

        private void Start()
        {
            _styles = new ScoreStyles(session.Visuals);
            if (rung != null) rung.gameObject.SetActive(false);
            session.Bus.Subscribe<ChainScored>(OnChainScored);
            session.Bus.Subscribe<NightEnded>(OnNightEnded);
            session.NightChanged += Build;
            if (flow != null) flow.DawnPlaying = DawnPlaying;
            Build();
            ShowBest();
        }

        // ---------- what a tag points at (#162) ----------

        /// <summary>The played hour: its name, what is left, what the next one gives. Only while the night runs and nothing on the board turns.</summary>
        public bool Reads => _rungs.Count > 0 && _result <= 0f && !_clock.Turning && !_clock.Dawn && (now == null || now.alpha > 0.99f);
        public RectTransform HourPlace => hourText != null ? hourText.rectTransform : null;
        public RectTransform LeftPlace => leftText != null ? leftText.rectTransform : null;
        public RectTransform GiftsPlace => gifts != null && gifts.activeInHierarchy ? (RectTransform)gifts.transform : null;
        public RectTransform DawnPlace => topText != null ? topText.rectTransform : null;
        public RectTransform DawnGiftPlace => dawnGift != null && dawnGift.enabled ? dawnGift.rectTransform : null;
        public RectTransform BestLabelPlace => bestLabel != null ? bestLabel.rectTransform : null;
        public RectTransform BestPlace => bestText != null ? bestText.rectTransform : null;
        public int Hours => _rungs.Count;
        /// <summary>The rung of an hour, counted from 1.</summary>
        public RectTransform RungOf(int hour) => _rungs[hour - 1].Rect;

        // Until the sun has had its time (the bars before it included).
        private bool DawnPlaying() => session.ThresholdCount > 0 && !(_clock.Dawn && _clock.DawnSeconds >= dawnHoldSeconds);

        private void OnDestroy()
        {
            if (flow != null && flow.DawnPlaying == DawnPlaying) flow.DawnPlaying = null;
            if (session == null || session.Bus == null) return;
            session.Bus.Unsubscribe<ChainScored>(OnChainScored);
            session.Bus.Unsubscribe<NightEnded>(OnNightEnded);
            session.NightChanged -= Build;
        }

        // Tonight's hours, from the first. Again when another night is picked in the day phase (#108): the score is still 0.
        private void Build()
        {
            foreach (var old in _rungs) if (old != null) Destroy(old.gameObject);
            _rungs.Clear();
            _clock.Reset();
            _saidHour = _saidLeft = -1;
            _saidDawn = _saidResult = false;
            _result = _resultSeconds = 0f;
            ShowDawnGift();
            if (topText != null) topText.text = session.Texts.ladderTop;
            if (giftStone != null && session.Weapon != null)
            {
                var stone = session.Weapon.SpriteFor(session.WeaponLevel);
                if (stone != null) giftStone.sprite = stone;
                giftStone.gameObject.SetActive(session.StonesPerHour > 0);
            }
            if (giftPeg != null) giftPeg.SetActive(session.PegsPerHour > 0);
            if (rung == null) return;
            for (int i = 1; i <= session.ThresholdCount; i++)
            {
                var one = Instantiate(rung, rung.transform.parent);
                one.name = $"Hour {i}";
                one.gameObject.SetActive(true);
                _rungs.Add(one);
            }
            // Over the bars, whatever order they were laid out in: the sun, then the words its light must not cover.
            if (sun != null) sun.transform.SetAsLastSibling();
            if (now != null) now.transform.SetAsLastSibling();
        }

        private void OnChainScored(ChainScored e)
        {
            SetScore();
            if (e.RobotsDropped <= 0) return;
            _flash = 1f;
            // Same rule as NightState.BestThrowPoints (most points, the first one keeps it on a tie).
            if (e.Total <= _bestTotal) return;
            _bestTotal = e.Total;
            _bestHour = e.Hour;
            ShowBest();
        }

        // The dawn sweep adds after the last chain: the board takes it too.
        private void OnNightEnded(NightEnded e) => SetScore();

        private void SetScore()
        {
            _boardScore = session.State.Score;
            _climbRate = scoreClimbSeconds > 0f ? Mathf.Max(1f, Mathf.Abs(_boardScore - _climbShown) / scoreClimbSeconds) : float.MaxValue;
        }

        private void LateUpdate()
        {
            int hours = session.ThresholdCount;
            if (hours < 1) return;
            float dt = Time.deltaTime;
            int from = session.ThresholdAt(_clock.Hour - 1), to = session.ThresholdAt(_clock.Hour);
            bool dawn = _boardScore >= session.ThresholdAt(hours) || (session.State.Dawn && session.State.Ended);
            _clock.Step(dt, session.State.Hour, hours, (_boardScore - from) / (float)Mathf.Max(1, to - from), dawn, barEaseSeconds, turnSeconds);
            _climbShown = Mathf.MoveTowards(_climbShown, _boardScore, _climbRate * dt);
            _flash = Mathf.MoveTowards(_flash, 0f, dt / flashSeconds);

            // Tried again: the result goes as the moon rolls back.
            bool over = flow != null && (FlowSteps.IsAfterNight(flow.State) || flow.State == FlowState.Descending || flow.State == FlowState.Leaving);
            _result = flow != null && flow.Retrying ? 1f - flow.Rewind : Mathf.MoveTowards(_result, over ? 1f : 0f, dt / resultSeconds);
            _resultSeconds = over ? _resultSeconds + dt : 0f;

            PlaceRungs(hours);
            SayNow(hours);
            ShowResult();
            if (now != null) now.alpha = Mathf.MoveTowards(now.alpha, _clock.Turning || _result > 0f ? 0f : 1f, dt / 0.15f);
            if (sun != null) sun.Show(Mathf.Clamp01((_clock.Hour - 1 + _clock.Fill) / hours), _clock.Dawn ? _clock.DawnSeconds : -1f, flow != null ? Mathf.Clamp01(flow.SunLeavesIn / 0.3f) : 1f);
            // The word goes as the sun rises, and comes back as the won night's title.
            if (topText != null)
            {
                topText.alpha = _clock.Dawn ? Mathf.Max(Mathf.Clamp01(1f - _clock.DawnSeconds * 4f), _result) : 1f;
                if (_clock.Dawn && _result > 0f) topText.color = new Color(session.DawnColour.r, session.DawnColour.g, session.DawnColour.b, topText.alpha);
            }
            // Its quality's colour can move (pulse, rainbow).
            // It paints every letter itself, so the result's fade has to go in here too, or the number stays under the result.
            if (_bestTotal > 0 && bestText != null) TextColouring.Apply(bestText, _styles.ForQuality(session.ThrowQuality(_bestTotal, _bestHour)), 0f, 0f, 1f - Mathf.Clamp01(_result * 2f));
        }

        private float Foot(int i, int hours) =>
            LadderLayout.ResultFoot(LadderLayout.Foot(i, hours, _clock.Hour, _clock.Turn, ladderTop, ladderFoot, tallRung, mostSmallRung), i, hours, _result, resultTop, ladderFoot);

        private void PlaceRungs(int hours)
        {
            for (int i = 1; i <= _rungs.Count; i++)
            {
                float foot = Foot(i, hours), top = Foot(i + 1, hours);
                var rect = _rungs[i - 1].Rect;
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, foot - top);
                bool passed = i < _clock.Hour || _clock.Dawn, on = i == _clock.Hour && !passed;
                var own = Lit(i);
                var right = own;
                if (_saidResult)
                {
                    // One after the other from the foot up, the night's best in gold.
                    float come = Mathf.Clamp01((_resultSeconds - resultSeconds - (i - 1) * throwsApart) / 0.25f);
                    right = i == _bestOfNight ? session.DawnColour : cream;
                    right.a = come;
                    if (on) own = lostHour;
                }
                _rungs[i - 1].Open(_saidResult ? 1f : 0f, on);
                _rungs[i - 1].Paint(passed ? 1f : on ? _clock.Fill : 0f, passed ? session.DawnColour : Color.Lerp(own, Color.white, _flash * 0.6f),
                                    passed ? passedText : on && _saidResult ? cream : aheadText, right, on ? Color.Lerp(cream, ruleFaint, _result) : ruleFaint);
            }
            if (now == null) return;
            var at = (RectTransform)now.transform;
            // It waits at the rung it belongs to; the next one says its own.
            at.anchoredPosition = new Vector2(at.anchoredPosition.x, -Foot(_clock.Hour + 1, hours));
        }

        // The tall rung's words, and the small rungs' when the hour changes.
        private void SayNow(int hours)
        {
            var texts = session.Texts;
            int hour = _clock.Hour, shown = Mathf.RoundToInt(_climbShown);
            int left = _clock.Dawn ? shown : Mathf.Max(0, session.ThresholdAt(hour) - shown);
            bool result = _result > 0.4f && !(flow != null && flow.Retrying);
            if (hour != _saidHour || _clock.Dawn != _saidDawn || result != _saidResult)
            {
                _saidHour = hour; _saidDawn = _clock.Dawn; _saidLeft = -1; _saidResult = result;
                if (result) SayResult(hours);
                for (int i = 1; i <= _rungs.Count && !result; i++)
                {
                    bool on = i == hour, passed = i < hour;
                    _rungs[i - 1].SetTexts(on ? "" : passed ? UiText.Fill(texts.rungPassed, ("hour", i.ToString())) : Numbers.Thousands(session.HourGap(i)),
                                           on || passed || i == hour + 1 ? "" : UiText.Fill(texts.rungMult, ("mult", Numbers.Mult(session.HourMultiplierAt(i)))));   // the next hour's is with its gifts
                }
                if (hourText != null)
                {
                    hourText.text = _clock.Dawn ? texts.dawnTitle
                        : UiText.Fill(texts.hourTitle, ("hour", hour.ToString()), ("mult", Numbers.Mult(session.HourMultiplierAt(hour))));
                    hourText.color = _clock.Dawn ? session.DawnColour : Lit(hour);
                }
                bool more = !_clock.Dawn && hour < hours;
                if (gifts != null) gifts.SetActive(more);
                if (more && giftMult != null)
                {
                    giftMult.text = UiText.Fill(texts.rungMult, ("mult", Numbers.Mult(session.HourMultiplierAt(hour + 1))));
                    giftMult.color = Lit(hour + 1);
                }
            }
            if (left == _saidLeft || leftText == null) return;
            _saidLeft = left;
            string number = Numbers.Thousands(left);
            leftText.text = _clock.Dawn ? UiText.Fill(texts.scoreAtDawn, ("score", number))
                : hour < hours ? UiText.Fill(texts.leftToHour, ("left", number), ("hour", (hour + 1).ToString()))
                : UiText.Fill(texts.leftToDawn, ("left", number));
        }

        // The rungs' words in the result: every hour its best throw; the one that wasn't reached, what was missing.
        private void SayResult(int hours)
        {
            var texts = session.Texts;
            _bestOfNight = NightRanking.BestHour(session.State.Hours);
            for (int i = 1; i <= _rungs.Count; i++)
            {
                bool passed = i < _clock.Hour || _clock.Dawn;
                if (!passed && i == _clock.Hour)
                {
                    string missing = Numbers.Thousands(NightRanking.Missing(session.ThresholdAt(i), session.State.Score));
                    _rungs[i - 1].SetTexts(i < hours ? UiText.Fill(texts.resultLeftToHour, ("left", missing), ("hour", (i + 1).ToString()))
                                                     : UiText.Fill(texts.resultLeftToDawn, ("left", missing)), "");
                    continue;
                }
                int best = NightRanking.BestOf(session.State.Hours, i);
                _rungs[i - 1].SetTexts(passed ? UiText.Fill(texts.rungPassed, ("hour", i.ToString())) : Numbers.Thousands(session.HourGap(i)),
                                       !passed ? "" : best > 0 ? Numbers.Thousands(best) : texts.nothing);
            }
        }

        // The score over the ladder and the two lines under it, in the place of the night's own best.
        private void ShowResult()
        {
            float shown = _saidResult || (flow != null && flow.Retrying) ? Mathf.Clamp01(_result * 2f - 1f) : 0f;
            foreach (var text in new[] { bestLabel, bestText }) if (text != null) text.alpha = 1f - Mathf.Clamp01(_result * 2f);
            foreach (var text in new[] { scoreLabel, scoreText, throwLabel, throwText, chainLabel, chainText }) if (text != null) text.alpha = shown;
            if (dawnGift != null && dawnGift.sprite != null) dawnGift.enabled = flow == null || !flow.Won || flow.State == FlowState.Settling || flow.State == FlowState.PostRun;
            Shout();
            if (_result <= 0f) { if (ribbon != null) ribbon.alpha = 0f; return; }

            var texts = session.Texts;
            var report = flow != null ? flow.Report : null;
            bool won = _clock.Dawn;
            float counted = Mathf.Clamp01((_resultSeconds - resultSeconds * 0.5f) / countSeconds);
            int score = Mathf.RoundToInt(session.State.Score * counted * counted * (3f - 2f * counted));
            if (scoreText != null)
            {
                if (score != _saidScore) { _saidScore = score; scoreText.text = Numbers.Thousands(score); }
                scoreText.color = Fade(won ? session.DawnColour : cream, shown);
                // It lands with a small jump.
                float jump = Mathf.Clamp01((_resultSeconds - resultSeconds * 0.5f - countSeconds) / 0.3f);
                scoreText.rectTransform.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(jump * Mathf.PI));
            }
            if (scoreLabel != null) scoreLabel.text = texts.resultScore;
            if (throwLabel != null) throwLabel.text = texts.labelBestThrow;
            if (chainLabel != null) chainLabel.text = texts.labelLongestChain;
            var broken = report != null && report.Records != null ? report.Records.New : default;
            if (throwText != null)
            {
                throwText.text = session.State.BestThrowPoints > 0 ? Numbers.Thousands(session.State.BestThrowPoints) : texts.nothing;
                throwText.color = Fade(broken.BestThrow ? session.DawnColour : cream, shown);
            }
            if (chainText != null)
            {
                chainText.text = session.State.LongestChain > 0 ? Numbers.Thousands(session.State.LongestChain) : texts.nothing;
                chainText.color = Fade(broken.LongestChain ? session.DawnColour : cream, shown);
            }
            if (ribbon == null) return;
            // It's slapped on: big, then right.
            float slap = NightRanking.IsBestEver(broken) ? Mathf.Clamp01((_resultSeconds - ribbonAt) / 0.22f) : 0f;
            ribbon.alpha = slap * shown;
            ribbon.transform.localScale = Vector3.one * Mathf.Lerp(1.9f, 1f, slap * slap);
            if (ribbonText != null) ribbonText.text = texts.resultBestEver;
        }

        private void Shout()
        {
            if (shout == null) return;
            if (_clock.Dawn) { ShoutDawn(); return; }
            bool on = flow != null && flow.State == FlowState.PostRun;
            float t = on ? flow.StateSeconds : shoutSeconds;
            shout.enabled = t < shoutSeconds;
            if (!shout.enabled) return;
            shout.text = session.Texts.shoutLost;
            float up = Mathf.Clamp01(t / 0.35f);
            shout.color = Fade(lostShout, up * Mathf.Clamp01((shoutSeconds - t) / 0.3f));
            shout.rectTransform.localScale = Vector3.one * (Mathf.Lerp(0.5f, 1f, up) + 0.18f * Mathf.Sin(up * Mathf.PI));
        }

        // Under the sun in the middle of the picture, from the moment it is there until it leaves (#154).
        private void ShoutDawn()
        {
            float t = _clock.DawnSeconds - dawnShoutAt, left = flow != null ? flow.SunLeavesIn : 0f;
            shout.enabled = t > 0f && left > 0f;
            if (!shout.enabled) return;
            if (!_shoutLowered) { _shoutLowered = true; shout.rectTransform.anchoredPosition += Vector2.down * dawnShoutLower; }
            shout.text = session.Texts.shoutDawn;
            float up = Mathf.Clamp01(t / 0.35f);
            shout.color = Fade(session.DawnColour, up * Mathf.Clamp01(left / 0.3f));
            shout.rectTransform.localScale = Vector3.one * (dawnShoutScale * (Mathf.Lerp(0.5f, 1f, up) + 0.18f * Mathf.Sin(up * Mathf.PI)));
        }

        // What this dawn will open waits on its rung all night.
        private void ShowDawnGift()
        {
            if (dawnGift == null) return;
            var gifts = session.DawnGifts();
            dawnGift.sprite = gifts.Count > 0 ? gifts[0].Picture : null;
            dawnGift.enabled = dawnGift.sprite != null;
        }

        private static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        private void ShowBest()
        {
            var texts = session.Texts;
            if (bestLabel != null) bestLabel.text = texts.labelBestTonight;
            if (bestText != null) bestText.text = _bestTotal > 0 ? UiText.Fill(texts.bestResult, ("total", Numbers.Thousands(_bestTotal))) : texts.nothing;
        }

        private Color Lit(int hour) => Color.Lerp(session.HourColour(hour), Color.white, lighten);
    }
}
