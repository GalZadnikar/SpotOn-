using UnityEditor;
using UnityEngine;

namespace ExpandPuzzle.EditorTools
{
    /// <summary>Tools > Expand Puzzle > Skin: the same switches as in the level overview. In Play mode the level is rebuilt at once.</summary>
    public static class SkinMenu
    {
        const string Root = "Tools/Expand Puzzle/Skin/";

        [MenuItem(Root + "Classic", false, 0)] static void Classic() { Skins.Skin = SkinKind.Classic; Reload(); }
        [MenuItem(Root + "Classic", true)] static bool ClassicCheck() { Menu.SetChecked(Root + "Classic", Skins.Skin == SkinKind.Classic); return true; }
        [MenuItem(Root + "Fruit", false, 1)] static void Fruit() { Skins.Skin = SkinKind.Fruit; Reload(); }
        [MenuItem(Root + "Fruit", true)] static bool FruitCheck() { Menu.SetChecked(Root + "Fruit", Skins.IsFruit); return true; }
        [MenuItem(Root + "Dreamy", false, 2)] static void Watercolor() { Skins.Skin = SkinKind.Watercolor; Reload(); }
        [MenuItem(Root + "Dreamy", true)] static bool WatercolorCheck() { Menu.SetChecked(Root + "Dreamy", Skins.IsWatercolor); return true; }

        [MenuItem(Root + "Symbols (colour-blind)", false, 3)] static void SymbolsSkin() { Skins.Skin = SkinKind.Symbols; Reload(); }
        [MenuItem(Root + "Symbols (colour-blind)", true)] static bool SymbolsCheck() { Menu.SetChecked(Root + "Symbols (colour-blind)", Skins.IsSymbols); return true; }
        [MenuItem(Root + "Mono (black and white)", false, 4)] static void MonoSkin() { Skins.Skin = SkinKind.Mono; Reload(); }
        [MenuItem(Root + "Mono (black and white)", true)] static bool MonoCheck() { Menu.SetChecked(Root + "Mono (black and white)", Skins.IsMono); return true; }

        [MenuItem(Root + "Dreamy world (board, tiles, pumps)", false, 10)] static void DreamyWorld() { Skins.DreamyWorld = !Skins.DreamyWorld; Reload(); }
        [MenuItem(Root + "Dreamy world (board, tiles, pumps)", true)] static bool DreamyWorldCheck() { Menu.SetChecked(Root + "Dreamy world (board, tiles, pumps)", Skins.DreamyWorld); return true; }

        [MenuItem(Root + "New fruit every/1 level", false, 20)] static void Every1() { SetEvery(1); }
        [MenuItem(Root + "New fruit every/1 level", true)] static bool Every1Check() { return CheckEvery("1 level", 1); }
        [MenuItem(Root + "New fruit every/3 levels", false, 21)] static void Every3() { SetEvery(3); }
        [MenuItem(Root + "New fruit every/3 levels", true)] static bool Every3Check() { return CheckEvery("3 levels", 3); }
        [MenuItem(Root + "New fruit every/5 levels", false, 22)] static void Every5() { SetEvery(5); }
        [MenuItem(Root + "New fruit every/5 levels", true)] static bool Every5Check() { return CheckEvery("5 levels", 5); }
        [MenuItem(Root + "New fruit every/10 levels", false, 23)] static void Every10() { SetEvery(10); }
        [MenuItem(Root + "New fruit every/10 levels", true)] static bool Every10Check() { return CheckEvery("10 levels", 10); }
        [MenuItem(Root + "New fruit every/20 levels", false, 24)] static void Every20() { SetEvery(20); }
        [MenuItem(Root + "New fruit every/20 levels", true)] static bool Every20Check() { return CheckEvery("20 levels", 20); }

        [MenuItem(Root + "Targets/Default", false, 40)] static void TargetsDefault() { SetTargets(TargetStyle.Default); }
        [MenuItem(Root + "Targets/Default", true)] static bool TargetsDefaultCheck() { return CheckTargets("Default", TargetStyle.Default); }
        [MenuItem(Root + "Targets/Socket (A)", false, 41)] static void TargetsSocket() { SetTargets(TargetStyle.Socket); }
        [MenuItem(Root + "Targets/Socket (A)", true)] static bool TargetsSocketCheck() { return CheckTargets("Socket (A)", TargetStyle.Socket); }
        [MenuItem(Root + "Targets/Ghost (B)", false, 42)] static void TargetsGhost() { SetTargets(TargetStyle.Ghost); }
        [MenuItem(Root + "Targets/Ghost (B)", true)] static bool TargetsGhostCheck() { return CheckTargets("Ghost (B)", TargetStyle.Ghost); }

        static void SetEvery(int n) { Skins.FruitEvery = n; Reload(); }
        static bool CheckEvery(string item, int n) { Menu.SetChecked(Root + "New fruit every/" + item, Skins.FruitEvery == n); return true; }
        static void SetTargets(TargetStyle style) { Skins.Targets = style; Reload(); }
        static bool CheckTargets(string item, TargetStyle style) { Menu.SetChecked(Root + "Targets/" + item, Skins.Targets == style); return true; }

        static void Reload()
        {
            if (!Application.isPlaying) return;
            var manager = Object.FindFirstObjectByType<GameManager>();
            if (manager != null) manager.ReloadSkin();
        }
    }
}
