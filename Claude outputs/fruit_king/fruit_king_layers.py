"""Fruit king (pineapple) sprite layers from the concept SVG.
Usage: fruit_king_layers.py <hero.svg> <blink eyes svg fragment file or '-'> <out dir>
Writes FruitKingBody/Eyes/EyesClosed/Crown.png (512x600, same framing as the classic King*.png)."""
import re, subprocess, sys, os
src, out = sys.argv[1], sys.argv[2]
s = open(src).read()
inner = s[s.index(">") + 1 : s.rindex("</svg>")]
def cut(text, start, end):
    i = text.index(start); j = text.index(end, i)
    return text[i:j], text[:i] + text[j:]
leaves, rest = cut(inner, '<path d="M100 84C88', '<rect x="22" y="88"')
i = rest.index('<g transform="rotate(-8'); j = rest.index("</g>", i) + 4
crown, rest = rest[i:j], rest[:i] + rest[j:]
eyes, rest = cut(rest, '<ellipse cx="78" cy="140"', '<ellipse cx="58" cy="164"')
closed = ('<path d="M67 142q11 7 22 0" stroke="#2B2230" stroke-width="4" fill="none" stroke-linecap="round"/>'
          '<path d="M111 142q11 7 22 0" stroke="#2B2230" stroke-width="4" fill="none" stroke-linecap="round"/>')
# classic king: cube 352 px wide centred on x=256, top at y=206; here the body is 156 wide, top at y=76
K = 352 / 156.0
wrap = '<svg xmlns="http://www.w3.org/2000/svg" width="512" height="600" viewBox="0 0 512 600"><g transform="translate(%.3f %.3f) scale(%.4f)">%%s</g></svg>' % (256 - 100 * K, 206 - 76 * K, K)
os.makedirs(out, exist_ok=True)
for name, body in (("Body", rest), ("Eyes", eyes), ("EyesClosed", closed), ("Crown", leaves + crown)):
    svg = os.path.join(out, "FruitKing%s.svg" % name)
    open(svg, "w").write(wrap % body)
    subprocess.check_call(["rsvg-convert", "-w", "512", "-h", "600", svg, "-o", os.path.join(out, "FruitKing%s.png" % name)])
    os.remove(svg)
