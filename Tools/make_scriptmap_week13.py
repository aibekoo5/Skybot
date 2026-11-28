"""Builds Docs/ScriptMap_Week13.png (same look as weeks 11-12): HTML + SVG arrows -> headless Chrome screenshot."""
import html, os, subprocess

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_HTML = os.path.join(os.environ.get("TEMP", "."), "scriptmap13.html")
OUT_PNG = os.path.join(ROOT, "Docs", "ScriptMap_Week13.png")
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"

COLS = {1: 50, 2: 520, 3: 1010, 4: 1520}
W = 370
HEADERS = {1: "DATA · ASSETS", 2: "GAMEPLAY EVENTS", 3: "JUICE (CORE)", 4: "CAMERA · RENDER · PAUSE"}

SPEC = [
    ("set", 1, "asset", "JuiceSettings", ["Resources/JuiceSettings.asset", "8 FX prefabs + pool sizes  → Resources.Load",
                                          "shake: max 0.35 m, 3°, trauma²", "hit stop 0.05–0.12 s, scale 0.05"]),
    ("fx", 1, "asset", "FX prefabs (8)", ["Hit · Muzzle · Pickup · Heal", "Death · Land · Win · Hurt  → pooled at start",
                                         "URP Particles/Unlit: additive HDR ×2", "or alpha (smoke, dust, confetti)"]),
    ("sg", 1, "asset", "CS_HitFlash.shadergraph", ["Base = lerp(Map×Color, Flash, Amount)", "Emission = Flash×Amount×(Fresnel+0.4)",
                                                  "Lit · enemies + boss materials"]),
    ("vp", 1, "asset", "JuiceVolumeProfile", ["Bloom thr 1.05 · int 0.55 · ¼ res", "Color Adj. contrast 12 · sat 14",
                                              "Vignette 0.24 · Tonemap Neutral"]),
    ("shoot", 2, "script", "Shooter · Bullet", ["shot → Muzzle (gun tip)", "hit → Hit sparks (back along velocity)"]),
    ("move", 2, "script", "Movement", ["coin → Pickup · jump → small Land", "landing ≥ 3 m/s → Land, ≥ 8 → Shake"]),
    ("hp", 2, "script", "Health", ["hurt → Hurt + Shake 0.45 + HitStop 0.05", "heart → Heal"]),
    ("enemy", 2, "script", "EnemyBase", ["hit → _FlashAmount (MPB, 0.1 s)", "die → Death + Shake 0.4 + HitStop 0.06"]),
    ("boss", 2, "script", "Boss · LevelRunner", ["boss hit → HitFlash + Shake 0.12", "boss die → Death ×2, HitStop 0.12", "level complete → Win confetti"]),
    ("juice", 3, "core", "Juice", ["created before the 1st scene", "DontDestroyOnLoad",
                                   "Play(kind, pos): pool, round robin,", "  no Instantiate during play",
                                   "Shake(trauma): Perlin, unscaled time", "HitStop(s): timeScale 0.05 →",
                                   "  ALWAYS back to 1 (unscaled clock)", "never during pause · reset on load",
                                   "Enabled: F1 / tap FPS = before/after"]),
    ("fps", 3, "script", "FpsCounter", ["own Canvas, bottom centre", "0.5 s average · targetFrameRate 60",
                                        "tap → Juice.Toggle()"]),
    ("cam", 4, "script", "CameraFollow", ["LateUpdate: + ShakeOffset · ShakeRoll", "(camera space, after orbit + walls)"]),
    ("pause", 4, "script", "PauseMenu", ["IsPaused · timeScale 0", "pause wins over hit stop"]),
    ("vol", 4, "script", "JuiceVolume", ["global URP Volume in every scene", "weight = Juice.Enabled ? 1 : 0"]),
    ("flash", 4, "script", "Renderers (MPB)", ["enemy: flash > telegraph > normal", "boss: HitFlash fades on unscaled time",
                                               "one shared material, no new ones"]),
]
START = {"set": 175, "fx": 335, "sg": 495, "vp": 640,
         "shoot": 175, "move": 290, "hp": 405, "enemy": 520, "boss": 635,
         "juice": 175, "fps": 545,
         "cam": 175, "pause": 300, "vol": 425, "flash": 550}
BOXES = {}
for key, col, kind, title, lines in SPEC:
    y0 = START[key]
    BOXES[key] = (col, y0, y0 + 54 + 20 * len(lines), kind, title, lines)


def box_html(key):
    col, y0, y1, kind, title, lines = BOXES[key]
    body = "<br>".join(html.escape(l).replace("  ", "&nbsp;&nbsp;") for l in lines)
    return (f'<div class="box {kind}" style="left:{COLS[col]}px;top:{y0}px;width:{W}px;height:{y1 - y0}px">'
            f'<b>{html.escape(title)}</b><span>{body}</span></div>')


def A(key, side, t=0.5):
    col, y0, y1, *_ = BOXES[key]
    x0 = COLS[col]
    return {"l": (x0, y0 + (y1 - y0) * t), "r": (x0 + W, y0 + (y1 - y0) * t),
            "t": (x0 + W * t, y0), "b": (x0 + W * t, y1)}[side]


ARROWS = []


def arrow(points, label="", lp=None, head=True):
    ARROWS.append((points, label, lp, head))


jl, jr = COLS[3], COLS[3] + W
# assets -> users
s = A("set", "r", 0.35); arrow([s, (450, s[1]), (450, 160), (985, 160), (985, 195), (jl, 195)])
f = A("fx", "r", 0.5); arrow([f, (470, f[1]), (470, 168), (975, 168), (975, 225), (jl, 225)])
g = A("sg", "r", 0.5); arrow([g, (480, g[1]), (480, 790), (1490, 790), (1490, A("flash", "l")[1]), A("flash", "l")], "materials (builder)", (1000, 785))
v = A("vp", "r", 0.5); arrow([v, (495, v[1]), (495, 810), (1500, 810), (1500, A("vol", "l")[1]), A("vol", "l")], "sharedProfile", (1000, 805))
# gameplay -> Juice (bus at x 960)
for k in ("shoot", "move", "hp", "enemy", "boss"):
    p = A(k, "r"); arrow([p, (960, p[1])], head=False)
arrow([(960, A("boss", "r")[1]), (960, 400), (jl, 400)])
for i, t in enumerate(("Juice.Play()", "Juice.Shake()", "Juice.HitStop()")):
    ARROWS.append(([], t, (966, 430 + i * 18), False))
e = A("enemy", "r", 0.25); arrow([e, (940, e[1]), (940, 770), (1480, 770), (1480, A("flash", "l", 0.3)[1]), A("flash", "l", 0.3)], "SetPropertyBlock", (1000, 765))
# Juice -> camera / time / volume
c = A("cam", "l"); arrow([(jr, c[1]), c], "ShakeOffset", (jr + 8, c[1] - 8))
p = A("pause", "l"); arrow([p, (jr, p[1])], "IsPaused", (jr + 8, p[1] - 8))
vv = A("vol", "l", 0.3); arrow([(jr, vv[1]), vv], "EnabledChanged", (jr + 8, vv[1] - 8))
arrow([A("fps", "t"), A("juice", "b")], "Toggle()", (A("fps", "t")[0] + 8, A("fps", "t")[1] - 14))


def svg():
    out = ['<svg width="1920" height="1080" style="position:absolute;left:0;top:0">',
           '<defs><marker id="ah" markerWidth="12" markerHeight="12" refX="11" refY="6" orient="auto">'
           '<path d="M0,0 L12,6 L0,12 z" fill="#000"/></marker></defs>']
    for pts, label, lp, head in ARROWS:
        if len(pts) > 1:
            d = " ".join(f"{x},{y}" for x, y in pts)
            mk = ' marker-end="url(#ah)"' if head else ""
            out.append(f'<polyline points="{d}" fill="none" stroke="#000" stroke-width="2"{mk}/>')
        if label:
            out.append(f'<text x="{lp[0]}" y="{lp[1]}" class="lab">{html.escape(label)}</text>')
    out.append("</svg>")
    return "\n".join(out)


page = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><style>
body{{margin:0;width:1920px;height:1080px;background:#fff;font-family:'Segoe UI',Arial,sans-serif;position:relative;overflow:hidden}}
h1{{position:absolute;left:50px;top:18px;margin:0;font-size:44px;font-weight:900}}
.week{{position:absolute;right:50px;top:38px;font-size:26px}}
.sub{{position:absolute;left:50px;top:80px;font-size:18px;color:#222}}
.hdr{{position:absolute;top:113px;height:40px;width:{W}px;background:#000;color:#fff;font-weight:700;letter-spacing:3px;
     font-size:18px;display:flex;align-items:center;justify-content:center}}
.box{{position:absolute;border:2px solid #000;padding:10px 16px;box-sizing:border-box;background:#fff}}
.box b{{display:block;font-size:21px;margin-bottom:4px;line-height:26px}}
.box span{{font-size:15px;line-height:20px;color:#222;white-space:nowrap}}
.asset{{background:#eee}} .core{{background:#000;color:#fff}} .core span{{color:#fff}}
.lab{{font-size:13px;font-style:italic}}
.legend{{position:absolute;top:860px;left:50px;font-size:17px;display:flex;align-items:center;gap:8px}}
.sw{{width:20px;height:20px;border:2px solid #000;display:inline-block}}
.foot{{position:absolute;left:50px;top:905px;font-size:17px;color:#222;width:1820px;line-height:26px}}
</style></head><body>
<h1>Cloud Strike — Juice Script Map</h1><div class="week">Week 13</div>
<div class="sub">Gameplay scripts only say WHAT happened; one Juice manager decides how it looks: particles, shake, hit stop. Numbers live in JuiceSettings.</div>
{''.join(f'<div class="hdr" style="left:{COLS[c]}px">{h}</div>' for c, h in HEADERS.items())}
{svg()}
{''.join(box_html(k) for k in BOXES)}
<div class="legend"><span class="sw" style="background:#eee"></span> asset &nbsp; <span class="sw"></span> script
&nbsp; <span class="sw" style="background:#000"></span> Juice (centre of feel) &nbsp; → calls / reads</div>
<div class="foot">Readability: particles max ¼ of the screen (maxParticleSize), UI is an Overlay canvas (vignette and bloom never cover the controls), enemy wind-up flash stays even with FX OFF.<br>
Performance: no Instantiate during play (pools made at start), one shared material per enemy part (MaterialPropertyBlock), bloom at ¼ resolution without high-quality filtering.<br>
Tools → Cloud Strike → Build Juice Pass (FX, shader materials, volumes) · Smoke Test Juice Pass (37 checks, before/after PNG in Logs/SmokeTest).</div>
</body></html>"""

open(OUT_HTML, "w", encoding="utf-8").write(page)
subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                f"--screenshot={OUT_PNG}", "--window-size=1920,1080", "file:///" + OUT_HTML.replace("\\", "/")],
               check=True, capture_output=True)
print("saved", OUT_PNG)
