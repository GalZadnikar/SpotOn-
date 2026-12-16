using System.Collections;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Dead ends: when the player has stopped for a moment and the position can no longer be finished, the game
    /// says so (a short banner) and the Step back and Restart buttons hop until the player uses one.
    /// It never restarts by itself. Testers had to work out on their own that they were stuck; the hint already
    /// knew ("No way from here"), but only when asked.
    /// The same solver as the hint does the check. On a board too open to search through it stays quiet.
    /// </summary>
    public partial class GameManager
    {
        [Header("Dead end")]
        [Tooltip("Tell the player when the level can no longer be finished from where they are.")]
        public bool deadEndNudge = true;
        [Tooltip("Seconds the player has to pause after a move before the check runs.")]
        public float deadEndDelay = 0.6f;
        [Tooltip("Positions the check may look at. More = sure on bigger boards, but a longer pause on slow phones.")]
        public int deadEndSearch = 30000;
        [Tooltip("Seconds between two hops of the Step back and Restart buttons while the player stays in the dead end.")]
        public float deadEndRepeat = 3.5f;

        Coroutine m_DeadRoutine;
        bool m_DeadEnd;    // the position now is a proven dead end
        bool m_DeadTold;   // the banner was shown for this dead end (not again on every further move inside it)

        /// <summary>True while the current position is a proven dead end.</summary>
        public bool DeadEnd { get { return m_DeadEnd; } }

        /// <summary>After every change of the board (move, wall drag, step back, booster): look again, a little later.</summary>
        void DeadEndAfterChange()
        {
            if (m_DeadRoutine != null) StopCoroutine(m_DeadRoutine);
            m_DeadRoutine = null;
            if (!deadEndNudge || m_Solved || m_Level == null || m_State == null || OnPracticeBoard)
            {
                m_DeadEnd = false;
                return;
            }
            m_DeadRoutine = StartCoroutine(DeadEndRoutine());
        }

        /// <summary>New board or solved: nothing to tell.</summary>
        void DeadEndClear()
        {
            if (m_DeadRoutine != null) StopCoroutine(m_DeadRoutine);
            m_DeadRoutine = null;
            m_DeadEnd = false;
            m_DeadTold = false;
        }

        IEnumerator DeadEndRoutine()
        {
            yield return new WaitForSecondsRealtime(deadEndDelay);
            // Not in the middle of something else: a booster in flight, a wall in the hand, the king talking,
            // a tutorial that wants a booster used, or the hand still guiding the player through a first level.
            while (m_BoosterBusy || m_Aiming || m_DragBlock >= 0 || m_ForcedBooster.HasValue || (m_Coach != null && m_Coach.Blocking))
                yield return null;
            if (m_Solved || m_Level == null) yield break;

            SolveResult result = Solver.Solve(m_Level, m_State, Mathf.Max(1000, deadEndSearch));
            if (result.solvable || !result.complete)
            {
                // Fine, or too open to be sure: say nothing.
                m_DeadEnd = false;
                m_DeadTold = false;
                m_DeadRoutine = null;
                yield break;
            }

            m_DeadEnd = true;
            if (m_Guide != null) StopGuide();   // the hand has nowhere to go from here
            bool canStepBack = m_Bar != null && m_Undo.Count > 0;
            if (canStepBack && !BoosterUnlocked(BoosterType.StepBack))
            {
                // First dead end before the step back button was handed out: this is the moment for it.
                Tutorials.MarkSeen(Tutorials.BoosterStepBack);
                ShowUnlockedBoosters(true);
                UpdateBoosterAvailability();
            }
            if (!m_DeadTold)
            {
                m_DeadTold = true;
                if (m_Bar != null)
                    m_Bar.Toast(BoosterType.StepBack, "Dead end!",
                        canStepBack ? "Step back or restart." : "Restart the level.", 3.2f);   // one short line: the banner cuts long ones
                sound.Play(sound.boosterDeny);
                Haptics.Light();
            }
            while (m_DeadEnd && !m_Solved)
            {
                if (ui == null || !ui.MenuOpen)
                {
                    if (canStepBack) m_Bar.Punch(BoosterType.StepBack);
                    if (ui != null) ui.NudgeRestart();
                }
                yield return new WaitForSecondsRealtime(Mathf.Max(1f, deadEndRepeat));
            }
            m_DeadRoutine = null;
        }
    }
}
