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
    public enum TutorialGoal { None, Solve, Pump, ColorPump, MovableWall, Loose, Trap, Linked, Shape }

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
        /// <summary>A booster tutorial: this button stays hidden until the tutorial brings it out.</summary>
        public BoosterType? booster;

        // ---- training board (bomb, star shower): the player has to use the booster to finish it.
        /// <summary>The training board (level text rows). Empty = a talk-only tutorial.</summary>
        public string[] practiceRows;
        /// <summary>Said once the hand has walked the blob into the spot where the booster is needed.</summary>
        public TutorialLine[] practiceProblem;
        /// <summary>Said right after the booster's button pops in.</summary>
        public TutorialLine[] practiceUse;
        /// <summary>Said when the training board is solved, before the real level comes back.</summary>
        public TutorialLine[] practiceDone;
        public bool IsPractice { get { return practiceRows != null && practiceRows.Length > 0; } }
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
            booster = BoosterType.Hint,
            lines = new[]
            {
                new TutorialLine("Stuck? My " + Gold + "light bulb" + End + " shows you the next move of the best solution.", TutorialFocus.BoosterHint),
            }
        };

        public static readonly TutorialDef BoosterStepBack = new TutorialDef
        {
            id = "booster_step_back",
            needsBoosters = true,
            booster = BoosterType.StepBack,
            lines = new[]
            {
                new TutorialLine("Made a slip? " + Gold + "Step back" + End + " takes your last move back - the move counter too, so your stars are safe.", TutorialFocus.BoosterStepBack),
            }
        };

        // The bomb and the star shower are learnt on a small training board that can only be finished with them.
        // It opens before a level with forbidden tiles (once the forbidden tiles have been explained), so the
        // booster is useful right away. Star shower first, the bomb on a later forbidden level.

        public static readonly TutorialDef StarPractice = new TutorialDef
        {
            id = "booster_star_practice",
            needsBoosters = true,
            booster = BoosterType.Clear,
            guide = TutorialGoal.Shape,
            lines = new[]
            {
                new TutorialLine("Training time! A quick new trick before the next level."),
                new TutorialLine("Pump the blob long and slide it onto the " + Coral + "dots" + End + ". " + Gold + "Follow my hand!" + End, TutorialFocus.Blob),
            },
            practiceRows = new[]
            {
                "#####",
                "#TXT#",
                "#...#",
                ">H..#",
                "#####",
            },
            practiceProblem = new[]
            {
                new TutorialLine("Oh no! A " + Grey + "forbidden tile" + End + " sits right between the dots. There's no way around it...", TutorialFocus.Forbidden),
            },
            practiceUse = new[]
            {
                new TutorialLine("...but I brought the " + Gold + "star shower" + End + "! It turns every forbidden tile into plain floor - for this level only.", TutorialFocus.BoosterClear),
                new TutorialLine("Tap it!", TutorialFocus.BoosterClear),
            },
            practiceDone = new[]
            {
                new TutorialLine("Brilliant! The star shower is yours now. Use it when a forbidden tile is in your way."),
            }
        };

        public static readonly TutorialDef BombPractice = new TutorialDef
        {
            id = "booster_bomb_practice",
            needsBoosters = true,
            booster = BoosterType.Pop,
            guide = TutorialGoal.Shape,
            lines = new[]
            {
                new TutorialLine("Training time! One more trick before the next level."),
                new TutorialLine("Pump the blob and push it into the corner. " + Gold + "Follow my hand!" + End, TutorialFocus.Blob),
            },
            practiceRows = new[]
            {
                "####",
                "#TX#",
                "#TX#",
                "#..#",
                "#HP#",
                "#^##",
            },
            practiceProblem = new[]
            {
                new TutorialLine("Hmm, too big: a pump always adds a whole layer, and now two blocks stand on " + Grey + "forbidden tiles" + End + ".", TutorialFocus.Forbidden),
            },
            practiceUse = new[]
            {
                new TutorialLine("Time for the " + Gold + "bomb" + End + "! It blows one block off your blob.", TutorialFocus.BoosterPop),
                new TutorialLine("Tap the bomb, then tap a block on a forbidden tile. Do it twice!", TutorialFocus.BoosterPop),
            },
            practiceDone = new[]
            {
                new TutorialLine("Boom! The bomb is yours now. Use it when you grew a block too many."),
            }
        };

        /// <summary>Every tutorial, for listing and resetting.</summary>
        public static readonly TutorialDef[] All =
        {
            Basics, DoublePump, Forbidden, Colour, MovableWall, Loose, Trap, Linked,
            BoosterHint, BoosterStepBack, StarPractice, BombPractice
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
                // Star shower and bomb: training boards, see PracticeFor.
            }
            return list;
        }

        /// <summary>
        /// The training board to play before this level, or null. Only before a level with forbidden tiles
        /// (that is where the star shower and the bomb help), and only once forbidden tiles have been explained.
        /// </summary>
        public static TutorialDef PracticeFor(LevelData lvl)
        {
            if (!Enabled || lvl == null || lvl.forbidden.Count == 0 || !Seen(Forbidden)) return null;
            if (!Seen(StarPractice)) return StarPractice;
            if (!Seen(BombPractice)) return BombPractice;
            return null;
        }

        /// <summary>The tutorial that brings out a booster's button.</summary>
        public static TutorialDef ForBooster(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.Hint: return BoosterHint;
                case BoosterType.StepBack: return BoosterStepBack;
                case BoosterType.Pop: return BombPractice;
                default: return StarPractice;
            }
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
