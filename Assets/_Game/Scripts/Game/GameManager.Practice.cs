using System.Collections;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Training board for the bomb (<see cref="Tutorials.BombPractice"/>); the star shower is used on the real level
    /// instead (<see cref="Tutorials.StarLevel"/>, GameManager.Tutorial.cs ForcedBooster).
    /// Before a level where the booster helps, the game plays a small board that can only be finished with it:
    ///  1. King Cubert sets it up and the hand walks the blob into place (forbidden tiles count as dots for that),
    ///  2. he points out the problem, the booster's button pops in, the hand taps it (and, for the bomb, the block),
    ///  3. solved: back to the real level, where a banner says the booster is unlocked.
    /// Boosters are free on a training board. Leaving it through the menu counts as seen.
    /// </summary>
    public partial class GameManager
    {
        TutorialDef m_Practice;       // the training board being played (null = none)
        int m_PracticeIndex = -1;     // its slot in the level list (the temporary slot)
        int m_PracticeReturn = -1;    // the level it stands in front of
        int m_NoPracticeFor = -1;     // the level just returned to: restarting it opens no other board
        bool m_PracticeTalked;        // the intro was told (a restart of the board skips it)
        int m_PracticeStage;          // 0 talk, 1 walk into place, 2 use the booster
        LevelData m_ShapeLevel;       // the board with its forbidden tiles turned into dots: where the hand leads
        BoosterType? m_ForcedBooster; // a tutorial makes the player use this booster now (free, board locked)
        bool m_ForcedUsed;            // ...and it has been used

        bool OnPracticeBoard
        {
            get { return m_Practice != null && m_LevelIndex == m_PracticeIndex && Levels.IsTemporary(m_LevelIndex); }
        }

        /// <summary>The level the tutorial hand plans on: the shape goal on a training board, else the level.</summary>
        LevelData GuideLevel
        {
            get { return m_Guide != null && m_Guide.guide == TutorialGoal.Shape && m_ShapeLevel != null ? m_ShapeLevel : m_Level; }
        }

        /// <summary>Training board once the booster part has started, or a booster the player has to use now: no walking.</summary>
        bool PracticeBlocksSteps()
        {
            if (m_ForcedBooster.HasValue && !m_Solved) return true;
            return OnPracticeBoard && m_PracticeStage >= 2 && !m_Solved;
        }

        /// <summary>Free: everything on a training board, and the booster a tutorial makes the player use.</summary>
        bool FreeBooster(BoosterType type)
        {
            return OnPracticeBoard || (m_ForcedBooster.HasValue && m_ForcedBooster.Value == type);
        }

        /// <summary>While a tutorial makes the player use one booster, the others don't react.</summary>
        bool ForcedBlocksBooster(BoosterType type)
        {
            return m_ForcedBooster.HasValue && m_ForcedBooster.Value != type;
        }

        /// <summary>Called first thing when a level is built: returns the training board instead when one is due.</summary>
        int PracticeRedirect(int index)
        {
            int count = Levels.Count;
            index = ((index % count) + count) % count;

            if (m_Practice != null)
            {
                if (index == m_PracticeIndex && Levels.IsTemporary(index))
                {
                    m_PracticeStage = 0;   // the board again (restart)
                    return index;
                }
                // Left through the menu (or a debug key): it is not offered again.
                Tutorials.MarkSeen(m_Practice);
                m_Practice = null;
                m_ShapeLevel = null;
                m_NoPracticeFor = index;
                return index;
            }

            if (index == m_NoPracticeFor) return index;
            m_NoPracticeFor = -1;
            if (m_Level != null && index == m_LevelIndex) return index;   // a restart: the training waits for the next level
            if (!tutorials || kingBody == null || m_Bar == null || Levels.IsTemporary(index)) return index;

            TutorialDef due = Tutorials.PracticeFor(Levels.Load(index));
            if (due == null || !due.IsPractice) return index;

            m_Practice = due;
            m_PracticeReturn = index;
            m_PracticeTalked = false;
            m_PracticeStage = 0;
            m_PracticeIndex = Levels.SetTemporary(new LevelDef(0, due.practiceRows));
            return m_PracticeIndex;
        }

        /// <summary>Booster buttons: shown once their tutorial has been seen (all of them with tutorials off).</summary>
        void ShowUnlockedBoosters(bool animate)
        {
            if (m_Bar == null) return;
            bool practice = OnPracticeBoard;
            for (int i = 0; i < Boosters.All.Length; i++)
            {
                BoosterType type = Boosters.All[i];
                bool show = practice ? m_PracticeStage >= 2 && m_Practice.booster == type : BoosterUnlocked(type);
                m_Bar.SetShown(type, show, animate);
            }
        }

        bool BoosterUnlocked(BoosterType type)
        {
            if (!tutorials || kingBody == null || !Tutorials.Enabled) return true;
            return Tutorials.Seen(Tutorials.ForBooster(type));
        }

        /// <summary>Free on a training board and when a tutorial makes the player use it.</summary>
        bool SpendBooster(BoosterType type)
        {
            if (FreeBooster(type))
            {
                if (m_ForcedBooster.HasValue) m_ForcedUsed = true;
                return true;
            }
            return Boosters.Spend(type);
        }

        // ---------------------------------------------------------------- the script

        IEnumerator PracticeRoutine()
        {
            TutorialDef def = m_Practice;
            BoosterType type = def.booster.HasValue ? def.booster.Value : BoosterType.Pop;
            m_PracticeStage = 0;
            m_ShapeLevel = ShapeGoal(m_Level);
            if (ui != null) ui.SetTitle("TRAINING");
            ShowUnlockedBoosters(false);   // none until the king brings the booster out

            yield return new WaitForSeconds(tutorialDelay);
            if (!m_PracticeTalked)
            {
                yield return Say(def.lines);
                m_PracticeTalked = true;
                if (m_Coach != null && m_Coach.Skipped)
                {
                    StartCoroutine(LeavePractice());
                    yield break;
                }
            }

            // 1. The hand walks the blob into place.
            m_PracticeStage = 1;
            if (!Rules.IsSolved(m_ShapeLevel, m_Cells)) StartGuide(def);
            while (!Rules.IsSolved(m_ShapeLevel, m_Cells))
            {
                if (m_Guide == null && !m_Coach.IsOpen && !m_Solved)
                {
                    // Went a way the hand can't lead back from (pumped too often): start the board over.
                    yield return Say(new[] { new TutorialLine("Oops, too far - again!") });
                    Restart();
                    yield break;
                }
                yield return null;
            }
            StopGuide();
            m_PracticeStage = 2;
            yield return new WaitForSeconds(0.45f);

            // 2. The problem, then the booster.
            yield return Say(def.practiceProblem);
            if (m_Bar != null)
            {
                m_Bar.SetShown(type, true, true);
                sound.Play(sound.boosterRefill);
                Haptics.Medium();
                yield return new WaitForSeconds(0.6f);
            }
            yield return Say(def.practiceUse);

            // 3. The hand shows what to tap until the board is solved.
            while (!m_Solved)
            {
                if (BrokenPractice())
                {
                    if (m_HintHand != null) m_HintHand.Hide();
                    yield return Say(new[] { new TutorialLine("Oops, that block was needed - again!") });
                    Restart();
                    yield break;
                }
                PointPractice(type);
                yield return null;
            }
            if (m_HintHand != null) m_HintHand.Hide();
        }

        IEnumerator Say(TutorialLine[] lines)
        {
            if (lines == null || lines.Length == 0) yield break;
            bool finished = false;
            Coach.Play(lines, ResolveFocus, () => finished = true);
            while (!finished) yield return null;
        }

        /// <summary>A bomb took a block that sits on a dot: the board can't be finished any more.</summary>
        bool BrokenPractice()
        {
            if (m_Aiming || m_BoosterBusy || m_Solved) return false;
            foreach (var t in m_Level.targets.Keys)
                if (!m_Cells.ContainsKey(t)) return true;
            return false;
        }

        /// <summary>The hand taps the booster's button; while the bomb is aimed, a block on a forbidden tile.</summary>
        void PointPractice(BoosterType type)
        {
            if (m_HintHand == null || m_Bar == null) return;
            if (m_BoosterBusy || (m_Coach != null && m_Coach.IsOpen))
            {
                m_HintHand.Hide();
                return;
            }

            if (m_Aiming)
            {
                Camera cam = cameraFramer != null && cameraFramer.cam != null ? cameraFramer.cam : Camera.main;
                if (cam != null && type == BoosterType.Pop)
                {
                    foreach (var c in m_Cells.Keys)
                    {
                        if (!m_Level.forbidden.Contains(c)) continue;
                        Vector3 at = m_Board.CellToWorld(c, m_Blob.height + 0.02f);
                        Vector3 step = m_Board.CellToWorld(c + Vector2Int.right, 0f) - m_Board.CellToWorld(c, 0f);
                        m_HintHand.ShowTap(cam, at, step);
                        return;
                    }
                }
                m_HintHand.Hide();
                return;
            }
            m_HintHand.ShowTap(m_Bar.ScreenPosition(type));
        }

        /// <summary>Solved: a short celebration, the king hands the booster over, back to the real level.</summary>
        IEnumerator PracticeWin()
        {
            TutorialDef def = m_Practice;
            StopGuide();
            if (m_HintHand != null) m_HintHand.Hide();

            yield return new WaitForSeconds(0.16f);
            m_Blob.Settle();
            sound.Play(sound.winSettle);
            Haptics.Heavy();
            m_Board.SetCovered(m_Covered, false);
            m_Board.Ripple(m_Head, 0.17f, 9f);
            yield return new WaitForSeconds(0.35f);

            m_Blob.Celebrate();
            sound.Play(sound.winJingle);
            Haptics.Success();
            if (fx != null) fx.Play(fx.WinBurst, m_Blob.TopCenter + Vector3.up * 0.2f);
            yield return new WaitForSeconds(0.7f);

            yield return LeavePractice();
        }

        /// <summary>Marks the training as seen and wipes back to the level it stood in front of.</summary>
        IEnumerator LeavePractice()
        {
            if (m_Practice == null) yield break;
            TutorialDef done = m_Practice;
            Tutorials.MarkSeen(m_Practice);
            m_Practice = null;
            m_ShapeLevel = null;
            int back = m_PracticeReturn;
            m_NoPracticeFor = back;

            Color wipe = theme.SurfaceColor(back);
            yield return Fade(wipe, 0f, 1f, 0.24f);
            BuildLevel(back, true);
            // No more talk: the button bounces and a banner says it is yours now.
            if (m_Bar != null && done.booster.HasValue && !string.IsNullOrEmpty(done.unlockedText))
            {
                m_Bar.Punch(done.booster.Value);
                m_Bar.Toast(done.booster.Value, Boosters.Title(done.booster.Value) + " unlocked!", done.unlockedText, 3f);
            }
            yield return Fade(wipe, 1f, 0f, 0.3f);
        }

        /// <summary>A copy of the level where the forbidden tiles are dots too: covering it all = the spot for the booster.</summary>
        static LevelData ShapeGoal(LevelData src)
        {
            var goal = new LevelData
            {
                name = src.name,
                par = 0,
                width = src.width,
                height = src.height,
                floor = (bool[,])src.floor.Clone()
            };
            goal.pumps.AddRange(src.pumps);
            foreach (var t in src.targets) goal.targets[t.Key] = t.Value;
            foreach (var f in src.forbidden) goal.targets[f] = LevelData.AnyColor;
            goal.startCells.AddRange(src.startCells);
            goal.startColors.AddRange(src.startColors);
            goal.blocks.AddRange(src.blocks);
            foreach (var l in src.loose) goal.loose[l.Key] = l.Value;
            foreach (var t in src.traps) goal.traps.Add(t);
            return goal;
        }
    }
}
