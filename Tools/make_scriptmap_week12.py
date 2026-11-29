"""Builds Docs/ScriptMap_Week12.png (same look as week 11): HTML + SVG arrows -> headless Chrome screenshot."""
import os, subprocess, html

OUT_HTML = os.path.join(os.environ.get("TEMP", "."), "scriptmap12.html")
OUT_PNG = r"C:\Users\AIBEK\Unity\SkyBot\Docs\ScriptMap_Week12.png"
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"

COLS = {1: 50, 2: 530, 3: 1030, 4: 1520}
W = 360  # box width
HEADERS = {1: "DATA · ASSETS", 2: "GAMEPLAY (SOUND SOURCES)", 3: "AUDIO MANAGER", 4: "SETTINGS · PAUSE · SAVE"}

# (col, kind, title, lines); y is computed: height = 54 + 20 * lines
SPEC = [
    ("bank", 1, "asset", "SoundBank", ["Resources/SoundBank.asset", "mixer, groups, snapshots, clips"]),
    ("mixer", 1, "asset", "SkyBotMixer.mixer", [
        "Master  (exposed MasterVolume)",
        "├ Music  (MusicVolume) ← Music slider",
        "│  └ MusicBus  −8 dB · Lowpass",
        "└ SFX  (SfxVolume) ← Effects slider",
        "    └ SfxBus  −3 dB",
        "Snapshots: Normal / Paused",
        "Paused: music −16 dB, lowpass 700 Hz",
        "Update mode: Unscaled Time"]),
    ("clips", 1, "asset", "Audio clips", ["Audio/SFX · Audio/Music", "own (gen_sounds.py, CC0) + Pixabay", "sources and licenses in README.md"]),
    ("player", 2, "script", "Movement · Shooter · Health", ["jump ×2 · coin ×2 · shot · hurt · heal", "PlayVaried(): pitch 0.92–1.08 / 2 clips"]),
    ("foes", 2, "script", "Rifleman · MachineGun · Brawler", ["enter Aim / SpinUp / WindUp →", "wind-up sound 0.6–0.7 s before the hit"]),
    ("ebase", 2, "script", "EnemyBase", ["PlayTelegraphSound() · hit: 2 clips", "death → AudioManager.PlayAt()"]),
    ("boss", 2, "script", "Boss · BombHazard", ["death / explosion → PlayAt()", "through SfxBus (no PlayClipAtPoint)"]),
    ("flow", 2, "script", "LevelRunner · Health", ["level complete → PlayWin()", "you lose / time's up → PlayLose()"]),
    ("am", 3, "core", "AudioManager", [
        "created before the 1st scene, DontDestroyOnLoad",
        "sceneLoaded → menu or level music",
        "new track → crossfade A↔B, 1 s (cos/sin)",
        "same track → keeps playing, no restart",
        "every Button / Toggle → PlayClick()",
        "ApplyVolumes(): Log10(slider) × 20 dB",
        "SetPaused(): Paused / Normal snapshot"]),
    ("srcs", 3, "script", "Music A + B · UI source", ["music → MusicBus · UI, win, lose → SfxBus", "ignoreListenerPause: heard in pause"]),
    ("prof", 4, "script", "ProfileSettings", ["Music + Effects sliders (0..1)", "dB label: 0.5 → −6 dB"]),
    ("save", 4, "script", "SaveSystem", ["Settings.musicVolume · sfxVolume", "SaveSoon() 0.5 s · ApplyAudio()"]),
    ("json", 4, "script", "save.json", ['"musicVolume": 0.25,', '"sfxVolume": 0.5, "musicOn": true']),
    ("pause", 4, "script", "PauseMenu", ["Time.timeScale = 0", "AudioListener.pause → SFX stop"]),
]
START = {"bank": 185, "mixer": 285, "clips": 600, "player": 185, "foes": 318, "ebase": 452, "boss": 586, "flow": 720,
         "am": 285, "srcs": 600, "prof": 185, "save": 335, "json": 485, "pause": 635}
BOXES = {}
for key, col, kind, title, lines in SPEC:
    y0 = START[key]
    BOXES[key] = (col, y0, y0 + 54 + 20 * len(lines), kind, title, lines)


def box_html(key):
    col, y0, y1, kind, title, lines = BOXES[key]
    x = COLS[col]
    body = "<br>".join(html.escape(l).replace(" ", "&nbsp;") if l.startswith(("├", "│", "└", " ")) else html.escape(l) for l in lines)
    return f'<div class="box {kind}" style="left:{x}px;top:{y0}px;width:{W}px;height:{y1 - y0}px"><b>{html.escape(title)}</b><span>{body}</span></div>'


def edge(key, side, t=0.5):
    col, y0, y1, *_ = BOXES[key]
    x0 = COLS[col]
    return {"l": (x0, y0 + (y1 - y0) * t), "r": (x0 + W, y0 + (y1 - y0) * t),
            "t": (x0 + W * t, y0), "b": (x0 + W * t, y1)}[side]


ARROWS = []  # (points, label, label_pos)


def arrow(points, label="", lp=None):
    ARROWS.append((points, label, lp))


A = lambda k, side, t=0.5: edge(k, side, t)
am_l = COLS[3]; am_r = COLS[3] + W
# SoundBank → AudioManager (over the boxes)
s0 = A("bank", "r", 0.3); arrow([s0, (445, s0[1]), (445, 170), (985, 170), (985, 300), (am_l, 300)], "Resources.Load", (600, 165))
# AudioManager → mixer, in the row gap under Movement
arrow([(am_l, 298), (410, 298)], "SetFloat(dB) · snapshot.TransitionTo()", (545, 293))
# gameplay sources → SfxBus
f = A("foes", "l"); arrow([f, (410, f[1])])
ARROWS.append(([], "every source", (432, f[1] - 9)))
ARROWS.append(([], "→ SfxBus", (432, f[1] + 20)))
# EnemyBase / Boss / LevelRunner → AudioManager (bus at x 965)
for k in ("ebase", "boss", "flow"):
    s1 = A(k, "r"); arrow([s1, (965, s1[1])], "", None)
arrow([(965, A("flow", "r")[1]), (965, 470), (am_l, 470)])
for i, t in enumerate(("PlayAt()", "PlayWin()", "PlayLose()")):
    ARROWS.append(([], t, (970, 498 + i * 18)))
# AudioManager → sources
arrow([A("am", "b"), A("srcs", "t")], "plays", (1220, 585))
# ProfileSettings → SaveSystem → save.json
arrow([A("prof", "b", 0.25), A("save", "t", 0.25)], "SetMusicVolume / SetSfxVolume", (1622, 320))
arrow([A("save", "b", 0.25), A("json", "t", 0.25)], "SaveSoon() → JsonUtility", (1622, 470))
# SaveSystem → AudioManager
sv = A("save", "l"); arrow([sv, (am_r, sv[1])])
ARROWS.append(([], "ApplyAudio()", (am_r + 30, sv[1] - 9)))
ARROWS.append(([], "→ ApplyVolumes()", (am_r + 14, sv[1] + 21)))
# PauseMenu → AudioManager
pm = A("pause", "l"); arrow([pm, (1465, pm[1]), (1465, 500), (am_r, 500)])
ARROWS.append(([], "SetPaused()", (am_r + 4, 530)))


def svg():
    out = ['<svg width="1920" height="1080" style="position:absolute;left:0;top:0">',
           '<defs><marker id="ah" markerWidth="12" markerHeight="12" refX="11" refY="6" orient="auto">'
           '<path d="M0,0 L12,6 L0,12 z" fill="#000"/></marker></defs>']
    for pts, label, lp in ARROWS:
        if pts:
            d = " ".join(f"{x},{y}" for x, y in pts)
            out.append(f'<polyline points="{d}" fill="none" stroke="#000" stroke-width="2" marker-end="url(#ah)"/>' if len(pts)>1 and pts[-1][0] not in (965,) else f'<polyline points="{d}" fill="none" stroke="#000" stroke-width="2"/>')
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
.box{{position:absolute;border:2px solid #000;padding:10px 16px;box-sizing:border-box}}
.box b{{display:block;font-size:21px;margin-bottom:4px;line-height:26px}}
.box span{{font-size:15px;line-height:20px;color:#222;white-space:nowrap}}
.asset{{background:#eee}} .script{{background:#fff}}
.core{{background:#000;color:#fff}} .core span{{color:#fff}}
.lab{{font-size:13px;font-style:italic}}
.legend{{position:absolute;top:900px;font-size:17px;display:flex;align-items:center;gap:8px}}
.sw{{width:20px;height:20px;border:2px solid #000;display:inline-block}}
.foot{{position:absolute;left:50px;top:950px;font-size:17px;color:#222;width:1820px;line-height:26px}}
</style></head><body>
<h1>Cloud Strike — Sound Script Map</h1><div class="week">Week 12</div>
<div class="sub">What talks to what: one AudioManager owns the music, the mixer volumes and the pause; every AudioSource goes through the AudioMixer</div>
{''.join(f'<div class="hdr" style="left:{COLS[c]}px">{h}</div>' for c, h in HEADERS.items())}
{''.join(box_html(k) for k in BOXES)}
{svg()}
<div class="legend" style="left:50px"><span class="sw" style="background:#eee"></span> asset (.asset / .mixer / clips) &nbsp;
<span class="sw"></span> script / file &nbsp; <span class="sw" style="background:#000"></span> AudioManager (centre of sound) &nbsp; → calls / routes to</div>
<div class="foot">8 events: jump · hit · pickup · enemy wind-up · death · UI click · win · lose. Repeated sounds: pitch 0.92–1.08 or a 2nd clip; the wind-up keeps pitch 1 so the player learns it.<br>
Why two groups per branch: an exposed parameter is not controlled by snapshots → the slider sits on Music / SFX, the mix and the Paused snapshot on MusicBus / SfxBus.<br>
Tools → Cloud Strike → Build Sound Pass (mixer, routing, slider) · Smoke Test Sound Pass (19 checks).</div>
</body></html>"""

open(OUT_HTML, "w", encoding="utf-8").write(page)
subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                f"--screenshot={OUT_PNG}", "--window-size=1920,1080", "file:///" + OUT_HTML.replace("\\", "/")], check=True,
               capture_output=True)
print("saved", OUT_PNG)
