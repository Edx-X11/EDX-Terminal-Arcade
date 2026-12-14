// EDX Terminal Arcade for VRChat: EDX Cartridge Maker, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//   EDX Assets > Arcade > Cartridge Maker
// Makes a new arcade game for the Game Cabinet: name it, draw its sprites on a pixel grid in the E_DX palette, and
// it writes a cartridge script you can edit (Assets/EDX Assets/My Cartridges/<Name>.cs) with your sprites in it and
// a small working game to start from: a sprite you move with the D-pad, stars to catch with A, and a score. With a
// Game Cabinet selected, the new game is added to it once Unity has compiled the script.
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using RBI.Core;

namespace RBI.Arcade
{
    public class EDXCartridgeMaker : EditorWindow
    {
        private const string Folder = "Assets/EDX Assets/My Cartridges";
        private const string PendingKey = "EDX.CartridgeMaker.Pending";
        private const int Grid = 8;

        private string _title = "STAR CATCH";
        private string _className = "StarCatch";
        private int _tickHint = 30;
        private readonly string[] _spriteNames = { "Player", "Star", "Enemy", "Extra" };
        private int[][] _sprites;
        private int _editing, _brush = 3;
        private static readonly Color32[] Palette = {
            new Color32(0x16, 0x0C, 0x12, 255), new Color32(0x24, 0x13, 0x1B, 255), new Color32(0x4A, 0x27, 0x35, 255),
            new Color32(0xE7, 0xA3, 0xAD, 255), new Color32(0xF3, 0xC1, 0xC9, 255), new Color32(0xF1, 0xDF, 0xE3, 255),
            new Color32(0x8F, 0xD6, 0xA5, 255), new Color32(0x78, 0xC2, 0xC0, 255), new Color32(0xB9, 0xA0, 0xF0, 255),
            new Color32(0xF0, 0xA3, 0x59, 255), new Color32(0xEC, 0x7A, 0x98, 255), new Color32(0x9E, 0x8C, 0x99, 255),
            new Color32(0xC4, 0x6B, 0x78, 255), new Color32(0xFA, 0xCC, 0x15, 255), new Color32(0x3B, 0x82, 0xF6, 255),
            new Color32(0xFF, 0xFF, 0xFF, 255)
        };

        [MenuItem("EDX Assets/Arcade/Cartridge Maker", false, 10)]
        public static void Open()
        {
            var w = GetWindow<EDXCartridgeMaker>("EDX Cartridge Maker");
            w.minSize = new Vector2(420, 640);
        }

        private void OnEnable()
        {
            if (_sprites != null) return;
            _sprites = new int[_spriteNames.Length][];
            for (int i = 0; i < _sprites.Length; i++) { _sprites[i] = new int[Grid * Grid]; for (int k = 0; k < Grid * Grid; k++) _sprites[i][k] = -1; }
            // a starting player (a little rose ship) and a star, so the template game works straight away
            Paint(0, "...33.../..3553../.335533./33355333/3.3553.3/...33.../..3..3../........");
            Paint(1, "...99.../...99.../99999999/.999999./..9999../.99..99./99....99/........");
            Paint(2, "..aaaa../.aaaaaa./aa0aa0aa/aaaaaaaa/aa.aa.aa/a......a/........./........");
        }

        private void Paint(int sprite, string pattern)
        {
            string[] rows = pattern.Split('/');
            for (int y = 0; y < Grid && y < rows.Length; y++)
                for (int x = 0; x < Grid && x < rows[y].Length; x++)
                {
                    char c = rows[y][x];
                    _sprites[sprite][y * Grid + x] = c >= '0' && c <= '9' ? c - '0' : (c >= 'a' && c <= 'f' ? c - 'a' + 10 : -1);
                }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Your game", EditorStyles.boldLabel);
            _title = EditorGUILayout.TextField(new GUIContent("Title", "In the cabinet's menu (the pixel font has capitals, digits and some punctuation)"), _title).ToUpperInvariant();
            _className = Regex.Replace(EditorGUILayout.TextField(new GUIContent("Script name", "Letters and digits, starting with a capital"), _className), "[^A-Za-z0-9]", "");
            _tickHint = EditorGUILayout.IntSlider(new GUIContent("Speed (moves a second)", "How often the template moves things; the cabinet ticks 30 times a second"), _tickHint, 5, 30);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sprites (8 x 8)", EditorStyles.boldLabel);
            _editing = GUILayout.Toolbar(_editing, _spriteNames);
            DrawPalette();
            DrawGrid();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Clear")) for (int k = 0; k < Grid * Grid; k++) _sprites[_editing][k] = -1;
                if (GUILayout.Button("Flip")) Flip();
            }

            EditorGUILayout.Space();
            bool valid = _className.Length > 0 && char.IsUpper(_className[0]) && _title.Length > 0;
            if (!valid) EditorGUILayout.HelpBox("Give the game a title and a script name starting with a capital letter.", MessageType.Warning);
            string path = Folder + "/" + _className + ".cs";
            if (File.Exists(path)) EditorGUILayout.HelpBox(path + " exists: making it again would replace it.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!valid))
                if (GUILayout.Button(Selection.activeGameObject != null && Selection.activeGameObject.GetComponentInParent<EDXGameCabinet>() != null
                    ? "Make the cartridge and add it to the selected cabinet" : "Make the cartridge", GUILayout.Height(34)))
                    Make(path);
        }

        private void DrawPalette()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = -1; i < 16; i++)
                {
                    Rect r = GUILayoutUtility.GetRect(20, 20, GUILayout.Width(20));
                    EditorGUI.DrawRect(r, i < 0 ? new Color(0.3f, 0.3f, 0.3f) : (Color)Palette[i]);
                    if (i < 0) GUI.Label(r, "x");
                    if (i == _brush) EditorGUI.DrawRect(new Rect(r.x, r.yMax - 3, r.width, 3), Color.white);
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { _brush = i; Event.current.Use(); }
                }
            }
        }

        private void DrawGrid()
        {
            Rect area = GUILayoutUtility.GetRect(256, 256, GUILayout.ExpandWidth(false));
            float cell = area.width / Grid;
            for (int y = 0; y < Grid; y++)
                for (int x = 0; x < Grid; x++)
                {
                    Rect r = new Rect(area.x + x * cell, area.y + y * cell, cell - 1, cell - 1);
                    int v = _sprites[_editing][y * Grid + x];
                    EditorGUI.DrawRect(r, v < 0 ? ((x + y) % 2 == 0 ? new Color(0.18f, 0.16f, 0.17f) : new Color(0.22f, 0.2f, 0.21f)) : (Color)Palette[v]);
                    Event e = Event.current;
                    if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && r.Contains(e.mousePosition))
                    {
                        _sprites[_editing][y * Grid + x] = e.button == 1 ? -1 : _brush;   // right-click rubs out
                        e.Use();
                        Repaint();
                    }
                }
        }

        private void Flip()
        {
            int[] s = _sprites[_editing];
            for (int y = 0; y < Grid; y++) for (int x = 0; x < Grid / 2; x++)
            {
                int a = y * Grid + x, b = y * Grid + Grid - 1 - x;
                int t = s[a]; s[a] = s[b]; s[b] = t;
            }
        }

        private string Pattern(int sprite)
        {
            var sb = new StringBuilder();
            for (int y = 0; y < Grid; y++)
            {
                if (y > 0) sb.Append('/');
                for (int x = 0; x < Grid; x++)
                {
                    int v = _sprites[sprite][y * Grid + x];
                    sb.Append(v < 0 ? '.' : (v < 10 ? (char)('0' + v) : (char)('a' + v - 10)));
                }
            }
            return sb.ToString();
        }

        private void Make(string path)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/EDX Assets", "My Cartridges");
            string id = Regex.Replace(_title.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            string code = Template.Replace("__CLASS__", _className).Replace("__TITLE__", _title.Replace("\"", "")).Replace("__ID__", id)
                .Replace("__EVERY__", Mathf.Max(1, 30 / _tickHint).ToString())
                .Replace("__PLAYER__", Pattern(0)).Replace("__STAR__", Pattern(1)).Replace("__ENEMY__", Pattern(2)).Replace("__EXTRA__", Pattern(3));
            File.WriteAllText(path, code.Replace("\r\n", "\n"));
            var cabinet = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<EDXGameCabinet>() : null;
            if (cabinet != null) EditorPrefs.SetString(PendingKey, _className + "|" + GlobalObjectId.GetGlobalObjectIdSlow(cabinet) + "|" + _title.Replace("|", "") + "|" + id);
            AssetDatabase.ImportAsset(path);
            AssetDatabase.Refresh();
            Debug.Log("[EDX Assets] Made " + path + (cabinet != null ? "; it joins the cabinet once Unity has compiled it." : ". Add it to a Game Cabinet's Cartridges list."));
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<MonoScript>(path));
        }

        /// After the new script compiles: add it to the cabinet that was selected.
        [InitializeOnLoadMethod]
        private static void AddPending()
        {
            string pending = EditorPrefs.GetString(PendingKey, "");
            if (pending.Length == 0) return;
            EditorApplication.delayCall += () =>
            {
                string[] parts = pending.Split('|');
                Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("RBI.Arcade.Cartridges." + parts[0])).FirstOrDefault(t => t != null);
                if (type == null) return;   // not compiled yet: try again after the next reload
                EditorPrefs.DeleteKey(PendingKey);
                GlobalObjectId gid;
                if (parts.Length < 2 || !GlobalObjectId.TryParse(parts[1], out gid)) return;
                var cabinet = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as EDXGameCabinet;
                if (cabinet == null) return;
                EDXUIKit.WhenReady("the new cartridge", new[] { type }, () =>
                {
                    Transform holder = cabinet.transform.Find("Cartridges") ?? cabinet.transform;
                    var go = new GameObject(parts[0]);
                    Undo.RegisterCreatedObjectUndo(go, "Add cartridge");
                    go.transform.SetParent(holder, false);
                    var cart = (EDXCartridge)go.AddUdonSharpComponent(type);
                    if (parts.Length >= 4) { cart.title = parts[2]; cart.id = parts[3]; EditorUtility.SetDirty(cart); }
                    var list = (cabinet.cartridges ?? new EDXCartridge[0]).ToList();
                    if (list.Count >= EDXGameCabinet.MaxGames) { Debug.LogWarning("[EDX Assets] The cabinet is full (8 games): add it to another one."); return; }
                    Undo.RecordObject(cabinet, "Add cartridge");
                    list.Add(cart);
                    cabinet.cartridges = list.ToArray();
                    EditorUtility.SetDirty(cabinet);
                    Selection.activeGameObject = go;
                    Debug.Log("[EDX Assets] Added " + parts[0] + " to " + cabinet.name + ".");
                });
            };
        }

        private const string Template = @"// __TITLE__: an arcade cartridge made with EDX Cartridge Maker. Edit it however you like.
//   D-pad: move    A: catch a star when you're on it    B: dash
// Its title and id are set on the component (Inspector). The cabinet calls _Begin for a new game, _Tick 30 times a second, and _Press for each button. Draw with screen.*:
// Clear, Pixel, Rect, Frame, Text, TextCentred and Sprite (patterns of palette digits, rows split by '/').
// Call _GameOver() when the game ends; the cabinet records the score. Rules: no List, LINQ, try/catch or static fields.
using UdonSharp;
using UnityEngine;

namespace RBI.Arcade.Cartridges
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class __CLASS__ : EDXCartridge
    {
        private const string PlayerSprite = ""__PLAYER__"";
        private const string StarSprite = ""__STAR__"";
        private const string EnemySprite = ""__ENEMY__"";
        private const string ExtraSprite = ""__EXTRA__"";
        private const int Every = __EVERY__;   // ticks between moves

        private int _px, _py, _sx, _sy, _ex, _ey, _ticks, _lives, _dash;

        public override void _Begin()
        {
            score = 0; over = false; scoreCounts = true;
            _px = 28; _py = 40; _lives = 3; _ticks = 0; _dash = 0;
            PlaceStar();
            _ex = 0; _ey = 10;
        }

        private void PlaceStar()
        {
            _sx = Roll(2, 54);
            _sy = Roll(10, 54);
        }

        public override void _Press(int button)
        {
            if (over) return;
            int step = _dash > 0 ? 6 : 3;
            if (button == ButtonLeft) _px = Mathf.Max(0, _px - step);
            else if (button == ButtonRight) _px = Mathf.Min(56, _px + step);
            else if (button == ButtonUp) _py = Mathf.Max(8, _py - step);
            else if (button == ButtonDown) _py = Mathf.Min(56, _py + step);
            else if (button == ButtonB) _dash = 30;
            else if (button == ButtonA && Near(_px, _py, _sx, _sy, 6)) { score += 10; PlaceStar(); }
        }

        public override void _Tick()
        {
            if (!over)
            {
                _ticks++;
                if (_dash > 0) _dash--;
                if (_ticks % Every == 0)
                {
                    // the enemy drifts towards you
                    _ex += _ex < _px ? 1 : (_ex > _px ? -1 : 0);
                    _ey += _ey < _py ? 1 : (_ey > _py ? -1 : 0);
                }
                if (Near(_px, _py, _ex, _ey, 5))
                {
                    _lives--;
                    _ex = _px < 32 ? 56 : 0; _ey = 10;
                    if (_lives <= 0) _GameOver();
                }
            }
            screen.Clear(screen.Palette(0));
            screen.Text(2, 1, ""SCORE "" + score, screen.Palette(3));
            screen.Text(46, 1, ""X"" + _lives, screen.Palette(10));
            screen.Sprite(_sx, _sy, StarSprite);
            screen.Sprite(_ex, _ey, EnemySprite);
            screen.Sprite(_px, _py, PlayerSprite);
        }

        private bool Near(int ax, int ay, int bx, int by, int distance)
        {
            return Mathf.Abs(ax - bx) <= distance && Mathf.Abs(ay - by) <= distance;
        }
    }
}
";
    }
}
#endif
