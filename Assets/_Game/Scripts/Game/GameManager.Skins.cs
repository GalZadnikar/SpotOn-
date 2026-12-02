namespace ExpandPuzzle
{
    /// <summary>
    /// Skin switches in the level overview: Skin (classic / fruit) and New fruit every (N levels). Targets are
    /// Ghost now (owner's pick); the other two looks are still in Tools > Expand Puzzle > Skin > Targets. A change rebuilds the level being played straight away.
    /// The same switches are in Tools > Expand Puzzle > Skin.
    /// </summary>
    public partial class GameManager
    {
        void SetupSkins()
        {
            if (ui == null) return;
            ui.AddPickerChoice("Skin", () => Skins.IsFruit ? "FRUIT" : "CLASSIC", () => { Skins.NextSkin(); ReloadSkin(); });
            ui.AddPickerChoice("New fruit every", () => Skins.FruitEvery == 1 ? "LEVEL" : Skins.FruitEvery + " LEVELS",
                () => { Skins.NextEvery(); ReloadSkin(); });
        }

        /// <summary>Rebuilds the current level in the new look (the level starts over).</summary>
        public void ReloadSkin()
        {
            if (m_Level == null) return;
            LoadLevel(m_LevelIndex, true);
        }
    }
}
