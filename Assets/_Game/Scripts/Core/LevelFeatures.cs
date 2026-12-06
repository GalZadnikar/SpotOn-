using System;
using System.Collections.Generic;

namespace ExpandPuzzle
{
    /// <summary>What a level has beyond the basics (walls, pumps, marks). A level with none of these is a basic level.</summary>
    [Flags]
    public enum LevelFeature
    {
        None = 0,
        Forbidden = 1,
        MultiColor = 2,
        MovableWall = 4,
        LooseBody = 8,
        Trap = 16,
        LinkedPumps = 32
    }

    public static class LevelFeatures
    {
        /// <summary>
        /// Every feature, the common ones first. The level overview paints a level's button in the colour of its
        /// last feature in this order (the most special one) and shows the others as dots.
        /// Forbidden tiles (X) are left out on purpose: a level with them counts as basic, white (owner 2026-12-06).
        /// </summary>
        public static readonly LevelFeature[] All =
        {
            LevelFeature.MultiColor, LevelFeature.MovableWall,
            LevelFeature.LooseBody, LevelFeature.Trap, LevelFeature.LinkedPumps
        };

        public static LevelFeature Of(LevelData level)
        {
            LevelFeature f = LevelFeature.None;
            if (level == null) return f;
            if (level.forbidden.Count > 0) f |= LevelFeature.Forbidden;
            if (ColorCount(level) > 1) f |= LevelFeature.MultiColor;
            if (level.blocks.Count > 0) f |= LevelFeature.MovableWall;
            if (level.loose.Count > 0) f |= LevelFeature.LooseBody;
            if (level.traps.Count > 0) f |= LevelFeature.Trap;
            foreach (var p in level.pumps)
                if (p.link > 0) { f |= LevelFeature.LinkedPumps; break; }
            return f;
        }

        /// <summary>How many different colours the level's blob, pumps, marks and loose pieces use.</summary>
        public static int ColorCount(LevelData level)
        {
            var seen = new HashSet<int>();
            foreach (int c in level.startColors) seen.Add(c);
            foreach (var p in level.pumps) if (p.color >= 0) seen.Add(p.color);
            foreach (var t in level.targets) if (t.Value >= 0) seen.Add(t.Value);
            foreach (var l in level.loose) seen.Add(l.Value);
            return seen.Count;
        }

        /// <summary>The feature that gives the level its colour in the overview (None = a basic level).</summary>
        public static LevelFeature Main(LevelFeature features)
        {
            for (int i = All.Length - 1; i >= 0; i--)
                if ((features & All[i]) != 0) return All[i];
            return LevelFeature.None;
        }

        public static string Title(LevelFeature feature)
        {
            switch (feature)
            {
                case LevelFeature.Forbidden: return "Forbidden";
                case LevelFeature.MultiColor: return "Colours";
                case LevelFeature.MovableWall: return "Wall";
                case LevelFeature.LooseBody: return "Loose body";
                case LevelFeature.Trap: return "Trap";
                case LevelFeature.LinkedPumps: return "Linked";
                default: return "Basic";
            }
        }
    }
}
