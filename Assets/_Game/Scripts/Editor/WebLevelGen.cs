using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ExpandPuzzle.EditorTools
{
    /// <summary>
    /// Generator for the web level set (wide, landscape boards). Random room -> random pieces ->
    /// play forward with the real rules (Play.Step) -> the blob where it ends up becomes the marks ->
    /// forbidden tiles where they raise the par -> the real Solver checks it and gives the par.
    /// A candidate is kept only when the shortest solution actually uses the chapter's mechanic.
    /// </summary>
    public static class WebLevelGen
    {
        /// <summary>Chapters in the order the mechanics are introduced.</summary>
        public static readonly string[] Chapters =
            { "basics", "forbidden", "double", "colour", "loose", "wall", "trap", "linked" };

        public class Cand
        {
            public LevelDef def;
            public int chapter;
            public int par, states, floor, pumps;
            public float score;
            public string uses;   // features the shortest solution uses
            public int walks;     // moves of the shortest solution that only walk
            public string key;
        }

        const int MaxStates = 60000;   // hint and tutorial guide give up above this
        const int MaxStatesWall = 40000;

        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        // ------------------------------------------------------------------ entry points

        /// <summary>Generates for <paramref name="seconds"/> and appends candidates (one JSON-ish line each) to a pool file.</summary>
        public static string Run(int chapter, int seed, float seconds, string poolFile)
        {
            var rng = new System.Random(seed);
            double end = EditorApplication.timeSinceStartup + seconds;
            int tries = 0, kept = 0;
            var sb = new StringBuilder();
            while (EditorApplication.timeSinceStartup < end)
            {
                tries++;
                Cand c = null;
                try { c = One(chapter, rng); }
                catch (System.Exception) { c = null; }
                if (c == null) continue;
                kept++;
                sb.Append(Serialize(c));
            }
            System.IO.File.AppendAllText(poolFile, sb.ToString());
            return "chapter " + chapter + " (" + Chapters[chapter] + "): " + kept + " kept of " + tries + " tries";
        }

        // ------------------------------------------------------------------ one candidate

        class Proto
        {
            public int W, H;
            public char[,] g;     // map chars, [x, row]
            public int[,] col;    // colour digit or -1
            public char[,] link;  // link letter or '.'
        }

        public static readonly Dictionary<string, int> Rejects = new Dictionary<string, int>();
        static Cand R(string why) { int n; Rejects.TryGetValue(why, out n); Rejects[why] = n + 1; return null; }
        public static string RejectReport() { var sb = new StringBuilder(); foreach (var kv in Rejects) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(' '); return sb.ToString(); }

        static Cand One(int chapter, System.Random rng)
        {
            bool small = chapter == 5;                                  // movable wall: small rooms only
            bool mixWall = false;                                       // walls never mixed into big rooms
            // features of this level: the chapter's own one + some earlier ones
            bool fForbidden = chapter == 1 || (chapter > 1 && rng.NextDouble() < 0.45);
            bool fPair = chapter == 2 || (chapter > 2 && rng.NextDouble() < 0.3);
            bool fColour = chapter == 3 || (chapter > 3 && rng.NextDouble() < 0.3);
            bool fLoose = chapter == 4 || (chapter > 4 && rng.NextDouble() < 0.3);
            bool fWall = chapter == 5 || mixWall;
            bool fTrap = chapter == 6 || (chapter > 6 && rng.NextDouble() < 0.3);
            bool fLink = chapter == 7;
            if (small) { fPair = false; fColour = fColour && rng.NextDouble() < 0.5; fLoose = false; }

            // ---- room
            int iw, ih;
            if (small) { iw = rng.Next(6, 9); ih = rng.Next(3, 5); if (iw * ih > 28) ih = 3; }
            // compact, like the mobile levels: a short screen scales a small board up instead of showing more floor
            else if (chapter == 0) { iw = rng.Next(5, 9); ih = rng.Next(3, 6); }
            else { iw = rng.Next(6, 10); ih = rng.Next(3, 7); }
            if (!small && ih > iw - 1) ih = iw - 1;   // wider than tall
            var p = new Proto { W = iw + 2, H = ih + 2 };
            p.g = new char[p.W, p.H]; p.col = new int[p.W, p.H]; p.link = new char[p.W, p.H];
            for (int x = 0; x < p.W; x++) for (int y = 0; y < p.H; y++)
            {
                bool inside = x > 0 && y > 0 && x < p.W - 1 && y < p.H - 1;
                p.g[x, y] = inside ? '.' : '#'; p.col[x, y] = -1; p.link[x, y] = '.';
            }
            // interior structure: pillars, wall stubs, cut corners
            int extras = small ? rng.Next(0, 2) : rng.Next(0, 4);
            for (int e = 0; e < extras; e++)
            {
                int kind = rng.Next(3);
                if (kind == 0) // pillar
                {
                    int x = rng.Next(2, p.W - 2), y = rng.Next(2, p.H - 2); p.g[x, y] = '#';
                }
                else if (kind == 1) // stub from a border wall
                {
                    bool vert = rng.NextDouble() < 0.6;
                    int stub = rng.Next(1, 3);
                    if (vert) { int x = rng.Next(2, p.W - 2); bool top = rng.NextDouble() < 0.5; for (int i = 0; i < stub; i++) { int r = top ? 1 + i : p.H - 2 - i; p.g[x, r] = '#'; } }
                    else { int r = rng.Next(2, p.H - 2); bool left = rng.NextDouble() < 0.5; for (int i = 0; i < stub; i++) { int x = left ? 1 + i : p.W - 2 - i; p.g[x, r] = '#'; } }
                }
                else // cut a corner block
                {
                    int cw = rng.Next(1, 4), chh = rng.Next(1, 3);
                    bool left = rng.NextDouble() < 0.5, top = rng.NextDouble() < 0.5;
                    for (int i = 0; i < cw; i++) for (int j = 0; j < chh; j++)
                        p.g[left ? 1 + i : p.W - 2 - i, top ? 1 + j : p.H - 2 - j] = '#';
                }
            }
            if (!Connected(p)) return null;
            int floorCount = CountFloor(p);
            if (floorCount < (small ? 16 : 14)) return null;
            if (floorCount > (small ? 28 : 42)) return null;
            if (small && floorCount > 28) return null;

            // ---- pumps
            int nPumps = chapter == 0 ? rng.Next(1, 4) : rng.Next(2, 4);
            if (small) nPumps = rng.Next(1, 3);
            var slots = PumpSlots(p);
            if (slots.Count < nPumps + 2) return null;
            var pumpCells = new List<(Vector2Int cell, Vector2Int dir)>();
            for (int k = 0; k < nPumps; k++)
            {
                for (int t = 0; t < 30; t++)
                {
                    var s = slots[rng.Next(slots.Count)];
                    if (!PumpOk(p, pumpCells, s, fPair || chapter >= 2)) continue;
                    pumpCells.Add(s); Place(p, s); break;
                }
            }
            if (pumpCells.Count == 0) return null;
            if (fPair)
            {
                // a second pump right beside an existing one, same direction
                bool done = false;
                for (int t = 0; t < 40 && !done; t++)
                {
                    var a = pumpCells[rng.Next(pumpCells.Count)];
                    Vector2Int side = new Vector2Int(a.dir.y, a.dir.x) * (rng.NextDouble() < 0.5 ? 1 : -1);
                    var b = (a.cell + side, a.dir);
                    if (!InB(p, b.Item1) || p.g[b.Item1.x, Row(p, b.Item1)] != '#') continue;
                    if (!Floor(p, b.Item1 + a.dir)) continue;
                    pumpCells.Add(b); Place(p, b); done = true;
                }
                if (!done) return null;
            }
            // colours
            if (fColour)
            {
                int ncol = rng.NextDouble() < 0.6 ? 1 : 2;     // extra colours besides coral
                bool any = false;
                foreach (var pc in pumpCells)
                {
                    if (rng.NextDouble() < 0.55) { p.col[pc.cell.x, Row(p, pc.cell)] = 1 + rng.Next(ncol); any = true; }
                    else p.col[pc.cell.x, Row(p, pc.cell)] = 0;
                }
                if (!any) { var pc = pumpCells[rng.Next(pumpCells.Count)]; p.col[pc.cell.x, Row(p, pc.cell)] = 1; }
            }
            // links
            if (fLink)
            {
                if (pumpCells.Count < 2) return null;
                int a = rng.Next(pumpCells.Count), b;
                do b = rng.Next(pumpCells.Count); while (b == a);
                p.link[pumpCells[a].cell.x, Row(p, pumpCells[a].cell)] = 'a';
                p.link[pumpCells[b].cell.x, Row(p, pumpCells[b].cell)] = 'a';
            }

            // ---- head
            var free = FreeCells(p, pumpCells);
            if (free.Count < 8) return null;
            Vector2Int head = free[rng.Next(free.Count)];
            p.g[head.x, Row(p, head)] = 'H';
            if (fColour) p.col[head.x, Row(p, head)] = 0;

            // ---- pieces
            if (fLoose)
            {
                int n = rng.Next(1, 3);
                for (int i = 0; i < n; i++)
                {
                    free = FreeCells(p, pumpCells);
                    var c = free[rng.Next(free.Count)];
                    if ((c - head).sqrMagnitude <= 1) continue;
                    p.g[c.x, Row(p, c)] = 'B';
                    if (fColour) p.col[c.x, Row(p, c)] = rng.NextDouble() < 0.5 ? 0 : 1;
                    if (rng.NextDouble() < 0.4) // a domino
                    {
                        var d = c + Dirs[rng.Next(4)];
                        if (Floor(p, d) && p.g[d.x, Row(p, d)] == '.' && !IsNozzle(pumpCells, d))
                        { p.g[d.x, Row(p, d)] = 'B'; if (fColour) p.col[d.x, Row(p, d)] = p.col[c.x, Row(p, c)]; }
                    }
                }
            }
            if (fTrap)
            {
                int n = rng.Next(1, 3);
                for (int i = 0; i < n; i++)
                {
                    free = FreeCells(p, pumpCells);
                    var c = free[rng.Next(free.Count)];
                    if ((c - head).sqrMagnitude <= 1) continue;
                    p.g[c.x, Row(p, c)] = '*';
                }
            }
            if (fWall)
            {
                free = FreeCells(p, pumpCells);
                var c = free[rng.Next(free.Count)];
                if ((c - head).sqrMagnitude <= 1) return null;
                p.g[c.x, Row(p, c)] = 'W';
            }

            // ---- play forward
            LevelData lvl = Build(p, null);
            var state = BoardState.Start(lvl);
            int len = rng.Next(chapter == 0 ? 5 : 7, small ? 16 : 22);
            var reach = new List<Vector2Int>();
            bool pumped = false;
            Vector2Int lastDir = Dirs[rng.Next(4)];
            for (int i = 0; i < len; i++)
            {
                if (state.blocks.Count > 0 && rng.NextDouble() < 0.18)
                {
                    int b = rng.Next(state.blocks.Count);
                    Play.Reachable(lvl, state, b, reach);
                    if (reach.Count > 0) Play.MoveBlock(lvl, state, b, reach[rng.Next(reach.Count)]);
                    continue;
                }
                Vector2Int d = PlayDir(lvl, state, rng, lastDir);
                var r = Play.Step(lvl, state, d, true);
                if (r.pumps.Count > 0 && r.added.Count > 0) pumped = true;
                lastDir = d;
            }
            if (!pumped) return R("nopump");
            var goal = state.cells;
            int fl = floorCount;
            if (goal.Count < 3 || goal.Count > Mathf.Max(6, fl * 0.45f)) return R("goalsize");

            // ---- marks
            foreach (var kv in goal)
            {
                var c = kv.Key;
                char ch = p.g[c.x, Row(p, c)];
                if (ch != '.') return R("markonpiece");   // marks may not sit on the start, pieces or traps
            }
            var marks = new Dictionary<Vector2Int, int>(goal);
            if (fForbidden && goal.Count >= 5)
            {
                int drop = rng.Next(1, Mathf.Min(4, goal.Count - 3));
                var keys = new List<Vector2Int>(marks.Keys);
                for (int i = 0; i < drop; i++) marks.Remove(keys[rng.Next(keys.Count)]);
            }
            foreach (var kv in marks)
            {
                var c = kv.Key;
                p.g[c.x, Row(p, c)] = 'T';
                if (fColour) p.col[c.x, Row(p, c)] = kv.Value;
            }
            if (fColour)
            {
                bool hasNew = false;
                foreach (var kv in marks) if (kv.Value > 0) hasNew = true;
                if (!hasNew) return R("nocolourmark");
            }

            lvl = Build(p, null);
            int cap = small ? MaxStatesWall : MaxStates;
            SolveResult sol = Solver.Solve(lvl, cap);
            if (!sol.solvable || !sol.complete) return R(sol.complete ? "unsolvable" : "toobig");

            // ---- forbidden tiles: put them where the shortest solution so far leaves extra blob cells,
            // so the easy "just grow over everything" answer stops working (bigger is not always better)
            if (fForbidden)
            {
                int placed = 0;
                for (int round = 0; round < 4 && placed < 3; round++)
                {
                    var extra = ExtraCells(lvl, sol);
                    var options = new List<Vector2Int>();
                    foreach (var c in extra)
                        if (p.g[c.x, Row(p, c)] == '.' && !IsNozzle(pumpCells, c)) options.Add(c);
                    if (options.Count == 0) break;
                    var n = options[rng.Next(options.Count)];
                    p.g[n.x, Row(p, n)] = 'X';
                    var l2 = Build(p, null);
                    var s2 = Solver.Solve(l2, cap);
                    if (s2.solvable && s2.complete) { sol = s2; lvl = l2; placed++; }
                    else { p.g[n.x, Row(p, n)] = '.'; break; }
                }
                if (placed == 0) return R("noX");
            }

            if (sol.par < (chapter == 0 ? 4 : 6) || sol.par > 25) return R("par");
            // little walking: most moves should do something (pump, merge, trap, wall drag)
            int walks = WalkMoves(lvl, sol);
            if (walks > 8 || walks > Mathf.Max(2f, sol.par * 0.55f)) return R("walks");
            if (sol.states > cap) return null;

            // ---- what does the shortest solution use?
            string uses = Uses(lvl, sol);
            string need = Chapters[chapter];
            if (chapter == 0) need = "pump";
            if (!uses.Contains(need)) return R("unused");
            if (chapter < 2 && Tutorials.PumpPair(lvl, out _, out _)) return null;
            if (chapter < 2 && uses.Contains("double")) return null;   // several pumps at once is taught in chapter 3
            // every pump has to matter: the solution presses all of them, or it is a decoy on purpose (rare)
            if (CountPumpsUsed(lvl, sol) < lvl.pumps.Count && rng.NextDouble() < 0.7) return R("idlepump");

            lvl.par = sol.par;
            var def = ToDef(p, sol.par, chapter, uses);
            var cand = new Cand
            {
                def = def, chapter = chapter, par = sol.par, states = sol.states, floor = floorCount,
                pumps = lvl.pumps.Count, uses = uses, walks = walks,
                key = string.Join("|", def.rows),
            };
            cand.score = Difficulty(cand, lvl, sol);
            return cand;
        }

        /// <summary>Play-forward move: press a pump the blob stands at, head for a pump, or wander.</summary>
        static Vector2Int PlayDir(LevelData lvl, BoardState s, System.Random rng, Vector2Int lastDir)
        {
            var at = new List<PumpData>();
            foreach (var pu in lvl.pumps) if (s.cells.ContainsKey(pu.Nozzle)) at.Add(pu);
            double roll = rng.NextDouble();
            if (at.Count > 0 && roll < 0.55) return -at[rng.Next(at.Count)].dir;
            if (roll < 0.8 && lvl.pumps.Count > 0)
            {
                var goal = lvl.pumps[rng.Next(lvl.pumps.Count)].Nozzle;
                int best = int.MaxValue; Vector2Int from = Vector2Int.zero;
                foreach (var kv in s.cells)
                {
                    int dd = Mathf.Abs(kv.Key.x - goal.x) + Mathf.Abs(kv.Key.y - goal.y);
                    if (dd < best) { best = dd; from = kv.Key; }
                }
                if (best > 0)
                {
                    var opts = new List<Vector2Int>();
                    if (goal.x > from.x) opts.Add(Vector2Int.right);
                    if (goal.x < from.x) opts.Add(Vector2Int.left);
                    if (goal.y > from.y) opts.Add(Vector2Int.up);
                    if (goal.y < from.y) opts.Add(Vector2Int.down);
                    return opts[rng.Next(opts.Count)];
                }
            }
            return rng.NextDouble() < 0.4 ? lastDir : Dirs[rng.Next(4)];
        }

        // ------------------------------------------------------------------ analysis

        /// <summary>Replays the solution and lists the mechanics it touches.</summary>
        public static string Uses(LevelData lvl, SolveResult sol)
        {
            var s = BoardState.Start(lvl);
            var set = new HashSet<string>();
            foreach (var m in sol.steps)
            {
                if (m.block >= 0) { Play.MoveBlock(lvl, s, m.block, m.to); set.Add("wall"); continue; }
                var r = Play.Step(lvl, s, m.dir, true);
                if (r.pumps.Count > 0 && r.added.Count > 0) set.Add("pump");
                if (r.merged.Count > 0) set.Add("loose");
                if (r.popped.Count > 0) set.Add("trap");
                foreach (int pi in r.pumps) if (lvl.pumps[pi].color > 0) set.Add("colour");
                if (r.pumps.Count >= 2)
                {
                    bool linked = false;
                    foreach (int pi in r.pumps) if (lvl.pumps[pi].link > 0) linked = true;
                    set.Add(linked ? "linked" : "double");
                }
            }
            if (lvl.forbidden.Count > 0) set.Add("forbidden");
            var list = new List<string>(set); list.Sort();
            return string.Join(",", list);
        }

        /// <summary>Blob cells at the end of the solution that are not marks.</summary>
        static List<Vector2Int> ExtraCells(LevelData lvl, SolveResult sol)
        {
            var s = BoardState.Start(lvl);
            foreach (var m in sol.steps)
            {
                if (m.block >= 0) Play.MoveBlock(lvl, s, m.block, m.to);
                else Play.Step(lvl, s, m.dir, true);
            }
            var list = new List<Vector2Int>();
            foreach (var kv in s.cells) if (!lvl.targets.ContainsKey(kv.Key)) list.Add(kv.Key);
            return list;
        }

        /// <summary>Moves of the shortest solution that only walk (nothing grows, merges, pops or is dragged).</summary>
        public static int WalkMoves(LevelData lvl, SolveResult sol)
        {
            var s = BoardState.Start(lvl);
            int n = 0;
            foreach (var m in sol.steps)
            {
                if (m.block >= 0) { Play.MoveBlock(lvl, s, m.block, m.to); continue; }
                var r = Play.Step(lvl, s, m.dir, true);
                if (r.added.Count == 0 && r.merged.Count == 0 && r.popped.Count == 0) n++;
            }
            return n;
        }

        static int CountPumpsUsed(LevelData lvl, SolveResult sol)
        {
            var s = BoardState.Start(lvl);
            var used = new HashSet<int>();
            foreach (var m in sol.steps)
            {
                if (m.block >= 0) { Play.MoveBlock(lvl, s, m.block, m.to); continue; }
                var r = Play.Step(lvl, s, m.dir, true);
                if (r.added.Count > 0) foreach (int pi in r.pumps) used.Add(pi);
            }
            return used.Count;
        }

        static float Difficulty(Cand c, LevelData lvl, SolveResult sol)
        {
            // same shape as the Python estimate fitted to the designer's ratings (states, pumps, length)
            float d = -1.73f + 0.33f * Mathf.Log(Mathf.Max(2, c.states), 2) + 0.24f * c.pumps + 0.39f * Mathf.Log(1 + c.par, 2);
            if (lvl.forbidden.Count > 0) d += 0.25f;
            if (c.uses.Contains("colour")) d += 0.3f;
            return Mathf.Clamp(d, 1f, 5.5f);
        }

        // ------------------------------------------------------------------ helpers

        static int Row(Proto p, Vector2Int c) { return p.H - 1 - c.y; }   // grid y (up) -> text row
        static bool InB(Proto p, Vector2Int c) { return c.x >= 0 && c.y >= 0 && c.x < p.W && c.y < p.H; }
        static bool Floor(Proto p, Vector2Int c)
        {
            if (!InB(p, c)) return false;
            char ch = p.g[c.x, Row(p, c)];
            return ch != '#' && ch != '^' && ch != 'v' && ch != '<' && ch != '>';
        }

        static int CountFloor(Proto p)
        {
            int n = 0;
            for (int x = 0; x < p.W; x++) for (int y = 0; y < p.H; y++) if (Floor(p, new Vector2Int(x, y))) n++;
            return n;
        }

        static bool Connected(Proto p)
        {
            Vector2Int start = new Vector2Int(-1, -1); int total = 0;
            for (int x = 0; x < p.W; x++) for (int y = 0; y < p.H; y++)
                if (Floor(p, new Vector2Int(x, y))) { total++; start = new Vector2Int(x, y); }
            if (total == 0) return false;
            var seen = new HashSet<Vector2Int> { start }; var q = new Queue<Vector2Int>(); q.Enqueue(start);
            while (q.Count > 0) { var c = q.Dequeue(); foreach (var d in Dirs) { var n = c + d; if (Floor(p, n) && seen.Add(n)) q.Enqueue(n); } }
            return seen.Count == total;
        }

        static List<(Vector2Int, Vector2Int)> PumpSlots(Proto p)
        {
            var list = new List<(Vector2Int, Vector2Int)>();
            for (int x = 0; x < p.W; x++) for (int y = 0; y < p.H; y++)
            {
                var c = new Vector2Int(x, y);
                if (p.g[x, Row(p, c)] != '#') continue;
                foreach (var d in Dirs) if (Floor(p, c + d)) list.Add((c, d));
            }
            return list;
        }

        static bool PumpOk(Proto p, List<(Vector2Int cell, Vector2Int dir)> have, (Vector2Int cell, Vector2Int dir) s, bool pairsAllowed)
        {
            if (p.g[s.cell.x, Row(p, s.cell)] != '#') return false;
            foreach (var h in have)
            {
                if (h.cell + h.dir == s.cell + s.dir) return false;                 // same nozzle
                if ((h.cell - s.cell).sqrMagnitude <= 1 && !pairsAllowed) return false;   // no side-by-side before chapter 3
                if ((h.cell - s.cell).sqrMagnitude <= 1 && h.dir == s.dir) return false;  // pairs only on purpose
            }
            return true;
        }

        static void Place(Proto p, (Vector2Int cell, Vector2Int dir) s)
        {
            char ch = s.dir == Vector2Int.up ? '^' : s.dir == Vector2Int.down ? 'v' : s.dir == Vector2Int.left ? '<' : '>';
            p.g[s.cell.x, Row(p, s.cell)] = ch;
        }

        static bool IsNozzle(List<(Vector2Int cell, Vector2Int dir)> pumps, Vector2Int c)
        {
            foreach (var h in pumps) if (h.cell + h.dir == c) return true;
            return false;
        }

        static List<Vector2Int> FreeCells(Proto p, List<(Vector2Int cell, Vector2Int dir)> pumps)
        {
            var list = new List<Vector2Int>();
            for (int x = 0; x < p.W; x++) for (int y = 0; y < p.H; y++)
            {
                var c = new Vector2Int(x, y);
                if (p.g[x, Row(p, c)] == '.' && !IsNozzle(pumps, c)) list.Add(c);
            }
            return list;
        }

        static void Shuffle<T>(List<T> l, System.Random rng)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
        }

        static string[] Rows(Proto p, System.Func<int, int, char> f)
        {
            var rows = new string[p.H];
            for (int r = 0; r < p.H; r++) { var sb = new StringBuilder(); for (int x = 0; x < p.W; x++) sb.Append(f(x, r)); rows[r] = sb.ToString(); }
            return rows;
        }

        static bool HasColour(Proto p) { for (int x = 0; x < p.W; x++) for (int r = 0; r < p.H; r++) if (p.col[x, r] >= 0) return true; return false; }
        static bool HasLink(Proto p) { for (int x = 0; x < p.W; x++) for (int r = 0; r < p.H; r++) if (p.link[x, r] != '.') return true; return false; }

        static LevelData Build(Proto p, string name)
        {
            var rows = Rows(p, (x, r) => p.g[x, r]);
            var cols = HasColour(p) ? Rows(p, (x, r) => p.col[x, r] >= 0 ? (char)('0' + p.col[x, r]) : '.') : null;
            var links = HasLink(p) ? Rows(p, (x, r) => p.link[x, r]) : null;
            return LevelData.Parse(name ?? "gen", rows, cols, links);
        }

        static LevelDef ToDef(Proto p, int par, int chapter, string uses)
        {
            var def = new LevelDef(par, Rows(p, (x, r) => p.g[x, r]), HasColour(p) ? Rows(p, (x, r) => p.col[x, r] >= 0 ? (char)('0' + p.col[x, r]) : '.') : null);
            def.links = HasLink(p) ? Rows(p, (x, r) => p.link[x, r]) : null;
            def.note = "web gen, chapter " + (chapter + 1) + " " + Chapters[chapter] + ", uses " + uses;
            def.rating = "";
            def.section = "";
            return def;
        }

        // ------------------------------------------------------------------ pool file

        static string Serialize(Cand c)
        {
            var sb = new StringBuilder();
            sb.Append("@@ ch=").Append(c.chapter).Append(" par=").Append(c.par).Append(" states=").Append(c.states)
              .Append(" floor=").Append(c.floor).Append(" pumps=").Append(c.pumps).Append(" score=").Append(c.score.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture))
              .Append(" walks=").Append(c.walks).Append(" uses=").Append(c.uses).Append('\n');
            sb.Append(LevelText.Write(new[] { c.def }).Split(new[] { "\n\n" }, 2, System.StringSplitOptions.None)[1]);
            return sb.ToString();
        }
    }
}
