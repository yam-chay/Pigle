using System.Text;

namespace Piglings.Definitions
{
    /// <summary>
    /// The one rule for capital letters on screen (#125 / #127: the game's old font was all capitals and hid the mix).
    ///  - A board's title or a big moment is ALL CAPITALS: "THE HARVEST", "I SEE DAWN!".
    ///  - Everything else is a sentence: its first letter is a capital, the rest is small: "Best night", "To the barn".
    ///  - Words after a number or a value stay small: "+52 hits", "3 wolfbots · depth 2".
    /// Engine-free: CoreCheck holds the texts' defaults to it, and Piglings ▸ UI ▸ 4 the asset and the scene.
    /// </summary>
    public static class UiWording
    {
        /// <summary>The text by the rule. {names} and &lt;tags&gt; are left alone.</summary>
        public static string Fix(string text)
        {
            if (string.IsNullOrEmpty(text) || !HasSmall(text)) return text;
            var done = new StringBuilder(text);
            bool starts = true;                              // nothing but spaces so far, or a sentence has just ended
            for (int i = 0; i < done.Length;)
            {
                char c = done[i];
                if (c == '{' || c == '<')
                {
                    int close = text.IndexOf(c == '{' ? '}' : '>', i);
                    if (c == '{') starts = false;            // a value opens the line: what follows it stays small
                    i = close < 0 ? done.Length : close + 1;
                    continue;
                }
                if (!char.IsLetter(c))
                {
                    if (c == '.' || c == '?' || c == '!') starts = true;
                    else if (!char.IsWhiteSpace(c) && c != '"' && c != '“' && c != '‘') starts = false;
                    i++;
                    continue;
                }
                int end = i;
                bool small = false;
                while (end < done.Length && (char.IsLetter(done[end]) || ((done[end] == '\'' || done[end] == '’') && end > i))) { small |= char.IsLower(done[end]); end++; }
                bool code = !small && (end - i > 1 || c == 'I' || (end < done.Length && (done[end] == '{' || char.IsDigit(done[end]))));   // H{hour}, H1, I
                if (!code)
                {
                    done[i] = starts ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c);
                    for (int k = i + 1; k < end; k++) done[k] = char.ToLowerInvariant(done[k]);
                }
                starts = false;
                i = end;
            }
            return done.ToString();
        }

        // Outside {names} and <tags>: a text with no small letter at all is a title.
        private static bool HasSmall(string text)
        {
            int depth = 0;
            foreach (char c in text)
            {
                if (c == '{' || c == '<') depth++;
                else if (c == '}' || c == '>') depth--;
                else if (depth <= 0 && char.IsLower(c)) return true;
            }
            return false;
        }
    }
}
