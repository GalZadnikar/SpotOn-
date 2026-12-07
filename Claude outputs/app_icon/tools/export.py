import asyncio
from compose import icon, background, sparkle, king_at, render
S = 1024
# iOS / store master: full bleed, opaque
master = icon(S, "grid", king_h=S*0.80, king_top=S*0.085)
# Android adaptive (108dp layers, 432 px): only the middle 72dp shows, the safe zone is the middle 66dp circle
A = 432
def vis(v): return A * (1/6 + v * 2/3)        # map a full-bleed position into the visible middle of the layer
bg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{A}" height="{A}" viewBox="0 0 {A} {A}">' + background(A, grid=True)
      + sparkle(vis(.17), vis(.22), A*0.055*2/3) + sparkle(vis(.84), vis(.30), A*0.04*2/3, .9) + sparkle(vis(.80), vis(.12), A*0.025*2/3, .8)
      + sparkle(vis(.13), vis(.42), A*0.022*2/3, .75) + "</svg>")
kh = A * 0.58; top = A * 0.205
fg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{A}" height="{A}" viewBox="0 0 {A} {A}">'
      f'<ellipse cx="{A/2}" cy="{top + 228*kh/222:.1f}" rx="{70*kh/222:.1f}" ry="{8*kh/222:.1f}" fill="#3B3566" opacity=".22"/>' + king_at(A/2, top, kh) + "</svg>")
asyncio.run(render({"master_1024": master}, S))
asyncio.run(render({"adaptive_bg_432": bg}, A))
asyncio.run(render({"adaptive_fg_432": fg}, A, transparent=True))
