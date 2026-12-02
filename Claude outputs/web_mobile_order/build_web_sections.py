"""Web level set laid out like mobile (owner's wish 2026-12-02):
  Base  = mobile Base 1-54 in the same order (15 hand-made + the generated ramp), tall boards turned to landscape.
  Test  = section=Test: first the mobile Test levels 1-11 in the same order (same numbers as mobile),
          then the web-generated levels per mechanic (double pump, loose body, movable wall, trap, linked pumps),
          each mechanic sorted by estimated difficulty.
Usage: python3 build_web_sections.py <Levels.txt> <old 104-level LevelsWeb.txt> <out>"""
import sys, re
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

def landscape(lv, note):
    if len(lv['rows']) > len(lv['rows'][0]):
        lv['rows'] = rotate(lv['rows'], True)
        lv['colors'] = rotate(lv['colors']) if lv['colors'] else []
        lv['links'] = rotate(lv['links']) if lv['links'] else []
        note += ' (turned to landscape)'
    return note

mobile = parse(open(LEVELS).read())
base = [b for b in mobile if field(b['head'], 'section') == '']
test = [b for b in mobile if field(b['head'], 'section') == 'Test']
assert len(base) == 54 and len(test) == 11, (len(base), len(test))
old = parse(open(OLDWEB).read())
assert len(old) == 104, len(old)

chosen = []
for b in base:
    lv = dict(b)
    lv['note'] = landscape(lv, field(b['head'], 'note'))
    lv['section'] = ''
    chosen.append(lv)
for b in test:
    lv = dict(b)
    lv['note'] = landscape(lv, field(b['head'], 'note'))
    lv['section'] = 'Test'
    chosen.append(lv)
for ch, name in EXTRA:
    block = old[(ch - 1) * PER: ch * PER]
    assert all(('CH%d ' % ch) in field(b['head'], 'note') for b in block), 'chapter %d not where expected' % ch
    gen = [b for b in block if 'generated' in field(b['head'], 'note')]   # hand-made ones are already in Test 1-11
    def diff(b):
        m = re.search(r'est\. difficulty ([0-9.]+)', field(b['head'], 'note'))
        return (float(m.group(1)) if m else 3.0, int(field(b['head'], 'par')))
    gen.sort(key=diff)
    for k, b in enumerate(gen, 1):
        lv = dict(b)
        n = re.sub(r'^CH\d+ [A-Z ]+ \d+/\d+: ', '', field(b['head'], 'note'))
        lv['note'] = '%s %d/%d (web): %s' % (name.upper(), k, len(gen), n)
        lv['section'] = 'Test'
        chosen.append(lv)
for lv in chosen:
    lv['par'] = field(lv['head'], 'par'); lv['rating'] = field(lv['head'], 'rating')

out = ['; SpotOn! WEB level set, laid out like mobile (Levels.txt):',
       ';   Base = mobile Base 1-54 in the same order (tall boards turned to landscape).',
       ';   Test = mobile Test 1-11 (same order), then web-generated levels per mechanic: ' + ', '.join(n for _, n in EXTRA) + '.',
       '; Built by Claude outputs/web_mobile_order/build_web_sections.py. Same format as Levels.txt.',
       "; '=== par=N rating=R note=...' starts a level; 'section=Test' puts it in the Test list; '---' colour layer; '~~~' link layer.",
       '; Map: # wall, . floor, H blob head, P blob body, T target, X forbidden, ^ v < > pump, W movable wall, B loose body, * trap.', '']
for s in chosen:
    sec = ' section=Test' if s['section'] else ''
    out.append('=== par=%s rating=%s%s note=%s' % (s['par'], s['rating'], sec, s['note']))
    out += s['rows']
    if s['colors']: out.append('---'); out += s['colors']
    if s['links']: out.append('~~~'); out += s['links']
    out.append('')
open(OUT, 'w').write('\n'.join(out))
nb = sum(1 for s in chosen if not s['section'])
print('wrote %d levels: %d Base, %d Test' % (len(chosen), nb, len(chosen) - nb))
for i, s in enumerate(chosen, 1):
    if i > 50 and i < 120 and (i <= 66 or i % 13 == 0):
        print('%3d %-5s %2dx%-2d par=%2s %s' % (i, s['section'] or 'Base', len(s['rows'][0]), len(s['rows']), s['par'], s['note'][:80]))
