using System.Linq;
using Piglings.Definitions;
using Piglings.Presentation;
using Piglings.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Piglings.EditorTools
{
    /// <summary>
    /// The loop without buttons (#148), in one click:
    ///   Piglings ▸ Night ▸ Set up the loop without buttons
    /// It makes one root, "Night loop", with the cord and its moon, the floating arrow and its keys, and the night's sign, and wires them to the
    /// scene. The old day buttons and the night label are switched off, not deleted. Run it after the barn tool and the night board tool (Test
    /// build ▸ Set up open scene does): they make the drum, the moon, the stars and the ladder it is wired to.
    /// Safe to run again: what's already there keeps its tuning and only its references are set again. One Undo step. It doesn't save the scene.
    /// </summary>
    internal static class NightLoopTool
    {
        private const string Step = "Loop without buttons";
        private const string RootName = "Night loop";
        private const string Art = "Assets/_Piglings/Art/", Defs = "Assets/_Piglings/Definitions/";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // The barn as it's drawn: the doorway is 1.93 wide and 2.26 high. Left of the drum, over the pig: the wall right of the drum is kept free.
        private static readonly Vector3 CordPlace = new Vector3(-0.79f, 2.27f, 0f);

        private static int _missing;

        [MenuItem("Piglings/Night/Set up the loop without buttons")]
        private static void Menu() => SetUp();

        /// <summary>False if something is missing (said in the console).</summary>
        public static bool SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("night loop: leave Play mode first."); return false; }
            _missing = 0;
            var scene = EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T One<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

            var session = One<NightSession>();
            var flow = One<NightFlow>();
            var interaction = One<BarnInteraction>();
            var director = One<CameraDirector>();
            var moon = One<NightMoon>();
            var stars = One<HourStarsView>();
            if (session == null || flow == null || interaction == null || director == null || moon == null || stars == null)
            {
                Debug.LogError("night loop: this scene needs the NightSession, NightFlow, BarnInteraction, CameraDirector, NightMoon and HourStarsView (open TestNight, " +
                               "and run Piglings ▸ Barn ▸ Add barn hub pickers and Piglings ▸ Night ▸ Set up the board and the stars first).");
                return false;
            }
            var cam = director.GetComponent<Camera>();
            var unlit = Need(AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial), UnlitMaterial);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Step);
            int group = Undo.GetCurrentGroup();

            var root = roots.FirstOrDefault(r => r.name == RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, Step);
            }

            // ---------- in the barn: the cord ----------
            var cord = Part<MoonCordView>(root.transform, "Moon cord", CordPlace);
            Set(cord, ("interaction", interaction), ("moonSprite", Picture("UI/sky_moon")), ("material", unlit));
            Set(interaction, ("cord", cord.transform));

            // ---------- the arrow and the keys ----------
            var touch = Part<WorldTouch>(root.transform, "Way arrow", Vector3.zero);
            Set(touch, ("flow", flow), ("interaction", interaction), ("moon", moon), ("cam", cam));
            var arrow = touch.GetComponent<FloatingArrowView>();
            if (arrow == null) arrow = Undo.AddComponent<FloatingArrowView>(touch.gameObject);
            Set(arrow, ("touch", touch), ("material", unlit));

            // ---------- the sign ----------
            var sign = Part<NightSignBoard>(root.transform, "Night sign", Vector3.zero);
            Set(sign, ("session", session), ("flow", flow), ("moon", moon), ("material", unlit));

            // ---------- the moon: how long it's held, and where it goes as the night falls ----------
            Set(moon, ("sky", Need(AssetDatabase.LoadAssetAtPath<NightSkyDefinition>(Defs + "NightSky.asset"), Defs + "NightSky.asset")));
            var moonView = One<NightMoonView>();
            if (moonView != null) Set(moonView, ("stars", stars)); else Need<Object>(null, "the scene's NightMoonView");

            // ---------- what it replaces: off, not deleted ----------
            var buttons = One<FlowButtons>();
            if (buttons != null)
            {
                foreach (var field in new[] { "startNight", "tower", "backToBarn" }) Off(Behind(buttons, field));
                Off(buttons);
            }
            var label = One<NightSignView>();
            if (label != null)
            {
                Off(Behind(label, "panel"));
                Off(Behind(label, "label"));
                Off(label);
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (_missing == 0) Debug.Log("night loop: the cord, the arrow, the sign and the held moon are set; the old day buttons are off. Look, then save the scene.");
            else Debug.LogError($"night loop: {_missing} thing(s) missing, see the errors above. Put them right and run this again.");
            return _missing == 0;
        }

        // ---------- pieces ----------

        // The part by its name under the root. A new one stands at its place; one that's there stays where it was put.
        private static T Part<T>(Transform root, string name, Vector3 place) where T : Component
        {
            var at = root.Find(name);
            if (at == null)
            {
                var go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, Step);
                go.transform.SetParent(root, false);
                go.transform.position = place;
                at = go.transform;
            }
            var part = at.GetComponent<T>();
            return part != null ? part : Undo.AddComponent<T>(at.gameObject);
        }

        private static Sprite Picture(string name) => Need(AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}{name}.png"), $"{Art}{name}.png");

        private static T Need<T>(T thing, string what) where T : Object
        {
            if (thing != null) return thing;
            Debug.LogError("night loop: missing " + what);
            _missing++;
            return null;
        }

        // What a field of a component points at, as a GameObject.
        private static GameObject Behind(Object target, string field)
        {
            var p = new SerializedObject(target).FindProperty(field);
            if (p == null) { Debug.LogError($"night loop: {target.GetType().Name} has no field '{field}'"); _missing++; return null; }
            var value = p.objectReferenceValue;
            return value is Component c ? c.gameObject : value as GameObject;
        }

        private static void Off(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            Undo.RecordObject(go, Step);
            go.SetActive(false);
        }

        private static void Off(Behaviour part)
        {
            if (part == null || !part.enabled) return;
            Undo.RecordObject(part, Step);
            part.enabled = false;
        }

        private static void Set(Object target, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"night loop: {target.GetType().Name} has no field '{field}'"); _missing++; continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedProperties();
        }
    }
}
