using System.Collections.Generic;
using UnityEngine;

namespace Piglings.Definitions
{
    /// <summary>
    /// The little wooden tags (#162): every word on them, and how long a hand rests before one comes out. One line for each thing: a title in
    /// capitals and one short sentence that says what it does for the player. {names} are filled in by the game: {night} {hour} {mult} {name}.
    /// Piglings ▸ UI ▸ Set up the tooltips makes it from TipTable and only adds what is missing: words changed here stay.
    /// </summary>
    [CreateAssetMenu(menuName = "Piglings/Tips", fileName = "Tips")]
    public sealed class TipsDefinition : ScriptableObject
    {
        [System.Serializable]
        public struct Words
        {
            [Tooltip("What the code calls the thing. Don't rename it.")]
            public string id;
            public string title;
            [TextArea(1, 3)] public string line;
        }

        [Header("When (seconds)")]
        [Tooltip("The mouse rests on a thing this long.")]
        [Min(0.1f)] public float restSeconds = 1.5f;
        [Tooltip("A finger is held on it this long. Then that touch does nothing else.")]
        [Min(0.2f)] public float holdSeconds = 0.5f;
        [Tooltip("One has just been out: the next thing's comes after this rest, for the time below.")]
        [Min(0f)] public float nextSeconds = 0.2f;
        [Min(0f)] public float nextFor = 0.8f;
        [Tooltip("After the finger has lifted, the tag stays this long. A tap hides it.")]
        [Min(0f)] public float staySeconds = 5f;

        [Header("The words")]
        [SerializeField] private List<Words> tips = new List<Words>();

        [Header("The TIPS sign in the barn")]
        public string signTitle = "TIPS";
        public string signOn = "ON";
        public string signOff = "OFF";

        /// <summary>False = no words for it, so no tag.</summary>
        public bool TryFind(string id, out string title, out string line)
        {
            foreach (var one in tips)
            {
                if (one.id != id) continue;
                title = one.title; line = one.line;
                return !string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(line);
            }
            title = line = null;
            return false;
        }
    }
}
