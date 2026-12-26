using Piglings.Definitions;
using Piglings.Events;
using UnityEditor;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The three walls' answers to their pegs (#149): straw + bomb, wood + splitter, brick + gravity. Writes the starting values
    /// into the wall assets. A wall that already has a reaction keeps its own numbers, so it is safe to run again after tuning;
    /// Back to starting values is the one that overwrites. No scene parts. The test build tool calls SetUp.
    /// </summary>
    internal static class WallComboTool
    {
        private const string Defs = "Assets/_Piglings/Definitions/";

        [MenuItem("Piglings/Walls/Give the walls their pegs")]
        private static void Menu() { SetUp(); AssetDatabase.SaveAssets(); }

        [MenuItem("Piglings/Walls/Back to starting values")]
        private static void Reset() { SetUp(overwrite: true); AssetDatabase.SaveAssets(); }

        /// <summary>How many things were missing.</summary>
        public static int SetUp(bool overwrite = false)
        {
            var spark = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Piglings/Art/FX/fx_sparkle.png");
            int problems = 0;
            if (spark == null) { Debug.LogError("walls: missing fx_sparkle.png"); problems++; }
            // Straw: the bomb's own recharge is its limit.
            problems += Give("straw", overwrite, new WallCombo
            {
                on = true, reaction = WallReaction.Burn, partner = PegEffect.Bomb, burnReach = 1f, burnPush = 0f,
                spark = spark, sparks = 14, sparkColour = new Color(1f, 0.55f, 0.15f, 1f), spreadSeconds = 0.25f, glow = 0.35f, glowSeconds = 1.2f,
                sparkMotion = new FxMotion { seconds = 0.8f, startScale = 0.8f, endScale = 0.1f, rise = 0.5f, spin = 40f },
            });
            // Wood: a wolfbot touching the needle counts, which is the point of it.
            problems += Give("wood", overwrite, new WallCombo
            {
                on = true, reaction = WallReaction.ThrowPieces, partner = PegEffect.Splitter, anyTouch = true, maxPerChain = 4,
                pieces = 2, pieceRadius = 0.06f, pieceMass = 0.3f, pieceSpeed = 3.3f, pieceAngle = 49f, pieceSeconds = 4f,
                pieceCut = new Rect(1830f / 2400f, 456f / 640f, 46f / 2400f, 12f / 640f), pieceWidth = 0.28f,
                spark = spark, sparks = 3, sparkColour = new Color(0.85f, 0.63f, 0.4f, 0.8f), glow = 0f,
                sparkMotion = new FxMotion { seconds = 0.35f, startScale = 0.25f, endScale = 0.05f, spin = 90f },
            });
            // Brick: one a lift, the peg's own limit of lifts a chain. Two a lift swallowed everything else in the simulation.
            problems += Give("brick", overwrite, new WallCombo
            {
                on = true, reaction = WallReaction.ThrowPieces, partner = PegEffect.Gravity,
                pieces = 1, pieceRadius = 0.12f, pieceMass = 3f, pieceSpeed = 1.9f, pieceAngle = 51f, piecesRise = true, pieceSeconds = 8f,
                pieceCut = new Rect(1788f / 2400f, 453f / 640f, 122f / 2400f, 53f / 640f), pieceWidth = 0.3f,
                spark = spark, sparks = 4, sparkColour = new Color(0.87f, 0.52f, 0.34f, 0.8f), glow = 0f,
                sparkMotion = new FxMotion { seconds = 0.45f, startScale = 0.35f, endScale = 0.05f, rise = 0.15f, spin = 60f },
            });
            if (!overwrite) problems += GravelTool.SetUp();   // the trial's other half
            return problems;
        }

        private static int Give(string kind, bool overwrite, WallCombo values)
        {
            string path = $"{Defs}Slice_barn_{kind}.asset";
            var wall = AssetDatabase.LoadAssetAtPath<WallSliceDefinition>(path);
            if (wall == null) { Debug.LogError("walls: missing " + path); return 1; }
            if (!overwrite && wall.Combo.reaction != WallReaction.None) return 0;
            Undo.RecordObject(wall, "Wall combo");
            foreach (var field in typeof(WallCombo).GetFields()) field.SetValue(wall.Combo, field.GetValue(values));
            EditorUtility.SetDirty(wall);
            Debug.Log($"walls: {path} answers {values.partner} ({values.reaction}).");
            return 0;
        }
    }
}
