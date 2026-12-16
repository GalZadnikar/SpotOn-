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

    /// <summary>Learning by doing: what the player has to do before a live caption moves on to its next line.</summary>
    public enum TutorialUntil { Goal, Move, Pump }

    public struct TutorialLine
    {
        public string text;
        public TutorialFocus focus;
        /// <summary>Live captions only (see <see cref="TutorialDef.Live"/>): the line stays until this has happened.</summary>
        public TutorialUntil until;

        public TutorialLine(string text, TutorialFocus focus = TutorialFocus.None, TutorialUntil until = TutorialUntil.Goal)
        {
            this.text = text;
            this.focus = focus;
            this.until = until;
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
        public string handOver = "";   // empty: the hand simply goes away when the goal is reached
        /// <summary>A booster tutorial: this button stays hidden until the tutorial brings it out.</summary>
        public BoosterType? booster;

        // ---- training board (bomb, star shower): the player has to use the booster to finish it.
        /// <summary>The training board (level text rows). Empty = a talk-only tutorial.</summary>
        public string[] practiceRows;
        /// <summary>Said once the hand has walked the blob into the spot where the booster is needed.</summary>
        public TutorialLine[] practiceProblem;
        /// <summary>Said right after the booster's button pops in.</summary>
        public TutorialLine[] practiceUse;
        /// <summary>Shown in the booster banner ("Bomb unlocked!") when the real level comes back.</summary>
        public string unlockedText;
        public bool IsPractice { get { return practiceRows != null && practiceRows.Length > 0; } }

        /// <summary>
        /// Learn by doing: the king's lines are a caption while the hand shows the moves and the player makes them.
        /// Nothing is blocked and nothing needs a tap; a line changes when the player has done what it says.
        /// (Before, the king said "swipe" while the board was locked and a swipe only closed his bubble.)
        /// </summary>
        public bool Live { get { return guide != TutorialGoal.None && !IsPractice; } }

        // ---- booster used on the real level (star shower on the first forbidden level).
        /// <summary>After the talk the board is locked and the hand taps the booster until the player uses it (free).</summary>
        public bool forceUse;
        /// <summary>Said once the forced booster has done its work.</summary>
        public TutorialLine[] afterUse;

        /// <summary>Wait with this tutorial until the player has made a move (step back: then it can be tried at once).</summary>
        public bool afterFirstMove;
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

        // Short on purpose: one line per tutorial (two for the very first), the hand shows the rest.

        public static readonly TutorialDef Basics = new TutorialDef
        {
            id = "basics",
            lines = new[]
            {
                // Each line waits for the player to do it: slide, then pump, then finish the level.
                new TutorialLine("Hi, I'm " + Gold + KingName + End + "! " + Coral + "Swipe" + End + " to slide your blob.", TutorialFocus.Blob, TutorialUntil.Move),
                new TutorialLine("Push into the " + Coral + "pump" + End + " to grow!", TutorialFocus.Pump, TutorialUntil.Pump),
                new TutorialLine("Now cover " + Coral + "every dot" + End + "!", TutorialFocus.Target),
            },
            guide = TutorialGoal.Solve
        };

        public static readonly TutorialDef DoublePump = new TutorialDef
        {
            id = "double_pump",
            lines = new[]
            {
                new TutorialLine("Pumps side by side fire " + Coral + "together" + End + ": two layers in one push!", TutorialFocus.PumpPair),
            }
        };

        public static readonly TutorialDef Forbidden = new TutorialDef
        {
            id = "forbidden",
            lines = new[]
            {
                new TutorialLine(Grey + "Crossed tiles" + End + " are forbidden: don't finish on them!", TutorialFocus.Forbidden),
            }
        };

        public static readonly TutorialDef Colour = new TutorialDef
        {
            id = "colour",
            lines = new[]
            {
                new TutorialLine("This pump adds " + Coral + "coloured" + End + " blocks - coloured dots need them. Follow my hand!", TutorialFocus.ColorPump),
            },
            guide = TutorialGoal.ColorPump
        };

        public static readonly TutorialDef MovableWall = new TutorialDef
        {
            id = "movable_wall",
            lines = new[]
            {
                new TutorialLine("Walls with " + Gold + "yellow studs" + End + " can be dragged. Watch my hand!", TutorialFocus.MovableWall),
            },
            guide = TutorialGoal.MovableWall
        };

        public static readonly TutorialDef Loose = new TutorialDef
        {
            id = "loose_body",
            lines = new[]
            {
                new TutorialLine("Push into a " + Coral + "sleepy piece" + End + " and it joins your blob. Follow my hand!", TutorialFocus.Loose),
            },
            guide = TutorialGoal.Loose
        };

        public static readonly TutorialDef Trap = new TutorialDef
        {
            id = "trap",
            lines = new[]
            {
                new TutorialLine(Gold + "Spikes" + End + " destroy blocks that land on them - use them to cut! Follow my hand.", TutorialFocus.Trap),
            },
            guide = TutorialGoal.Trap
        };

        public static readonly TutorialDef Linked = new TutorialDef
        {
            id = "linked_pumps",
            lines = new[]
            {
                new TutorialLine(Coral + "Linked pumps" + End + " fire together. Follow my hand!", TutorialFocus.LinkedPump),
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
                new TutorialLine("Stuck? The " + Gold + "bulb" + End + " shows your next move.", TutorialFocus.BoosterHint),
            }
        };

        public static readonly TutorialDef BoosterStepBack = new TutorialDef
        {
            id = "booster_step_back",
            needsBoosters = true,
            booster = BoosterType.StepBack,
            afterFirstMove = true,
            // No talk: the arrow icon says it, and a speech bubble right after the player's first move only got
            // in the way. The button pops in with a short banner; a dead end points at it too (GameManager.DeadEnd.cs).
            lines = new TutorialLine[0],
            unlockedText = "Takes your last move back."
        };

        // Star shower: handed over on the first level with forbidden tiles and used right there (forced, free).
        // Bomb: a small training board, opened before a later level with forbidden tiles (see PracticeFor).

        public static readonly TutorialDef StarLevel = new TutorialDef
        {
            id = "booster_star_level",
            needsBoosters = true,
            booster = BoosterType.Clear,
            forceUse = true,
            lines = new[]
            {
                new TutorialLine("A gift: the " + Gold + "star shower" + End + " clears " + Grey + "forbidden tiles" + End + ". Tap it!", TutorialFocus.BoosterClear),
            }
            // no afterUse line: the tiles turning into floor says it all
        };

        public static readonly TutorialDef BombPractice = new TutorialDef
        {
            id = "booster_bomb_training",
            needsBoosters = true,
            booster = BoosterType.Pop,
            guide = TutorialGoal.Shape,
            lines = new[]
            {
                new TutorialLine("Quick training - follow my hand!", TutorialFocus.Blob),
            },
            practiceRows = new[]
            {
                "#####",
                "#TXT#",
                "#...#",
                ">H..#",
                "#####",
            },
            practiceUse = new[]
            {
                new TutorialLine("A block is on a " + Grey + "forbidden tile" + End + "! Tap the " + Gold + "bomb" + End + ", then that block.", TutorialFocus.BoosterPop),
            },
            unlockedText = "Use it when a block is where it shouldn't be."
        };

        /// <summary>Every tutorial, for listing and resetting.</summary>
        public static readonly TutorialDef[] All =
        {
            Basics, DoublePump, Forbidden, Colour, MovableWall, Loose, Trap, Linked,
            BoosterHint, BoosterStepBack, StarLevel, BombPractice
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
                // Star shower: used on the first level with forbidden tiles, right after they are explained.
                if (lvl.forbidden.Count > 0) Add(list, StarLevel);
                // Bomb: training board, see PracticeFor.
            }
            return list;
        }

        /// <summary>
        /// The training board to play before this level, or null. Only before a level with forbidden tiles
        /// (that is where the bomb helps), once forbidden tiles and the star shower have been shown.
        /// </summary>
        public static TutorialDef PracticeFor(LevelData lvl)
        {
            if (!Enabled || lvl == null || lvl.forbidden.Count == 0 || !Seen(Forbidden) || !Seen(StarLevel)) return null;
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
                default: return StarLevel;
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
