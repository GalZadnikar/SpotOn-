namespace ExpandPuzzle
{
    /// <summary>
    /// Skins: the player picks one in the shop (GameUI.Menus.cs: Classic / Fruit / Dreamy); a change rebuilds the level
    /// being played straight away. "New look every" (N levels; fruits and dreamy colours move on together) is a testing
    /// option behind the DEBUG button. Targets are Ghost (owner's pick); the other two looks are still in
    /// Tools > Expand Puzzle > Skin > Targets. The same switches are in Tools > Expand Puzzle > Skin.
    /// </summary>
    public partial class GameManager
    {
        void SetupSkins()
        {
            if (ui == null) return;
            ui.AddDebugChoice("New look every", () => Skins.FruitEvery == 1 ? "LEVEL" : Skins.FruitEvery + " LEVELS",
                () => { Skins.NextEvery(); ReloadSkin(); });
            // Dreamy skin: painted board, tiles and pumps, or the normal ones under the dreamy blob.
            ui.AddDebugToggle("Dreamy world", () => Skins.DreamyWorld, () => { Skins.DreamyWorld = !Skins.DreamyWorld; if (Skins.IsWatercolor) ReloadSkin(); });
        }

        /// <summary>Rebuilds the current level in the new look (the level starts over).</summary>
        public void ReloadSkin()
        {
            if (m_Level == null) return;
            LoadLevel(m_LevelIndex, true);
        }

        /// <summary>Shop: a pack of boosters was added (free for now).</summary>
        void OnBoosterBought(BoosterType type)
        {
            sound.Play(sound.boosterRefill);
            Haptics.Light();
            if (m_Bar != null && m_Bar.IsShown(type)) m_Bar.Punch(type);
        }
    }
}
