using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>What a tutorial line points at. The game turns it into a spot on the screen.</summary>
    public enum TutorialFocus
    {
        None, Blob, Pump, PumpPair, Target, Forbidden, ColorPump, ColorTarget,
        MovableWall, Loose, Trap, LinkedPump,
        BoosterHint, BoosterStepBack, BoosterPop, BoosterClear,
        MenuButton, StarTotal
    }

    /// <summary>
    /// After the talk, the hand plays the level with the player ("follow my hand") until this happens;
    /// then the king lets them finish on their own.
    /// </summary>
    public enum TutorialGoal { None, Solve, Pump, ColorPump, MovableWall, Loose, Trap, Linked }

    public struct TutorialLine
    {
        public string text;
        public TutorialFocus focus;

        public TutorialLine(string text, TutorialFocus focus = TutorialFocus.None)
        {
            this.text = text;
            this.focus = focus;
        }
    }

    public class TutorialDef
    {
        /// <summary>Saved once seen, so each tutorial plays once per player.</summary>
        public string id;
        public TutorialLine[] lines;
        /// <summary>Booster tutorials only make sense when the booster bar is on screen.</summary>
        public bool needsBoosters;
        /// <summary>Learn by doing: the hand guides the player's moves until this goal is reached.</summary>
        public TutorialGoal guide;
        /// <summary>Said when the goal is reached and the level is not solved yet.</summary>
        public string handOver = "You've got it! Now finish the level on your own.";
    }

    /// <summary>
    /// One short tutorial per game feature and per booster, told by King Cubert, the crowned square.
    /// Each plays the first time a level has the thing it explains (boosters: at a fixed early level).
    /// </summary>
    public static class Tutorials
    {
        const string Key = "ExpandPuzzle.Tutorial.";
        const string EnabledKey = "ExpandPuzzle.TutorialsOn";

        public const string KingName = "King Cubert";

        // Words that matter get the colour they have on the board.
        const string Coral = "<color=#E8574C>";
        const string Grey = "<color=#5D6B76>";
        const string Gold = "<color=#E09A12>";
        const string End = "</color>";

        public static readonly TutorialDef Basics = new TutorialDef
        {
            id = "basics",
            lines = new[]
            {
                new TutorialLine("Hello! I'm " + Gold + KingName + End + ", ruler of all things square. Let me show you around!"),
                new TutorialLine("This squishy fellow is your blob. " + Coral + "Swipe" + End + " to slide it one tile at a time.", TutorialFocus.Blob),
                new TutorialLine("That's a " + Coral + "pump" + End + ". Walk onto the tile in front of it, then push into it...", TutorialFocus.Pump),
                new TutorialLine("...and your blob grows one whole layer in the direction the pump blows!", TutorialFocus.Pump),
                new TutorialLine("Cover every tile with a " + Coral + "dot" + End + " to win. Fewer moves earn more stars!", TutorialFocus.Target),
                new TutorialLine("Your turn! " + Gold + "Follow my hand" + End + " and I'll walk you through it."),
            },
            guide = TutorialGoal.Solve
        };

        public static readonly TutorialDef Hud = new TutorialDef
        {
            id = "hud_menu_stars",
            lines = new[]
            {
                new TutorialLine("Every star you earn lands in your " + Gold + "star total" + End + ". Compare it with your friends!", TutorialFocus.StarTotal),
                new TutorialLine("Tap the " + Coral + "menu" + End + " to see every level and replay any of them for more stars.", TutorialFocus.MenuButton),
            }
        };

        public static readonly TutorialDef DoublePump = new TutorialDef
        {
            id = "double_pump",
            lines = new[]
            {
                new TutorialLine("Pumps side by side! Touch both nozzles at once and push...", TutorialFocus.PumpPair),
                new TutorialLine("...and " + Coral + "both fire" + End + ": two layers in a single push. Use it - or avoid it!", TutorialFocus.PumpPair),
            }
        };

        public static readonly TutorialDef Forbidden = new TutorialDef
        {
            id = "forbidden",
            lines = new[]
            {
                new TutorialLine("See the " + Grey + "grey tiles with a cross" + End + "? Those are forbidden.", TutorialFocus.Forbidden),
                new TutorialLine("Your blob may cross them, but must not cover any of them when you finish. Bigger is not always better!", TutorialFocus.Forbidden),
            }
        };

        public static readonly TutorialDef Colour = new TutorialDef
        {
            id = "colour",
            lines = new[]
            {
                new TutorialLine("Ooh, a " + Coral + "coloured pump" + End + "! Every cell it adds comes out in its colour.", TutorialFocus.ColorPump),
                new TutorialLine("Coloured dots only count when a cell of " + Coral + "the same colour" + End + " sits on them.", TutorialFocus.ColorTarget),
                new TutorialLine("Let me show you - follow my hand!"),
            },
            guide = TutorialGoal.ColorPump
        };

        public static readonly TutorialDef MovableWall = new TutorialDef
        {
            id = "movable_wall",
            lines = new[]
            {
                new TutorialLine("The wall with " + Gold + "yellow studs" + End + " can move! Drag it with your finger.", TutorialFocus.MovableWall),
                new TutorialLine("Park it where growth should stop. Each drag costs one move.", TutorialFocus.MovableWall),
                new TutorialLine("Watch my hand, then drag it yourself!"),
            },
            guide = TutorialGoal.MovableWall
        };

        public static readonly TutorialDef Loose = new TutorialDef
        {
            id = "loose_body",
            lines = new[]
            {
                new TutorialLine("A sleepy blob piece! Push into it and it " + Coral + "joins your blob" + End + ".", TutorialFocus.Loose),
                new TutorialLine("Your blob stays where it is on that move - only the new piece is added. Which side you push from decides the shape.", TutorialFocus.Loose),
                new TutorialLine("Follow my hand and pick it up!"),
            },
            guide = TutorialGoal.Loose
        };

        public static readonly TutorialDef Trap = new TutorialDef
        {
            id = "trap",
            lines = new[]
            {
                new TutorialLine("Careful - a " + Gold + "spike trap" + End + "! Any blob cell that lands on it is destroyed.", TutorialFocus.Trap),
                new TutorialLine("It " + Coral + "stays armed" + End + ", so drag your shape across it to carve away exactly the part you don't need.", TutorialFocus.Trap),
                new TutorialLine("Don't worry, it will never take your whole blob.", TutorialFocus.Trap),
                new TutorialLine("Follow my hand and let the trap do the cutting!"),
            },
            guide = TutorialGoal.Trap
        };

        public static readonly TutorialDef Linked = new TutorialDef
        {
            id = "linked_pumps",
            lines = new[]
            {
                new TutorialLine("These pumps share a " + Coral + "coloured collar and hose" + End + ": they are linked!", TutorialFocus.LinkedPump),
                new TutorialLine("Push into one and every linked pump fires too, each growing its own way.", TutorialFocus.LinkedPump),
                new TutorialLine("Follow my hand and try it!"),
            },
            guide = TutorialGoal.Linked
        };

        public static readonly TutorialDef BoosterHint = new TutorialDef
        {
            id = "booster_hint",
            needsBoosters = true,
            lines = new[]
            {
                new TutorialLine("Stuck? My " + Gold + "light bulb" + End + " shows you the next move of the best solution.", TutorialFocus.BoosterHint),
            }
        };

        public static readonly TutorialDef BoosterStepBack = new TutorialDef
        {
            id = "booster_step_back",
            needsBoosters = true,
            lines = new[]
            {
                new TutorialLine("Made a slip? " + Gold + "Step back" + End + " takes your last move back - the move counter too, so your stars are safe.", TutorialFocus.BoosterStepBack),
            }
        };

        public static readonly TutorialDef BoosterPop = new TutorialDef
        {
            id = "booster_bomb",
            needsBoosters = true,
            lines = new[]
            {
                new TutorialLine("The " + Gold + "bomb" + End + " blows one block off your blob.", TutorialFocus.BoosterPop),
                new TutorialLine("Tap it, then tap the block you want gone. Handy when you grew one too many!", TutorialFocus.Blob),
            }
        };

        public static readonly TutorialDef BoosterClear = new TutorialDef
        {
            id = "booster_star_shower",
            needsBoosters = true,
            lines = new[]
            {
                new TutorialLine("The " + Gold + "star shower" + End + " turns every forbidden tile into plain floor - for this level only.", TutorialFocus.BoosterClear),
            }
        };

        /// <summary>Every tutorial, for listing and resetting.</summary>
        public static readonly TutorialDef[] All =
        {
            Basics, Hud, DoublePump, Forbidden, Colour, MovableWall, Loose, Trap, Linked,
            BoosterHint, BoosterStepBack, BoosterPop, BoosterClear
        };

        /// <summary>Player setting: tutorials on or off.</summary>
        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt(EnabledKey, 1) == 1; }
            set { PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Seen(TutorialDef t)
        {
            return PlayerPrefs.GetInt(Key + t.id, 0) == 1;
        }

        public static void MarkSeen(TutorialDef t)
        {
            PlayerPrefs.SetInt(Key + t.id, 1);
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            foreach (var t in All) PlayerPrefs.DeleteKey(Key + t.id);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// The tutorials this level should play, features first, then boosters. Already-seen ones are left out.
        /// </summary>
        /// <param name="baseNumber">1-based number in the campaign, or 0 for a level of another section.</param>
        public static List<TutorialDef> For(LevelData lvl, int baseNumber, bool boosters)
        {
            var list = new List<TutorialDef>();
            if (!Enabled || lvl == null) return list;

            if (lvl.pumps.Count > 0) Add(list, Basics);
            if (baseNumber >= 2) Add(list, Hud);
            if (PumpPair(lvl, out _, out _)) Add(list, DoublePump);
            if (lvl.forbidden.Count > 0) Add(list, Forbidden);
            if (FirstColorPump(lvl) >= 0) Add(list, Colour);
            if (lvl.blocks.Count > 0) Add(list, MovableWall);
            if (lvl.loose.Count > 0) Add(list, Loose);
            if (lvl.traps.Count > 0) Add(list, Trap);
            if (FirstLinkedPump(lvl) >= 0) Add(list, Linked);

            if (boosters)
            {
                // Campaign levels introduce the boosters one by one; any later level catches up on missed ones.
                bool late = baseNumber == 0 || baseNumber >= 6;
                if (baseNumber >= 2 || late) Add(list, BoosterHint);
                if (baseNumber >= 3 || late) Add(list, BoosterStepBack);
                if (lvl.forbidden.Count > 0 || late) Add(list, BoosterClear);
                if (baseNumber >= 5 || late) Add(list, BoosterPop);
            }
            return list;
        }

        static void Add(List<TutorialDef> list, TutorialDef t)
        {
            if (!Seen(t) && !list.Contains(t)) list.Add(t);
        }

        /// <summary>Two pumps that blow the same way with nozzles side by side: one push presses both.</summary>
        public static bool PumpPair(LevelData lvl, out int a, out int b)
        {
            for (int i = 0; i < lvl.pumps.Count; i++)
                for (int j = i + 1; j < lvl.pumps.Count; j++)
                {
                    PumpData p = lvl.pumps[i], q = lvl.pumps[j];
                    if (p.dir != q.dir) continue;
                    Vector2Int d = q.Nozzle - p.Nozzle;
                    if (Mathf.Abs(d.x) + Mathf.Abs(d.y) == 1 && d != p.dir && d != -p.dir)
                    {
                        a = i; b = j;
                        return true;
                    }
                }
            a = b = -1;
            return false;
        }

        public static int FirstColorPump(LevelData lvl)
        {
            for (int i = 0; i < lvl.pumps.Count; i++)
                if (lvl.pumps[i].color > 0) return i;   // colour 0 is the blob's own colour: nothing new to explain
            return -1;
        }

        public static int FirstLinkedPump(LevelData lvl)
        {
            for (int i = 0; i < lvl.pumps.Count; i++)
                if (Rules.IsLinked(lvl, i)) return i;
            return -1;
        }
    }
}
