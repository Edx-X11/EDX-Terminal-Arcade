// EDX Terminal Arcade for VRChat: Game Cabinet builder, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//   EDX Assets > Arcade > Create Game Cabinet         every game: Tetris, Pong, Minesweeper, Mahjong
//   EDX Assets > Arcade > Ready-made > ...            one-game cabinets and a wall screen, as prefabs to drag in
// Built with E_DX Udon Core's UI kit. Prefabs are saved in Assets/EDX Assets/Arcade/Prefabs.
#if UNITY_EDITOR
using System;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VRC.Udon;
using RBI.Core;

namespace RBI.Arcade
{
    public static class EDXGameCabinetBuilder
    {
        private const string LayoutVersion = "1";
        private const string Prefabs = "Assets/EDX Assets/Arcade/Prefabs";
        private static readonly Type[] Scripts = { typeof(EDXGameCabinet), typeof(EDXPixelScreen), typeof(EDXTetris), typeof(EDXPong), typeof(EDXMines), typeof(EDXMahjong) };

        [MenuItem("EDX Assets/Arcade/Create Game Cabinet", false, 2)]
        [MenuItem("GameObject/EDX Assets/Game Cabinet", false, 15)]
        public static void CreateAll() { Make("EDX Game Cabinet", new[] { "tetris", "pong", "mines", "mahjong" }, false); }

        [MenuItem("EDX Assets/Arcade/Ready-made/Tetris Cabinet", false, 30)]
        public static void CreateTetris() { Make("EDX Tetris Cabinet", new[] { "tetris" }, false); }

        [MenuItem("EDX Assets/Arcade/Ready-made/Pong Cabinet", false, 31)]
        public static void CreatePong() { Make("EDX Pong Cabinet", new[] { "pong" }, false); }

        [MenuItem("EDX Assets/Arcade/Ready-made/Minesweeper Cabinet", false, 32)]
        public static void CreateMines() { Make("EDX Minesweeper Cabinet", new[] { "mines" }, false); }

        [MenuItem("EDX Assets/Arcade/Ready-made/Mahjong Cabinet", false, 33)]
        public static void CreateMahjong() { Make("EDX Mahjong Cabinet", new[] { "mahjong" }, false); }

        [MenuItem("EDX Assets/Arcade/Ready-made/Wall Screen (all games)", false, 34)]
        public static void CreateWall() { Make("EDX Arcade Wall Screen", new[] { "tetris", "pong", "mines", "mahjong" }, true); }

        [MenuItem("EDX Assets/Arcade/Ready-made/Make All Prefabs", false, 50)]
        public static void MakeAll()
        {
            EDXUIKit.WhenReady("the arcade prefabs", Scripts, () =>
            {
                EnsureFolder();
                EDXUIKit.BuildPrefab(Prefabs + "/EDX Game Cabinet.prefab", s => Build(s, "EDX Game Cabinet", new[] { "tetris", "pong", "mines", "mahjong" }, false));
                EDXUIKit.BuildPrefab(Prefabs + "/EDX Tetris Cabinet.prefab", s => Build(s, "EDX Tetris Cabinet", new[] { "tetris" }, false));
                EDXUIKit.BuildPrefab(Prefabs + "/EDX Pong Cabinet.prefab", s => Build(s, "EDX Pong Cabinet", new[] { "pong" }, false));
                EDXUIKit.BuildPrefab(Prefabs + "/EDX Minesweeper Cabinet.prefab", s => Build(s, "EDX Minesweeper Cabinet", new[] { "mines" }, false));
                EDXUIKit.BuildPrefab(Prefabs + "/EDX Mahjong Cabinet.prefab", s => Build(s, "EDX Mahjong Cabinet", new[] { "mahjong" }, false));
                EDXUIKit.BuildPrefab(Prefabs + "/EDX Arcade Wall Screen.prefab", s => Build(s, "EDX Arcade Wall Screen", new[] { "tetris", "pong", "mines", "mahjong" }, true));
                var folder = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Prefabs);
                if (folder != null) EditorGUIUtility.PingObject(folder);
            });
        }

        private static void Make(string name, string[] games, bool wall)
        {
            EnsureFolder();
            EDXUIKit.CreateTool(name, Scripts, Prefabs + "/" + name + ".prefab", LayoutVersion, s => Build(s, name, games, wall), true);
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Prefabs)) AssetDatabase.CreateFolder("Assets/EDX Assets/Arcade", "Prefabs");
        }

        /// Builds a cabinet with the given games ("tetris", "pong", "mines", "mahjong"). wall: a flatter layout for walls.
        public static GameObject Build(UnityEngine.SceneManagement.Scene scene, string name, string[] games, bool wall)
        {
            float W = wall ? 1500f : 900f, H = wall ? 900f : 1360f;
            GameObject root = EDXUIKit.Canvas(scene, name, W, H, 0.0012f);
            EDXUIKit.MarkLayout(root, LayoutVersion);
            EDXUIKit.Img(root, "Body", 0, 0, W, H, EDXUIKit.Night, true, EDXUIKit.PanelMaterial("Board", 0.05f, 0.004f, 0.5f));

            var cabinet = root.AddUdonSharpComponent<EDXGameCabinet>();
            UdonBehaviour ub = UdonSharpEditorUtility.GetBackingUdonBehaviour(cabinet);
            if (ub == null || ub.programSource == null) { UnityEngine.Object.DestroyImmediate(root); return null; }

            float sx = 40, sy = wall ? 40 : 150, side = wall ? 820 : 820;
            if (!wall)
            {
                var marquee = EDXUIKit.Img(root, "Marquee", 40, 30, 820, 100, EDXUIKit.Panel, false, EDXUIKit.PanelMaterial("Glow", 0.1f, 0.006f, 0.6f)).gameObject;
                EDXUIKit.Txt(marquee, "Title", 0, 0, 820, 100, games.Length == 1 ? name.Replace("EDX ", "").Replace(" Cabinet", "").ToUpperInvariant() : "EDX ARCADE", 50, EDXUIKit.Rose, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            // the pixel screen, with scanlines laid over it
            var raw = EDXUIKit.Rect(root, "Screen", sx, sy, side, side).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var glass = EDXUIKit.Img(root, "Screen Glass", sx, sy, side, side, new Color(0f, 0f, 0f, 0.22f), false, EDXUIKit.PanelMaterial("Screen", 0.04f, 0f, 0f, 0.6f, 0.7f));
            glass.raycastTarget = false;
            var screen = root.AddUdonSharpComponent<EDXPixelScreen>();
            screen.target = raw;
            cabinet.screen = screen;

            // controls: a D-pad, A and B, and Menu
            float cx = wall ? 920 : 40, cy = wall ? 120 : 1000;
            Material key = EDXUIKit.PanelMaterial("Key", 0.2f);
            Text t; Image b;
            EDXUIKit.Btn(root, "Up", cx + 120, cy, 110, 100, "^", 50, ub, "_Up", out t, out b, key);
            EDXUIKit.Btn(root, "Left", cx, cy + 110, 110, 100, "<", 50, ub, "_Left", out t, out b, key);
            EDXUIKit.Btn(root, "Right", cx + 240, cy + 110, 110, 100, ">", 50, ub, "_Right", out t, out b, key);
            EDXUIKit.Btn(root, "Down", cx + 120, cy + 220, 110, 100, "v", 50, ub, "_Down", out t, out b, key);
            float ax = wall ? cx + 80 : 560, ay = wall ? cy + 400 : cy + 60;
            Material round = EDXUIKit.PanelMaterial("Round", 0.5f);
            EDXUIKit.Btn(root, "A", ax + 160, ay, 130, 130, "A", 56, ub, "_A", out t, out b, round);
            b.color = EDXUIKit.Rose; t.color = EDXUIKit.Night;
            EDXUIKit.Btn(root, "B", ax, ay + 60, 130, 130, "B", 56, ub, "_B", out t, out b, round);
            b.color = EDXUIKit.Lilac; t.color = EDXUIKit.Night;
            EDXUIKit.Btn(root, "Menu", wall ? cx + 120 : 600, wall ? cy + 640 : cy + 260, 170, 60, "MENU", 26, ub, "_Menu", out t, out b);

            // the cartridges, as children of the cabinet
            var holder = new GameObject("Cartridges");
            holder.transform.SetParent(root.transform, false);
            cabinet.cartridges = new EDXCartridge[games.Length];
            for (int i = 0; i < games.Length; i++)
            {
                var go = new GameObject(games[i]);
                go.transform.SetParent(holder.transform, false);
                EDXCartridge cart;
                if (games[i] == "tetris") cart = go.AddUdonSharpComponent<EDXTetris>();
                else if (games[i] == "pong") cart = go.AddUdonSharpComponent<EDXPong>();
                else if (games[i] == "mines") cart = go.AddUdonSharpComponent<EDXMines>();
                else cart = go.AddUdonSharpComponent<EDXMahjong>();
                cart.title = games[i] == "mines" ? "MINESWEEPER" : games[i].ToUpperInvariant();
                cart.id = games[i];
                cart.higherIsBetter = games[i] == "tetris" || games[i] == "pong";
                EditorUtility.SetDirty(cart);
                cabinet.cartridges[i] = cart;
            }
            EditorUtility.SetDirty(screen);
            EditorUtility.SetDirty(cabinet);
            return root;
        }
    }
}
#endif
