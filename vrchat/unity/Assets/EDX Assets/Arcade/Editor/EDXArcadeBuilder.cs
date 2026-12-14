// EDX Terminal Arcade for VRChat: editor builder, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//   EDX Assets > Arcade > Create Arcade Cabinet   (also GameObject > EDX Assets > Arcade Cabinet)
// A marquee, a terminal screen with scanlines (E_DX Rose UI) and a keypad, built with E_DX Udon Core's UI kit.
// Saved as "EDX Arcade Cabinet.prefab" next to the script. Stand it on a cabinet model, or on its own.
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
    public static class EDXArcadeBuilder
    {
        private const string LayoutVersion = "1";
        private const float W = 1000f, H = 1420f;

        private static string PrefabPath()
        {
            return EDXUIKit.FolderOf(typeof(EDXArcadeCabinet), "Assets/EDX Assets/Arcade") + "/EDX Arcade Cabinet.prefab";
        }

        [MenuItem("EDX Assets/Arcade/Create Arcade Cabinet", false, 0)]
        [MenuItem("GameObject/EDX Assets/Arcade Cabinet", false, 13)]
        public static void Create()
        {
            EDXUIKit.CreateTool("the Arcade Cabinet", new Type[] { typeof(EDXArcadeCabinet) }, PrefabPath(), LayoutVersion, Build, true);
        }

        [MenuItem("EDX Assets/Arcade/Rebuild Prefab", false, 1)]
        public static void Rebuild()
        {
            EDXUIKit.WhenReady("the Arcade Cabinet", new Type[] { typeof(EDXArcadeCabinet) }, () => EDXUIKit.BuildPrefab(PrefabPath(), Build));
        }

        [MenuItem("EDX Assets/Arcade/Open arcade.etworks.xyz", false, 20)]
        public static void Site()
        {
            Application.OpenURL("https://arcade.etworks.xyz/");
        }

        private static GameObject Build(UnityEngine.SceneManagement.Scene scene)
        {
            GameObject root = EDXUIKit.Canvas(scene, "EDX Arcade Cabinet", W, H, 0.0012f);
            EDXUIKit.MarkLayout(root, LayoutVersion);
            EDXUIKit.Img(root, "Body", 0, 0, W, H, EDXUIKit.Night, true, EDXUIKit.PanelMaterial("Board", 0.05f, 0.004f, 0.5f));

            var cab = root.AddUdonSharpComponent<EDXArcadeCabinet>();
            UdonBehaviour ub = UdonSharpEditorUtility.GetBackingUdonBehaviour(cab);
            if (ub == null || ub.programSource == null)
            {
                Debug.LogError("[EDX Assets] The Arcade Cabinet's Udon program wasn't assigned. Let UdonSharp finish compiling, then try again.");
                UnityEngine.Object.DestroyImmediate(root);
                return null;
            }

            // Marquee
            var marquee = EDXUIKit.Img(root, "Marquee", 40, 36, 920, 110, EDXUIKit.Panel, false, EDXUIKit.PanelMaterial("Glow", 0.1f, 0.006f, 0.6f)).gameObject;
            EDXUIKit.Txt(marquee, "Title", 0, 0, 920, 110, "EDX TERMINAL ARCADE", 52, EDXUIKit.Rose, TextAnchor.MiddleCenter, FontStyle.Bold);

            // The screen: dark glass with moving scanlines and dark edges
            var screen = EDXUIKit.Img(root, "Screen", 40, 172, 920, 600, new Color32(0x0F, 0x08, 0x0C, 0xFF), false,
                EDXUIKit.PanelMaterial("Screen", 0.04f, 0f, 0f, 0.6f, 0.7f)).gameObject;
            cab.screenText = EDXUIKit.Txt(screen, "Text", 36, 28, 848, 470, "", 27, EDXUIKit.Ink, TextAnchor.UpperLeft, FontStyle.Normal, false);
            cab.screenText.verticalOverflow = VerticalWrapMode.Overflow;
            cab.promptText = EDXUIKit.Txt(screen, "Prompt", 36, 520, 848, 52, "", 32, EDXUIKit.Green, TextAnchor.MiddleLeft, FontStyle.Bold, false);

            Text t; Image b;
            // Games
            string[] games = { "GUESS", "HI-LO", "CODE", "MENU" };
            string[] gameEvents = { "_Guess", "_Hilo", "_Code", "_Menu" };
            for (int i = 0; i < 4; i++)
            {
                EDXUIKit.Btn(root, games[i], 40 + i * 232, 800, 224, 90, games[i], 32, ub, gameEvents[i], out t, out b);
                if (i < 3) { b.color = EDXUIKit.Rose; t.color = EDXUIKit.Night; }
            }

            // Keypad 1-9, then BACK 0 ENTER
            Material key = EDXUIKit.PanelMaterial("Key", 0.2f);
            for (int n = 1; n <= 9; n++)
            {
                int col = (n - 1) % 3, row = (n - 1) / 3;
                EDXUIKit.Btn(root, "Key " + n, 40 + col * 162, 914 + row * 112, 150, 100, n.ToString(), 44, ub, "_K" + n, out t, out b, key);
            }
            EDXUIKit.Btn(root, "Back", 40, 1250, 150, 100, "<", 40, ub, "_Back", out t, out b, key);
            EDXUIKit.Btn(root, "Key 0", 202, 1250, 150, 100, "0", 44, ub, "_K0", out t, out b, key);
            EDXUIKit.Btn(root, "Enter", 364, 1250, 150, 100, "ENTER", 28, ub, "_Enter", out t, out b, key);
            b.color = EDXUIKit.Green;
            t.color = EDXUIKit.Night;

            // Higher / lower
            EDXUIKit.Btn(root, "Higher", 560, 914, 400, 212, "HIGHER", 48, ub, "_Higher", out t, out b);
            b.color = new Color32(0x78, 0xC2, 0xC0, 0xFF);
            t.color = EDXUIKit.Night;
            EDXUIKit.Btn(root, "Lower", 560, 1138, 400, 212, "LOWER", 48, ub, "_Lower", out t, out b);
            b.color = EDXUIKit.Lilac;
            t.color = EDXUIKit.Night;

            cab.bestsText = EDXUIKit.Txt(root, "Bests", 40, 1366, 920, 40, "", 22, EDXUIKit.Dim, TextAnchor.MiddleCenter);
            EditorUtility.SetDirty(cab);
            return root;
        }
    }
}
#endif
