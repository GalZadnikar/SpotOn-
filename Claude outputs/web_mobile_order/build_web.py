"""Web level set in mobile order (owner's wish 2026-12-02):
  1-54  = mobile Base 1-54 in the same order (tall boards turned to landscape),
  55-119 = the web chapters with new mechanics: double pump, loose body, movable wall, trap, linked pumps.
           Hand-made intro levels keep their slots; generated levels in each chapter are sorted
           by estimated difficulty (no easy breathers).
Usage: python3 build_web.py <Levels.txt> <old LevelsWeb.txt> <out LevelsWeb.txt>"""
import sys, re
sys.path.insert(0, sys.path[0] + '/../web_pool3')
LEVELS, OLDWEB, OUT = sys.argv[1:4]
PER = 13
EXTRA = [(3, 'Double pump'), (5, 'Loose body'), (6, 'Movable wall'), (7, 'Trap'), (8, 'Linked pumps')]
PUMP_ROT = {'^': '>', '>': 'v', 'v': '<', '<': '^'}

def parse(text):
    out, cur, layer = [], None, 0
    for line in text.replace('\r', '').split('\n') + ['=== end']:
        if line.startswith(';'): continue
        if line.startswith('==='):
            if cur and cur['rows']: out.append(cur)
            cur = {'head': line, 'rows': [], 'colors': [], 'links': []}; layer = 0; continue
        if cur is None or line.strip() == '': continue
        if line.startswith('---'): layer = 1; continue
        if line.startswith('~~~'): layer = 2; continue
        cur[['rows', 'colors', 'links'][layer]].append(line)
    return out

def field(head, key):
    if key == 'note':
        i = head.find(' note='); return head[i + 6:] if i >= 0 else ''
    for p in head.split():
        if p.startswith(key + '='): return p[len(key) + 1:]
    return ''

def rotate(rows, pumps=False):
    h, w = len(rows), max(len(r) for r in rows)
    rows = [r.ljust(w, '.') for r in rows]
    out = []
    for x in range(w):
        s = ''.join(rows[h - 1 - y][x] for y in range(h))
        if pumps: s = ''.join(PUMP_ROT.get(c, c) for c in s)
        out.append(s)
    return out

base = parse(open(LEVELS).read())
base = [b for b in base if field(b['head'], 'section') == ''][:54]
old = parse(open(OLDWEB).read())
chosen = []
for i, b in enumerate(base, 1):
    lv = dict(b)
    note = 'MOBILE ORDER %d/54: from Base %d. %s' % (i, i, field(b['head'], 'note'))
    if len(lv['rows']) > len(lv['rows'][0]):
        lv['rows'] = rotate(lv['rows'], True)
        lv['colors'] = rotate(lv['colors']) if lv['colors'] else []
        lv['links'] = rotate(lv['links']) if lv['links'] else []
        note += ' (turned to landscape)'
    lv['par'] = field(b['head'], 'par'); lv['rating'] = field(b['head'], 'rating'); lv['note'] = note
    chosen.append(lv)

for ch, name in EXTRA:
    block = old[(ch - 1) * PER: ch * PER]
    assert all(('CH%d ' % ch) in field(b['head'], 'note') for b in block), 'chapter %d not where expected' % ch
    gen = [b for b in block if 'generated' in field(b['head'], 'note')]
    def diff(b):
        m = re.search(r'est\. difficulty ([0-9.]+)', field(b['head'], 'note'))
        return (float(m.group(1)) if m else 3.0, int(field(b['head'], 'par')))
    gen.sort(key=diff)
    gi = iter(gen)
    for k, b in enumerate(block):
        src = b if 'generated' not in field(b['head'], 'note') else next(gi)
        lv = dict(src)
        n = re.sub(r'^CH\d+ [A-Z ]+ \d+/\d+: ', '', field(src['head'], 'note'))
        lv['par'] = field(src['head'], 'par'); lv['rating'] = field(src['head'], 'rating')
        lv['note'] = '%s %d/%d: %s' % (name.upper(), k + 1, PER, n)
        chosen.append(lv)

out = ['; SpotOn! WEB level set, mobile order: levels 1-54 = mobile Base 1-54 (same order, tall boards turned to landscape),',
       '; then one chapter of 13 per new mechanic: ' + ', '.join(n for _, n in EXTRA) + '.',
       '; Built by Claude outputs/web_mobile_order/build_web.py. Same format as Levels.txt.',
       "; '=== par=N rating=R note=...' starts a level; '---' colour layer; '~~~' link layer.",
       '; Map: # wall, . floor, H blob head, P blob body, T target, X forbidden, ^ v < > pump, W movable wall, B loose body, * trap.', '']
for s in chosen:
    out.append('=== par=%s rating=%s note=%s' % (s['par'], s['rating'], s['note']))
    out += s['rows']
    if s['colors']: out.append('---'); out += s['colors']
    if s['links']: out.append('~~~'); out += s['links']
    out.append('')
open(OUT, 'w').write('\n'.join(out))
print('wrote', len(chosen))
for i, s in enumerate(chosen, 1):
    print('%3d %2dx%-2d par=%2s %s' % (i, len(s['rows'][0]), len(s['rows']), s['par'], s['note'][:100]))
