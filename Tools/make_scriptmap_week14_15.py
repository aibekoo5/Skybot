"""Builds Docs/ScriptMap_Week14_15.png (same look as weeks 11-13): HTML + SVG arrows -> headless Chrome screenshot."""
import html, os, subprocess

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_HTML = os.path.join(os.environ.get("TEMP", "."), "scriptmap14.html")
OUT_PNG = os.path.join(ROOT, "Docs", "ScriptMap_Week14_15.png")
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"

COLS = {1: 50, 2: 520, 3: 1010, 4: 1520}
W = 370
HEADERS = {1: "DATA · ASSETS", 2: "UI (MENU · HUD)", 3: "CORE SYSTEMS", 4: "GAMEPLAY"}

SPEC = [
    ("strings", 1, "asset", "Localization/strings.txt", ["Resources · 85 rows · key = English text", "columns en · ru · kk", "{0} = value · \\n = new line"]),
    ("fonts", 1, "asset", "NotoSans SDF (+ Bold)", ["TMP default font, all scenes + prefabs", "ә ғ қ ң ө ұ ү һ і pre-made in atlas", "dynamic: new letters of player names"]),
    ("save", 1, "asset", "save.json (SaveData)", ["settings.language = en / ru / kk", "bonusHearts 0..1", "unlocked levels · best scores"]),
    ("admob", 1, "asset", "GoogleMobileAdsSettings", ["Android app id = Google TEST id", "ca-app-pub-3940256099942544~…"]),
    ("langbtn", 2, "script", "LanguageButtons", ["ENG · РУС · ҚАЗ (menu + settings)", "click → Loc.Set(lang)"]),
    ("loctext", 2, "script", "LocalizedText (54 texts)", ["key = the text in the scene", "OnEnable / Changed → Loc.T(key)"]),
    ("code", 2, "script", "Menu · LevelSelect · HUD", ["dynamic texts built in code:", "Loc.F(\"Coins: {0} / {1}\", a, b)"]),
    ("reward", 2, "script", "RewardButton (menu)", ["WATCH AD: +1 HEART", "disabled while a bonus is unused"]),
    ("banner", 2, "script", "BannerSpot", ["on MainMenuPanel + Win panel", "enable / disable → banner on / off"]),
    ("loc", 3, "core", "Loc", ["loads strings.txt once", "Current = save.settings.language", "T(key) · F(key, args)", "Set(lang) → SaveSoon + Changed"]),
    ("ads", 3, "core", "AdsManager", ["auto-created · DontDestroyOnLoad", "Banner: menu scene + BannerSpot", "Interstitial: BetweenLevels(next)", "  only if ≥ 180 s since the last", "Rewarded: Show(onReward) →", "  bonus ONLY in the reward callback"]),
    ("pools", 3, "core", "Pools (ObjectPool)", ["one UnityEngine.Pool per prefab", "Spawn / Despawn, not Instantiate", "POOL ON/OFF: tap or F2 (profiler)"]),
    ("save2", 4, "script", "SaveSystem", ["AddBonusHeart() after reward", "TakeBonusHearts() at level start"]),
    ("health", 4, "script", "Health · HUD", ["MaxHp = 3 + bonus heart", "4th heart only with the bonus"]),
    ("runner", 4, "script", "LevelRunner", ["Complete() → 2 s → LoadNext", "via AdsManager.BetweenLevels"]),
    ("shooter", 4, "script", "Shooter · Bullet", ["Start: Prewarm 24 bullets", "hit or life time → Despawn"]),
    ("enemyp", 4, "script", "EnemyBase · EnemyProjectile", ["Fire() → Pools.Spawn", "SphereCastNonAlloc (no GC)"]),
]
START = {"strings": 175, "fonts": 330, "save": 485, "admob": 640,
         "langbtn": 175, "loctext": 290, "code": 405, "reward": 520, "banner": 635,
         "loc": 175, "ads": 380, "pools": 650,
         "save2": 175, "health": 290, "runner": 405, "shooter": 520, "enemyp": 635}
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
s = A("strings", "r", 0.4); arrow([s, (450, s[1]), (450, 160), (985, 160), (985, 195), (jl, 195)], "Load", (424, 172))
sv = A("save", "r", 0.5); arrow([sv, (470, sv[1]), (470, 840), (1495, 840), (1495, A("save2", "l")[1]), A("save2", "l")], "JSON file ⇄ SaveSystem", (700, 835))
ad = A("admob", "r", 0.5); arrow([ad, (490, ad[1]), (490, 822), (985, 822), (985, A("ads", "l", 0.85)[1]), A("ads", "l", 0.85)], "app id (build)", (700, 817))
f = A("fonts", "r", 0.5); arrow([f, (500, f[1]), (500, A("loctext", "l", 0.6)[1]), A("loctext", "l", 0.6)], "font", (440, f[1] - 6))
arrow([A("langbtn", "r"), (960, A("langbtn", "r")[1]), (960, 215), (jl, 215)], "Loc.Set()", (900, A("langbtn", "r")[1] - 6))
arrow([(jl, 245), (940, 245), (940, A("loctext", "r")[1]), A("loctext", "r")], "Changed / T()", (895, A("loctext", "r")[1] - 6))
arrow([A("code", "r"), (950, A("code", "r")[1]), (950, 270), (jl, 270)], "F()", (900, A("code", "r")[1] - 6))
arrow([A("reward", "r"), (970, A("reward", "r")[1]), (970, 500), (jl, 500)], "ShowRewarded", (895, A("reward", "r")[1] - 6))
arrow([A("banner", "r"), (990, A("banner", "r")[1]), (990, 470), (jl, 470)], "SetBannerSpot", (895, A("banner", "r")[1] - 6))
arrow([(jr, 440), (1450, 440), (1450, A("save2", "l", 0.4)[1]), A("save2", "l", 0.4)], "onReward", (jr + 8, 434))
arrow([A("runner", "l"), (1420, A("runner", "l")[1]), (1420, 560), (jr, 560)], "BetweenLevels", (jr + 8, 554))
arrow([A("save2", "b"), A("health", "t")], "TakeBonusHearts", (A("save2", "b")[0] + 8, A("save2", "b")[1] + 18))
arrow([A("shooter", "l"), (1440, A("shooter", "l")[1]), (1440, 690), (jr, 690)], "Spawn / Despawn", (jr + 8, 684))
arrow([A("enemyp", "l"), (1460, A("enemyp", "l")[1]), (1460, 720), (jr, 720)], "Spawn / Despawn", (jr + 8, 714))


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
<h1>Cloud Strike — Release Script Map</h1><div class="week">Weeks 14–15</div>
<div class="sub">How ads, saves, languages and pooling talk to each other. Gameplay never calls the Google SDK or reads text files directly.</div>
{''.join(f'<div class="hdr" style="left:{COLS[c]}px">{h}</div>' for c, h in HEADERS.items())}
{svg()}
{''.join(box_html(k) for k in BOXES)}
<div class="legend"><span class="sw" style="background:#eee"></span> asset &nbsp; <span class="sw"></span> script
&nbsp; <span class="sw" style="background:#000"></span> core system &nbsp; → calls / reads</div>
<div class="foot">Ads policy: banner only on menu screens (hidden in levels and when a panel covers the menu), interstitial only between levels and ≥ 3 min apart, rewarded bonus only after the user-earned-reward callback, Google TEST ids only.<br>
Build: signed AAB (IL2CPP, ARM64, versionCode +1 per build), upload key + passwords in %USERPROFILE%/Keystores — outside the repo, *.keystore in .gitignore.<br>
Tools → Cloud Strike → Apply Release Pass · Smoke Test Release Pass (52 checks + store screenshots) · Release → Build Signed AAB + APK · Tools/make_store_assets.py (icon, feature graphic, PDF).</div>
</body></html>"""

open(OUT_HTML, "w", encoding="utf-8").write(page)
subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                f"--screenshot={OUT_PNG}", "--window-size=1920,1080", "file:///" + OUT_HTML.replace("\\", "/")],
               check=True, capture_output=True)
print("saved", OUT_PNG)
