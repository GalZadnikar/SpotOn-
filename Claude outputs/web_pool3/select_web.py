"""Picks the web level set: 8 chapters x 13 levels, hand-made levels first in their chapter,
generated ones (web_pool2/c<N>.txt) filling a gentle difficulty ramp. Writes LevelsWeb.txt.
Usage: python3 select_web.py <Levels.txt> <pool dir> <out LevelsWeb.txt> [<rotations out>]"""
import sys, random, math

LEVELS, POOL, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
PER = 13
NAMES = ['Basics', 'Forbidden tiles', 'Double pump', 'Colours', 'Loose body', 'Movable wall', 'Trap', 'Linked pumps']

# hand-made levels (1-based numbers in Levels.txt) per chapter, in the order they should appear
# Base 7, 12, 13 and 15 are left out: mostly walking (21-38 walking moves), too much moving for the web set.
HAND = {
    0: [1, 2, 3, 11],
    1: [4, 10, 5, 6, 14],
    2: [],
    3: [8, 9],
    4: [58, 59, 60],
    5: [55, 56, 57],
    6: [61, 63, 62, 64],
    7: [65],
}
# where hand-made levels go in the 13 slots (designer ratings decide); the rest is generated
HAND_SLOT = {
    0: {1: 0, 2: 1, 3: 3, 11: 10},
    1: {4: 0, 10: 3, 5: 6, 6: 8, 14: 10},
    2: {},
    3: {8: 0, 9: 2},
    4: {58: 0, 59: 2, 60: 5},
    5: {55: 0, 56: 3, 57: 6},
    6: {61: 0, 63: 2, 62: 5, 64: 8},
    7: {65: 0},
}
PUMP_ROT = {'^': '>', '>': 'v', 'v': '<', '<': '^'}


def parse(text):
    out, cur, layer = [], None, 0
    for line in text.replace('\r', '').split('\n') + ['=== end']:
        if line.startswith(';'): continue
        if line.startswith('==='):
            if cur and cur['rows']: out.append(cur)
            cur = {'head': line, 'rows': [], 'colors': [], 'links': []}; layer = 0
            continue
        if cur is None: continue
        if line.strip() == '':
            continue
        if line.startswith('---'): layer = 1; continue
        if line.startswith('~~~'): layer = 2; continue
        cur[['rows', 'colors', 'links'][layer]].append(line)
    return out


def header_field(head, key):
    # note= runs to the end of the line
    if key == 'note':
        i = head.find(' note=')
        return head[i + 6:] if i >= 0 else ''
    for part in head.split():
        if part.startswith(key + '='): return part[len(key) + 1:]
    return ''


def rotate(rows, pumps=False):
    """quarter turn clockwise: new row r = old column r read bottom-up"""
    h, w = len(rows), len(rows[0])
    out = []
    for x in range(w):
        s = ''.join(rows[h - 1 - y][x] for y in range(h))
        if pumps: s = ''.join(PUMP_ROT.get(c, c) for c in s)
        out.append(s)
    return out


def load_pool(n):
    items = []
    try:
        text = open('%s/c%d.txt' % (POOL, n)).read()
    except IOError:
        return items
    for b in text.split('@@ ')[1:]:
        h, rest = b.split('\n', 1)
        d = dict(kv.split('=', 1) for kv in h.split() if '=' in kv)
        lv = parse(rest)[0]
        lv['score'] = float(d['score']); lv['par'] = int(d['par']); lv['states'] = int(d['states'])
        lv['uses'] = d['uses']; lv['floor'] = int(d['floor']); lv['pumps'] = int(d['pumps'])
        lv['walks'] = int(d.get('walks', '0'))
        items.append(lv)
    return items


def marks(lv):
    return [(x, y) for y, r in enumerate(lv['rows']) for x, c in enumerate(r) if c == 'T']


def interesting(lv, ch):
    m = marks(lv)
    xs = [p[0] for p in m]; ys = [p[1] for p in m]
    bw, bh = max(xs) - min(xs) + 1, max(ys) - min(ys) + 1
    if lv['par'] > 34: return False                      # too long to be fun
    if lv['floor'] > 42: return False                    # compact boards: little walking
    if len(m) / float(lv['floor']) > (0.4 if ch == 5 else 0.33): return False
    if ch == 5:                                          # small wall rooms: the wall is the puzzle, the shape may be simple
        return lv['par'] >= 7 and len(lv['rows'][0]) >= len(lv['rows'])
    if min(bw, bh) == 1 and len(m) < 5 and ch > 0: return False  # a short bar is too plain after chapter 1
    if bw * bh == len(m) and len(m) <= 4 and ch > 0: return False
    w, h = len(lv['rows'][0]), len(lv['rows'])
    if w < h: return False                               # landscape only
    return True


def wall_sig(lv):
    return tuple(''.join('#' if c in '#^v<>' else '.' for c in r) for r in lv['rows'])


def main():
    rng = random.Random(5)
    base = parse(open(LEVELS).read())
    chosen = []
    used_sig = set()
    for ch in range(8):
        slots = [None] * PER
        for num in HAND[ch]:
            lv = dict(base[num - 1])
            note = header_field(lv['head'], 'note')
            lv['par'] = int(header_field(lv['head'], 'par'))
            lv['rating'] = header_field(lv['head'], 'rating')
            lv['note'] = 'from %s %d. %s' % ('Base' if num <= 54 else 'Test', num if num <= 54 else num - 54, note)
            if len(lv['rows']) > len(lv['rows'][0]):
                lv['rows'] = rotate(lv['rows'], True)
                lv['colors'] = rotate(lv['colors']) if lv['colors'] else []
                lv['links'] = rotate(lv['links']) if lv['links'] else []
                lv['note'] += ' (turned to landscape)'
            lv['hand'] = True
            slots[HAND_SLOT[ch][num]] = lv
        pool = [c for c in load_pool(ch) if interesting(c, ch)]
        # difficulty ramp for the generated slots: easy start, gentle climb, a breather every 4 levels
        lo, hi = 1.4 + 0.12 * ch, 3.5 + 0.12 * ch
        for i in range(PER):
            if slots[i] is not None: continue
            want = lo + (hi - lo) * i / (PER - 1)
            if i % 4 == 2: want -= 0.35         # breather
            if i == 0: want = lo                # intro: as easy as the pool allows
            best, bd = None, 1e9
            sizes = {}
            for s in slots:
                if s: sizes[(len(s['rows'][0]), len(s['rows']))] = sizes.get((len(s['rows'][0]), len(s['rows'])), 0) + 1
            for c in pool:
                sig = wall_sig(c)
                if sig in used_sig: continue
                d = abs(c['score'] - want)
                if i == 0: d += 0.15 * c['par']   # short intro levels
                d += 0.3 * sizes.get((len(c['rows'][0]), len(c['rows'])), 0)
                d += 0.06 * c['walks']                # prefer levels where moves do something
                d += rng.random() * 0.15
                if d < bd: best, bd = c, d
            if best is None: raise SystemExit('chapter %d ran out of candidates at slot %d' % (ch + 1, i + 1))
            used_sig.add(wall_sig(best))
            best = dict(best)
            best['rating'] = ''
            best['note'] = 'generated, est. difficulty %.1f, %d walking moves, uses %s' % (min(5.0, best['score']), best['walks'], best['uses'])
            slots[i] = best
        for i, s in enumerate(slots):
            s['note'] = 'CH%d %s %d/%d: %s' % (ch + 1, NAMES[ch].upper(), i + 1, PER, s['note'])
            chosen.append(s)

    out = ['; SpotOn! WEB level set: 8 chapters x 13 levels, one new mechanic per chapter.',
           '; Chapters: ' + ', '.join('%d %s' % (i + 1, n) for i, n in enumerate(NAMES)),
           "; Same format as Levels.txt. '=== par=N rating=R note=...' starts a level; '---' colour layer; '~~~' link layer.",
           '; Map: # wall, . floor, H blob head, P blob body, T target, X forbidden, ^ v < > pump, W movable wall, B loose body, * trap.', '']
    for s in chosen:
        out.append('=== par=%d rating=%s note=%s' % (s['par'], s.get('rating', ''), s['note']))
        out += s['rows']
        if s['colors']: out.append('---'); out += s['colors']
        if s['links']: out.append('~~~'); out += s['links']
        out.append('')
    open(OUT, 'w').write('\n'.join(out))
    print('wrote', len(chosen), 'levels')
    for i, s in enumerate(chosen):
        print('%3d %2dx%-2d par=%2d %s' % (i + 1, len(s['rows'][0]), len(s['rows']), s['par'], s['note'][:110]))


main()
