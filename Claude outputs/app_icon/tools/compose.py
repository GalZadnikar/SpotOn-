"""SpotOn! app icon compositions (SVG), rendered with headless Chrome."""
import re, asyncio, sys
from playwright.async_api import async_playwright

king = open("/home/claude/design/assets/king_concept.svg").read()
inner = king[king.index(">") + 1: king.rindex("</svg>")]
inner = re.sub(r'<ellipse cx="100" cy="230" rx="66" ry="7"[^>]*></ellipse>', "", inner, count=1)   # drop the ground shadow
inner = inner.replace('id="face-hero"', 'id="kfh"').replace("url(#face-hero)", "url(#kfh)")

def sparkle(x, y, r, op=1.0):
    k = r * 0.28
    return (f'<path d="M{x} {y-r} Q{x+k} {y-k} {x+r} {y} Q{x+k} {y+k} {x} {y+r} Q{x-k} {y+k} {x-r} {y} Q{x-k} {y-k} {x} {y-r}Z" '
            f'fill="#fff" opacity="{op}"/>')

def king_at(cx, top, height):
    """King content box is x 9..191, y 2..224 in his own units."""
    s = height / 222.0
    x = cx - 100 * s
    y = top - 2 * s
    return f'<g transform="translate({x:.1f} {y:.1f}) scale({s:.4f})">{inner}</g>'

def background(S, grid=False, target=False):
    g = f'''<defs>
      <radialGradient id="bg" cx="50%" cy="42%" r="70%">
        <stop offset="0" stop-color="#D3CDFF"/><stop offset=".55" stop-color="#A79FF3"/><stop offset="1" stop-color="#7F76DF"/>
      </radialGradient>
      <radialGradient id="glow" cx="50%" cy="50%" r="50%"><stop offset="0" stop-color="#fff" stop-opacity=".55"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient>
    </defs>
    <rect width="{S}" height="{S}" fill="url(#bg)"/>'''
    if grid:
        n, gap = 5, S * 0.018
        c = (S - gap * (n + 1)) / n
        for i in range(n):
            for j in range(n):
                g += f'<rect x="{gap + i*(c+gap):.1f}" y="{gap + j*(c+gap):.1f}" width="{c:.1f}" height="{c:.1f}" rx="{c*0.22:.1f}" fill="#fff" opacity=".07"/>'
    g += f'<ellipse cx="{S/2}" cy="{S*0.47}" rx="{S*0.42}" ry="{S*0.40}" fill="url(#glow)"/>'
    return g

def icon(S, variant, king_h, king_top, sparkles=True, bg=True):
    parts = []
    if bg: parts.append(background(S, grid=(variant in ("grid", "target")), target=(variant == "target")))
    cx = S / 2
    s = king_h / 222.0
    if variant == "target":
        # dashed ghost target tile behind the king's body (body is x 22..178, y 76..224 in king units)
        bx, by = cx + (22 - 100) * s, king_top + (76 - 2) * s
        bw, bh = 156 * s, 148 * s
        pad = S * 0.035
        parts.append(f'<rect x="{bx-pad:.1f}" y="{by-pad:.1f}" width="{bw+2*pad:.1f}" height="{bh+2*pad:.1f}" rx="{(40*s)+pad:.1f}" '
                     f'fill="#fff" fill-opacity=".22" stroke="#fff" stroke-width="{S*0.016:.1f}" stroke-dasharray="{S*0.05:.1f} {S*0.032:.1f}" stroke-linecap="round"/>')
    # soft contact shadow
    parts.append(f'<ellipse cx="{cx}" cy="{king_top + 228*s:.1f}" rx="{70*s:.1f}" ry="{8*s:.1f}" fill="#3B3566" opacity=".22"/>')
    parts.append(king_at(cx, king_top, king_h))
    if sparkles:
        parts += [sparkle(S*0.17, S*0.22, S*0.055), sparkle(S*0.84, S*0.30, S*0.04, .9), sparkle(S*0.80, S*0.12, S*0.025, .8), sparkle(S*0.13, S*0.42, S*0.022, .75)]
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{S}" height="{S}" viewBox="0 0 {S} {S}">' + "".join(parts) + "</svg>"

async def render(svgs, size, transparent=False):
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
        pg = await b.new_page(viewport={"width": size, "height": size})
        for name, svg in svgs.items():
            open(f"{name}.svg", "w").write(svg)
            await pg.set_content(f"<html><body style='margin:0;background:transparent'>{svg}</body></html>")
            await pg.wait_for_timeout(100)
            await pg.screenshot(path=f"{name}.png", omit_background=transparent, clip={"x": 0, "y": 0, "width": size, "height": size})
        await b.close()

if __name__ == "__main__":
    S = 1024
    variants = {
        "v_plain":  icon(S, "plain",  king_h=S*0.80, king_top=S*0.085),
        "v_grid":   icon(S, "grid",   king_h=S*0.80, king_top=S*0.085),
        "v_target": icon(S, "target", king_h=S*0.74, king_top=S*0.10),
    }
    asyncio.run(render(variants, S))
