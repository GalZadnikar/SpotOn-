using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Tutorials: the first time a level has a feature (or reaches a booster's level), King Cubert
    /// explains it and points at it. See <see cref="Tutorials"/> for the texts and <see cref="TutorialCoach"/> for the look.
    /// </summary>
    public partial class GameManager
    {
        [Header("Tutorials (King Cubert)")]
        [Tooltip("Off = never show tutorials (the player can also switch them off in the level overview).")]
        public bool tutorials = true;
        public Sprite kingBody;
        public Sprite kingEyes;
        public Sprite kingEyesClosed;
        public Sprite kingCrown;
        [Tooltip("Pulsing ring around what the king is talking about.")]
        public Sprite tutorialRing;
        [Tooltip("Speech bubble prefab from Lively Chat Bubbles (ChatBubbleWhite).")]
        public GameObject chatBubblePrefab;
        [Tooltip("Short blip while the king talks (Lively Chat Bubbles' chat.wav).")]
        public AudioClip kingVoice;
        [Tooltip("Seconds after a level appears before the king starts talking.")]
        public float tutorialDelay = 0.8f;

        TutorialCoach m_Coach;
        Coroutine m_TutorialRoutine;
        TutorialDef m_Guide;   // learn by doing: the hand guides the moves until this tutorial's goal is reached

        void SetupTutorials()
        {
            if (ui == null) return;
            ui.AddDebugToggle("Tutorials", () => Tutorials.Enabled, () => Tutorials.Enabled = !Tutorials.Enabled);
            ui.AddDebugToggle("Replay all tutorials", () => false, () => { Tutorials.ResetAll(); Tutorials.Enabled = true; });
        }

        TutorialCoach Coach
        {
            get
            {
                if (m_Coach == null)
                {
                    m_Coach = TutorialCoach.Create(new TutorialCoach.Look
                    {
                        body = kingBody, eyes = kingEyes, eyesClosed = kingEyesClosed, crown = kingCrown,
                        ring = tutorialRing, hand = hintHandSprite, bubblePrefab = chatBubblePrefab,
                        font = ui != null ? ui.font : null, titleFont = ui != null ? ui.titleFont : null, voice = kingVoice
                    });
                }
                return m_Coach;
            }
        }

        /// <summary>True while the king talks: the board takes no swipes or drags then.</summary>
        bool TutorialBlocksInput()
        {
            if (m_Coach == null || !m_Coach.Blocking) return false;   // a live caption (learn by doing) blocks nothing
            Vector2Int dir;
            bool isRepeat;
            input.TryGetStep(out dir, out isRepeat);   // swallow the swipe that tapped the bubble away
            return true;
        }

        void TutorialsAfterLevelBuilt()
        {
            if (m_TutorialRoutine != null) StopCoroutine(m_TutorialRoutine);
            m_TutorialRoutine = null;
            if (m_Coach != null && m_Coach.IsOpen) m_Coach.Abort();
            m_Guide = null;
            m_ForcedBooster = null;
            m_ForcedUsed = false;
            if (!tutorials || kingBody == null) return;

            // A training board (star shower, bomb) runs its own script: GameManager.Practice.cs.
            if (OnPracticeBoard) { m_TutorialRoutine = StartCoroutine(PracticeRoutine()); return; }

            bool isBase = Levels.SectionOf(m_LevelIndex) == Levels.BaseSection;
            int baseNumber = isBase && !Levels.IsTemporary(m_LevelIndex) ? Levels.NumberInSection(m_LevelIndex) : 0;
            List<TutorialDef> queue = Tutorials.For(m_Level, baseNumber, m_Bar != null);
            // No chains of talks: the level's own new things, plus at most one booster. A booster that is
            // used right here (star shower on the first forbidden level) belongs to the level and stays;
            // a talk-only booster waits for a level with nothing else to explain (its button stays hidden).
            List<TutorialDef> features = queue.FindAll(t => !t.needsBoosters);
            List<TutorialDef> boosterTalks = queue.FindAll(t => t.needsBoosters);
            TutorialDef forced = boosterTalks.Find(t => t.forceUse);
            queue = features;
            if (forced != null) queue.Add(forced);
            else if (features.Count == 0 && boosterTalks.Count > 0) queue.Add(boosterTalks[0]);
            if (queue.Count > 0) m_TutorialRoutine = StartCoroutine(TutorialRoutine(queue));
        }

        IEnumerator TutorialRoutine(List<TutorialDef> queue)
        {
            // Talks first, the one that ends in "follow my hand" last, so the hand can start right after it.
            // Tutorials that wait for the player's first move (step back) come after all of them.
            var later = queue.FindAll(t => t.afterFirstMove);
            var talks = queue.FindAll(t => t.guide == TutorialGoal.None && !t.afterFirstMove);
            talks.AddRange(queue.FindAll(t => t.guide != TutorialGoal.None && !t.afterFirstMove));
            queue = talks;
            TutorialDef guide = null;
            bool skipped = false;

            yield return new WaitForSeconds(tutorialDelay);
            for (int i = 0; i < queue.Count; i++)
            {
                // Learn by doing: no talk to tap through. The caption and the hand start together below.
                if (queue[i].Live) { guide = queue[i]; continue; }
                yield return PlayTutorial(queue[i]);
                if (m_Coach != null && m_Coach.Skipped)
                {
                    // Skip ends this level's tutorials; they all count as seen.
                    for (int j = i + 1; j < queue.Count; j++) Tutorials.MarkSeen(queue[j]);
                    foreach (var t in later) Tutorials.MarkSeen(t);
                    skipped = true;
                    break;
                }
                if (queue[i].forceUse)
                {
                    yield return ForcedBooster(queue[i]);
                    if (m_Solved) break;
                }
                yield return new WaitForSeconds(0.25f);
            }
            ShowUnlockedBoosters(true);   // skipped booster tutorials count as seen: their buttons come out too
            if (guide != null && !m_Solved) StartGuide(guide);

            // Step back: only once there is a move to take back, so the player can try it right away.
            if (!skipped && later.Count > 0)
            {
                while (!m_Solved && (m_Moves == 0 || m_Guide != null || m_BoosterBusy || m_Aiming || (m_Coach != null && m_Coach.IsOpen)))
                    yield return null;
                later.RemoveAll(Tutorials.Seen);   // a dead end may have brought the button out already
                if (!m_Solved)
                {
                    yield return new WaitForSeconds(0.35f);
                    for (int i = 0; i < later.Count && !m_Solved; i++)
                    {
                        yield return PlayTutorial(later[i]);
                        if (m_Coach != null && m_Coach.Skipped)
                        {
                            for (int j = i + 1; j < later.Count; j++) Tutorials.MarkSeen(later[j]);
                            break;
                        }
                    }
                    ShowUnlockedBoosters(true);
                }
            }
            m_TutorialRoutine = null;
        }

        /// <summary>One tutorial's talk; a booster's button (hidden until now) pops in first.</summary>
        IEnumerator PlayTutorial(TutorialDef def)
        {
            if (def.booster.HasValue && m_Bar != null && !m_Bar.IsShown(def.booster.Value))
            {
                m_Bar.SetShown(def.booster.Value, true, true);
                sound.Play(sound.boosterRefill);
                Haptics.Light();
                yield return new WaitForSeconds(0.6f);
            }
            if (def.lines == null || def.lines.Length == 0)
            {
                // No talk (step back): the button popped in, a short banner names it.
                if (m_Bar != null && def.booster.HasValue && !string.IsNullOrEmpty(def.unlockedText))
                    m_Bar.Toast(def.booster.Value, Boosters.Title(def.booster.Value) + " unlocked!", def.unlockedText, 2.6f);
                Tutorials.MarkSeen(def);
                yield break;
            }
            bool finished = false;
            Coach.Play(def.lines, ResolveFocus, () => finished = true);
            while (!finished) yield return null;
            if (!def.forceUse || m_Coach.Skipped) Tutorials.MarkSeen(def);   // a forced booster counts once it is used
        }

        /// <summary>
        /// The player has to use the booster now (free): the board is locked and the hand taps the button
        /// until it has done its work. Star shower on the first level with forbidden tiles.
        /// </summary>
        IEnumerator ForcedBooster(TutorialDef def)
        {
            if (!def.booster.HasValue || m_Bar == null) { Tutorials.MarkSeen(def); yield break; }
            BoosterType type = def.booster.Value;
            m_ForcedBooster = type;
            while (!m_Solved && !ForcedBoosterDone(type))
            {
                PointPractice(type);
                yield return null;
            }
            if (m_HintHand != null) m_HintHand.Hide();
            m_ForcedBooster = null;
            Tutorials.MarkSeen(def);
            UpdateBoosterAvailability();
            if (m_Solved) yield break;
            yield return new WaitForSeconds(0.5f);
            yield return Say(def.afterUse);
        }

        bool ForcedBoosterDone(BoosterType type)
        {
            if (m_BoosterBusy || m_Aiming) return false;
            if (type == BoosterType.Clear) return m_Level.forbidden.Count == 0;
            return m_ForcedUsed;
        }

        // ---------------------------------------------------------------- learn by doing

        void StartGuide(TutorialDef def)
        {
            m_Guide = def;
            if (def.Live) Coach.PlayLive(def.lines, ResolveFocus);   // the king's caption; the hand shows the move
            Guide();
        }

        /// <summary>A live tutorial counts as seen once the player has done the thing (not when they only read about it).</summary>
        void FinishLive(TutorialDef def, bool reached)
        {
            if (def == null || !def.Live) return;
            if (reached) Tutorials.MarkSeen(def);
            if (m_Coach != null) m_Coach.CloseLive();
        }

        /// <summary>The level is solved (by a move or a booster): a running live tutorial is done.</summary>
        void TutorialOnSolved()
        {
            FinishLive(m_Guide, true);
        }

        /// <summary>Moves a live caption on when the player has done what its line asks for (slide, pump).</summary>
        void AdvanceLiveCaption(StepResult r)
        {
            if (m_Guide == null || !m_Guide.Live || m_Coach == null) return;
            int line = m_Coach.LiveLine;
            while (line >= 0 && line < m_Guide.lines.Length - 1)
            {
                TutorialUntil until = m_Guide.lines[line].until;
                bool done = until == TutorialUntil.Move || (until == TutorialUntil.Pump && r.kind == StepKind.Pump);
                if (!done) break;
                m_Coach.AdvanceLive();
                line++;
            }
        }

        /// <summary>Shows the next moves of a shortest solution from where the blob is now: arrows and the hand.</summary>
        void Guide()
        {
            if (m_Guide == null || m_Solved || m_Level == null) return;
            SolveResult result = Solver.Solve(GuideLevel, m_State, 60000);
            if (!result.solvable || result.steps.Count == 0) { StopGuide(); return; }
            ClearHint();
            if (result.steps[0].block >= 0) { ShowBlockHint(result.steps[0]); return; }
            for (int i = 0; i < result.steps.Count && result.steps[i].block < 0; i++) m_Hint.Add(result.steps[i].dir);
            ShowHintArrow(true);
        }

        void StopGuide()
        {
            FinishLive(m_Guide, false);   // (already closed when the goal was reached)
            m_Guide = null;
            ClearHint();
            ClearBlockHint();
        }

        /// <summary>The goal was reached: the hand goes away and the king hands over.</summary>
        void HandOver(TutorialDef def)
        {
            FinishLive(def, true);
            StopGuide();
            if (m_Solved || string.IsNullOrEmpty(def.handOver)) return;
            Coach.Play(new[] { new TutorialLine(def.handOver) }, ResolveFocus, null);
        }

        void TutorialAfterStep(StepResult r)
        {
            if (m_Guide == null) return;
            if (m_Solved) { m_Guide = null; return; }
            AdvanceLiveCaption(r);
            if (GoalReached(m_Guide.guide, r))
            {
                if (m_Guide.guide == TutorialGoal.Shape) { StopGuide(); return; }   // training board: the booster part follows
                HandOver(m_Guide);
                return;
            }
            if (m_Hint.Count == 0 && !m_BlockHint) Guide();   // went another way (or the arrows ran out): show the way from here
        }

        void TutorialAfterDrag()
        {
            if (m_Guide == null) return;
            if (m_Solved) { m_Guide = null; return; }
            if (m_Guide.guide == TutorialGoal.MovableWall) { HandOver(m_Guide); return; }
            Guide();
        }

        void TutorialAfterUndo()
        {
            if (m_Guide != null) Guide();
        }

        bool GoalReached(TutorialGoal goal, StepResult r)
        {
            switch (goal)
            {
                case TutorialGoal.Pump: return r.kind == StepKind.Pump;
                case TutorialGoal.Shape: return m_ShapeLevel != null && Rules.IsSolved(m_ShapeLevel, m_Cells);
                case TutorialGoal.Loose: return r.merged.Count > 0;
                case TutorialGoal.Trap: return r.popped.Count > 0;
                case TutorialGoal.ColorPump:
                    if (r.kind != StepKind.Pump) return false;
                    foreach (int p in r.pumps) if (m_Level.pumps[p].color > 0) return true;
                    return false;
                case TutorialGoal.Linked:
                    if (r.kind != StepKind.Pump) return false;
                    foreach (int p in r.pumps) if (Rules.IsLinked(m_Level, p)) return true;
                    return false;
            }
            return false;   // Solve: ends with the win
        }

        /// <summary>Where on the screen (pixels) a tutorial line should point, or null for nowhere.</summary>
        Vector2? ResolveFocus(TutorialFocus focus)
        {
            if (m_Level == null || m_Board == null) return null;
            switch (focus)
            {
                case TutorialFocus.BoosterHint: return BoosterPoint(BoosterType.Hint);
                case TutorialFocus.BoosterStepBack: return BoosterPoint(BoosterType.StepBack);
                case TutorialFocus.BoosterPop: return BoosterPoint(BoosterType.Pop);
                case TutorialFocus.BoosterClear: return BoosterPoint(BoosterType.Clear);
                case TutorialFocus.MenuButton: return ui != null ? ui.MenuButtonScreen : null;
                case TutorialFocus.StarTotal: return ui != null ? ui.ScoreScreen : null;
            }

            Vector3? world = FocusWorld(focus);
            if (!world.HasValue) return null;
            Camera cam = cameraFramer != null && cameraFramer.cam != null ? cameraFramer.cam : Camera.main;
            if (cam == null) return null;
            Vector3 s = cam.WorldToScreenPoint(world.Value);
            if (s.z <= 0f) return null;
            return new Vector2(s.x, s.y);
        }

        Vector2? BoosterPoint(BoosterType type)
        {
            if (m_Bar == null) return null;
            return m_Bar.ScreenPosition(type);
        }

        Vector3? FocusWorld(TutorialFocus focus)
        {
            float h = m_Blob != null ? m_Blob.height * 0.6f : 0.4f;
            switch (focus)
            {
                case TutorialFocus.Blob:
                {
                    if (m_Cells.Count == 0) return null;
                    Vector3 sum = Vector3.zero;
                    foreach (var c in m_Cells) sum += m_Board.CellToWorld(c.Key, h);
                    return sum / m_Cells.Count;
                }
                case TutorialFocus.Pump:
                {
                    // The pump nearest the blob: on a first level that is the one to walk to.
                    int best = -1;
                    float bestDist = float.MaxValue;
                    for (int i = 0; i < m_Level.pumps.Count; i++)
                    {
                        float d = Vector2Int.Distance(m_Level.pumps[i].Nozzle, m_Head);
                        if (d < bestDist) { bestDist = d; best = i; }
                    }
                    return PumpPoint(best);
                }
                case TutorialFocus.PumpPair:
                {
                    int a, b;
                    if (!Tutorials.PumpPair(m_Level, out a, out b)) return null;
                    return (PumpPoint(a).Value + PumpPoint(b).Value) * 0.5f;
                }
                case TutorialFocus.ColorPump: return PumpPoint(Tutorials.FirstColorPump(m_Level));
                case TutorialFocus.LinkedPump: return PumpPoint(Tutorials.FirstLinkedPump(m_Level));
                case TutorialFocus.Target:
                {
                    if (m_Level.targets.Count == 0) return null;
                    Vector3 sum = Vector3.zero;
                    foreach (var t in m_Level.targets) sum += m_Board.CellToWorld(t.Key, 0.1f);
                    return sum / m_Level.targets.Count;
                }
                case TutorialFocus.ColorTarget:
                    foreach (var t in m_Level.targets)
                        if (t.Value > 0) return m_Board.CellToWorld(t.Key, 0.1f);
                    return FocusWorld(TutorialFocus.Target);
                case TutorialFocus.Forbidden:
                    foreach (var f in m_Level.forbidden) return m_Board.CellToWorld(f, 0.1f);
                    return null;
                case TutorialFocus.MovableWall:
                    return m_State.blocks.Count > 0 ? m_Board.CellToWorld(m_State.blocks[0], 0.3f) : (Vector3?)null;
                case TutorialFocus.Loose:
                    foreach (var l in m_State.loose) return m_Board.CellToWorld(l.Key, h * 0.5f);
                    return null;
                case TutorialFocus.Trap:
                    foreach (var t in m_State.traps) return m_Board.CellToWorld(t, 0.15f);
                    return null;
            }
            return null;
        }

        Vector3? PumpPoint(int pump)
        {
            if (pump < 0 || pump >= m_Board.Pumps.Count) return null;
            return m_Board.Pumps[pump].transform.position + Vector3.up * 0.2f;
        }
    }
}
