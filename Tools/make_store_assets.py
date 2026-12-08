"""Builds the Play Store kit in Docs/Store (week 14-15 release sprint).

icon_512.png (+ Assets/Texture/Icon/app_icon.png), feature_graphic_{en,ru,kk}.png (1024x500),
privacy-policy/index.html, store_page.html -> CloudStrike_StorePage.pdf.
Screenshots come from Tools -> Cloud Strike -> Smoke Test Release Pass (Docs/Store/screenshots).
Rendering = HTML/SVG -> headless Chrome, like the script maps.
"""
import base64
import os
import shutil
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
STORE = os.path.join(ROOT, "Docs", "Store")
SHOTS = os.path.join(STORE, "screenshots")
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
FONT_REG = os.path.join(ROOT, "Assets", "Fonts", "NotoSans-Regular.ttf")
FONT_BOLD = os.path.join(ROOT, "Assets", "Fonts", "NotoSans-Bold.ttf")
PRIVACY_URL = "https://aibekoo5.github.io/Skybot/privacy-policy/"
CONTACT_URL = "https://github.com/aibekoo5/Skybot/issues"
PACKAGE = "com.kemel.cloudstrike"

LISTING = {
    "en": {
        "lang": "English (en-US)",
        "name": "Cloud Strike: Sky Battle",
        "short": "Run, jump and shoot on islands above the clouds. Beat the boss!",
        "full": """Cloud Strike is a third-person action game on islands that float above the clouds.

• 4 levels: Outpost, Sky Islands, Spike Bridge and Boss Arena
• 3 kinds of enemies, each with its own behaviour: riflemen patrol and aim, machine-gun turrets fire in bursts, brawlers rush at you
• A boss fight with two phases, fireballs and falling rocks
• Simple touch controls: joystick, JUMP and FIRE
• Progress, best scores and settings are saved on your device
• Play in Kazakh, Russian or English — switch any time in Settings
• Short levels, good for a quick game

You can watch an optional ad in the menu to get a bonus heart for the next level.
The game contains ads. No account, no in-app purchases.""",
        "tagline": "Run. Jump. Shoot. Beat the boss.",
    },
    "ru": {
        "lang": "Русский (ru-RU)",
        "name": "Cloud Strike: Небесный бой",
        "short": "Беги, прыгай и стреляй на островах над облаками. Победи босса!",
        "full": """Cloud Strike — экшен от третьего лица на островах, которые парят над облаками.

• 4 уровня: Застава, Небесные острова, Мост с шипами и Арена босса
• 3 вида врагов со своим поведением: стрелки патрулируют и целятся, пулемётные турели бьют очередями, громилы бегут прямо на тебя
• Битва с боссом в две фазы: огненные шары и падающие камни
• Простое управление: джойстик, ПРЫЖОК и ОГОНЬ
• Прогресс, рекорды и настройки сохраняются на устройстве
• Играй на казахском, русском или английском — язык меняется в Настройках
• Короткие уровни — удобно сыграть в любую минуту

В меню можно посмотреть рекламу по желанию и получить бонусное сердце на следующий уровень.
В игре есть реклама. Без аккаунта и без покупок.""",
        "tagline": "Беги. Прыгай. Стреляй. Победи босса.",
    },
    "kk": {
        "lang": "Қазақ тілі (kk)",
        "name": "Cloud Strike: Аспан шайқасы",
        "short": "Бұлттың үстіндегі аралдарда жүгір, секір және ат. Боссты жең!",
        "full": """Cloud Strike — бұлттың үстінде қалқып тұрған аралдардағы үшінші тұлғадан ойналатын экшен ойын.

• 4 деңгей: Бекет, Аспан аралдары, Тікенді көпір және Босс аренасы
• Әрқайсысының өз мінезі бар 3 түрлі жау: атқыштар күзетіп, көздейді, пулемет турельдері кезекпен атады, төбелесқұмарлар саған тура жүгіреді
• Екі кезеңнен тұратын босс шайқасы: от шарлары мен құлаған тастар
• Қарапайым басқару: джойстик, СЕКІР және АТУ
• Прогресс, рекордтар мен баптаулар құрылғыда сақталады
• Қазақ, орыс немесе ағылшын тілінде ойна — тілді Баптауларда кез келген уақытта ауыстыр
• Қысқа деңгейлер — кез келген сәтте ойнауға ыңғайлы

Мәзірде қалауың бойынша жарнама көрсең, келесі деңгейге бонус жүрек аласың.
Ойында жарнама бар. Аккаунт та, сатып алу да жоқ.""",
        "tagline": "Жүгір. Секір. Ат. Боссты жең.",
    },
}

SCREENSHOT_ORDER = ["level1_kk", "level2_ru", "level3_en", "boss_kk", "menu_kk", "level_select_kk", "settings_kk", "menu_ru", "menu_en"]


def check_limits():
    for code, l in LISTING.items():
        assert len(l["name"]) <= 30, (code, "name", len(l["name"]))
        assert len(l["short"]) <= 80, (code, "short", len(l["short"]))
        assert len(l["full"]) <= 4000, (code, "full", len(l["full"]))


def data_uri(path, mime="image/png"):
    with open(path, "rb") as f:
        return f"data:{mime};base64," + base64.b64encode(f.read()).decode()


def font_css():
    return (f"@font-face{{font-family:'Noto';src:url('{data_uri(FONT_REG, 'font/ttf')}');font-weight:400}}"
            f"@font-face{{font-family:'Noto';src:url('{data_uri(FONT_BOLD, 'font/ttf')}');font-weight:700}}")


def render(html, out_png, w, h):
    tmp = out_png + ".html"
    with open(tmp, "w", encoding="utf-8") as f:
        f.write(html)
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                    "--default-background-color=00000000", f"--screenshot={out_png}", f"--window-size={w},{h}",
                    "file:///" + tmp.replace("\\", "/")], check=True, capture_output=True)
    os.remove(tmp)
    print("saved", os.path.relpath(out_png, ROOT))


def pdf(html_path, out_pdf):
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                    f"--print-to-pdf={out_pdf}", "file:///" + html_path.replace("\\", "/")],
                   check=True, capture_output=True)
    print("saved", os.path.relpath(out_pdf, ROOT))


EMBLEM = """
<svg viewBox="0 0 512 512" xmlns="http://www.w3.org/2000/svg">
 <defs>
  <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
   <stop offset="0" stop-color="#0C1838"/><stop offset="0.55" stop-color="#2560C8"/><stop offset="1" stop-color="#8CC8FF"/>
  </linearGradient>
  <radialGradient id="glow" cx="0.5" cy="0.42" r="0.5">
   <stop offset="0" stop-color="#FFD36B" stop-opacity="0.55"/><stop offset="1" stop-color="#FFD36B" stop-opacity="0"/>
  </radialGradient>
  <filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="8" stdDeviation="8" flood-color="#06102A" flood-opacity="0.55"/></filter>
 </defs>
 <rect width="512" height="512" fill="url(#sky)"/>
 <circle cx="256" cy="215" r="230" fill="url(#glow)"/>
 <g fill="#FFFFFF" opacity="0.95">
  <ellipse cx="70" cy="500" rx="140" ry="60"/><ellipse cx="240" cy="520" rx="160" ry="60"/>
  <ellipse cx="430" cy="495" rx="150" ry="62"/><ellipse cx="340" cy="470" rx="80" ry="42"/><ellipse cx="140" cy="468" rx="74" ry="40"/>
 </g>
 <g filter="url(#sh)">
  <path d="M110 330 L210 170 L300 300 L360 230 L430 330 Z" fill="#3E7D3A"/>
  <path d="M110 330 L430 330 L400 365 L140 365 Z" fill="#7A4B2C"/>
  <path d="M140 365 L400 365 L330 410 L210 410 Z" fill="#5C6470"/>
 </g>
 <g filter="url(#sh)" fill="none" stroke="#FFB021" stroke-linecap="round">
  <circle cx="256" cy="200" r="112" stroke-width="22"/>
  <line x1="256" y1="58" x2="256" y2="128" stroke-width="22"/><line x1="256" y1="272" x2="256" y2="342" stroke-width="22"/>
  <line x1="114" y1="200" x2="184" y2="200" stroke-width="22"/><line x1="328" y1="200" x2="398" y2="200" stroke-width="22"/>
 </g>
 <path filter="url(#sh)" d="M272 120 L218 212 L254 212 L236 284 L300 182 L262 182 Z" fill="#FFFFFF"/>
</svg>"""


def icon():
    out = os.path.join(STORE, "icon_512.png")
    svg = EMBLEM.replace('<svg ', '<svg width="512" height="512" ')
    html = "<html><body style='margin:0;width:512px;height:512px;overflow:hidden'>" + svg + "</body></html>"
    render(html, out, 512, 512)
    dst_dir = os.path.join(ROOT, "Assets", "Texture", "Icon")
    os.makedirs(dst_dir, exist_ok=True)
    shutil.copy(out, os.path.join(dst_dir, "app_icon.png"))


def feature(code):
    l = LISTING[code]
    shot = os.path.join(SHOTS, {"en": "level3_en.png", "ru": "level2_ru.png", "kk": "level1_kk.png"}[code])
    out = os.path.join(STORE, f"feature_graphic_{code}.png")
    logo = EMBLEM.replace('<svg ', '<svg width="118" height="118" ')
    html = f"""<html><head><meta charset="utf-8"><style>{font_css()}
body{{margin:0;width:1024px;height:500px;overflow:hidden;font-family:'Noto';
 background:linear-gradient(180deg,#0C1838 0%,#2560C8 60%,#8CC8FF 100%);position:relative}}
.cloud{{position:absolute;background:#fff;border-radius:50%;opacity:.9}}
.shot{{position:absolute;right:-50px;top:70px;width:560px;height:315px;border-radius:22px;overflow:hidden;
 transform:rotate(-4deg);box-shadow:0 24px 50px rgba(5,12,40,.55);border:6px solid rgba(255,255,255,.9)}}
.shot img{{width:100%;height:100%;object-fit:cover}}
.logo{{position:absolute;left:46px;top:84px;width:118px;height:118px;border-radius:26px;overflow:hidden;box-shadow:0 10px 26px rgba(0,0,0,.4)}}
h1{{position:absolute;left:46px;top:218px;margin:0;font-size:60px;line-height:66px;color:#fff;font-weight:700;letter-spacing:1px;
 text-shadow:0 6px 18px rgba(4,10,35,.55)}}
.tag{{position:absolute;left:50px;top:292px;font-size:28px;line-height:36px;color:#FFB021;font-weight:700;width:420px;text-shadow:0 3px 10px rgba(4,10,35,.5)}}
.langs{{position:absolute;left:50px;top:410px;font-size:20px;color:#0C1838;font-weight:700}}
.langs span{{background:#fff;border-radius:14px;padding:6px 14px;margin-right:8px}}
</style></head><body>
<div class="cloud" style="left:-60px;top:420px;width:380px;height:160px"></div>
<div class="cloud" style="left:220px;top:440px;width:420px;height:150px"></div>
<div class="cloud" style="left:620px;top:445px;width:460px;height:150px"></div>
<div class="shot"><img src="{data_uri(shot)}"></div>
<div class="logo">{logo}</div>
<h1>CLOUD STRIKE</h1>
<div class="tag">{l['tagline']}</div>
<div class="langs"><span>ҚАЗ</span><span>РУС</span><span>ENG</span></div>
</body></html>"""
    render(html, out, 1024, 500)


PRIVACY = {
    "en": ("Privacy policy", """<p>This policy explains what data the game <b>Cloud Strike</b> (package <code>{pkg}</code>) uses.</p>
<h3>Data the game itself keeps</h3><p>Your progress, best scores, player name, colour, language and sound settings are saved only on your device
(file <code>save.json</code>). They are never sent to us. Deleting the game deletes this data.</p>
<h3>Advertising (Google AdMob)</h3><p>The game shows ads from Google AdMob: a banner in the menus, a full-screen ad between levels
(not more often than every 3 minutes) and an optional rewarded ad. To show and measure ads, the Google Mobile Ads SDK may collect
the advertising ID, IP address, device and app information and ad interactions. This data goes to Google, not to us.
See <a href="https://policies.google.com/technologies/partner-sites">How Google uses information from apps that use its services</a>.
You can reset or delete your advertising ID in the Android settings (Google → Ads).</p>
<h3>Children</h3><p>The game is not made for children under 13 and we do not knowingly collect data from them.</p>
<h3>No accounts, no purchases</h3><p>The game has no sign-in, no chat and no in-app purchases.</p>
<h3>Contact</h3><p>Questions: <a href="{contact}">{contact}</a></p>"""),
    "ru": ("Политика конфиденциальности", """<p>Здесь описано, какие данные использует игра <b>Cloud Strike</b> (пакет <code>{pkg}</code>).</p>
<h3>Данные самой игры</h3><p>Прогресс, рекорды, имя игрока, цвет, язык и настройки звука сохраняются только на устройстве
(файл <code>save.json</code>) и никуда не отправляются. При удалении игры эти данные удаляются.</p>
<h3>Реклама (Google AdMob)</h3><p>В игре показывается реклама Google AdMob: баннер в меню, полноэкранная реклама между уровнями
(не чаще одного раза в 3 минуты) и реклама с наградой по желанию игрока. Для показа рекламы Google Mobile Ads SDK может собирать
рекламный идентификатор, IP-адрес, сведения об устройстве и приложении и взаимодействие с рекламой. Эти данные получает Google, а не мы.
Подробнее: <a href="https://policies.google.com/technologies/partner-sites">как Google использует данные приложений-партнёров</a>.
Рекламный идентификатор можно сбросить или удалить в настройках Android (Google → Реклама).</p>
<h3>Дети</h3><p>Игра не предназначена для детей младше 13 лет, и мы сознательно не собираем их данные.</p>
<h3>Без аккаунтов и покупок</h3><p>В игре нет входа в аккаунт, чата и покупок.</p>
<h3>Связь</h3><p>Вопросы: <a href="{contact}">{contact}</a></p>"""),
    "kk": ("Құпиялық саясаты", """<p>Бұл бетте <b>Cloud Strike</b> ойыны (пакет <code>{pkg}</code>) қандай деректерді қолданатыны жазылған.</p>
<h3>Ойынның өз деректері</h3><p>Прогресс, рекордтар, ойыншы аты, түс, тіл және дыбыс баптаулары тек құрылғыда сақталады
(<code>save.json</code> файлы) және ешқайда жіберілмейді. Ойынды өшірсеңіз, бұл деректер де өшеді.</p>
<h3>Жарнама (Google AdMob)</h3><p>Ойында Google AdMob жарнамасы көрсетіледі: мәзірде баннер, деңгейлер арасында толық экранды жарнама
(3 минутта бір реттен жиі емес) және ойыншы қаласа ғана көретін марапатты жарнама. Жарнаманы көрсету үшін Google Mobile Ads SDK
жарнама идентификаторын, IP-мекенжайды, құрылғы мен қолданба туралы мәліметтерді және жарнамамен әрекеттесуді жинауы мүмкін.
Бұл деректерді біз емес, Google алады. Толығырақ: <a href="https://policies.google.com/technologies/partner-sites">Google серіктес қолданбалардың деректерін қалай пайдаланады</a>.
Жарнама идентификаторын Android баптауларында (Google → Жарнама) қалпына келтіруге немесе өшіруге болады.</p>
<h3>Балалар</h3><p>Ойын 13 жасқа толмаған балаларға арналмаған, біз олардың деректерін әдейі жинамаймыз.</p>
<h3>Аккаунт пен сатып алу жоқ</h3><p>Ойында аккаунтқа кіру, чат және ойын ішіндегі сатып алу жоқ.</p>
<h3>Байланыс</h3><p>Сұрақтар: <a href="{contact}">{contact}</a></p>"""),
}


def privacy():
    d = os.path.join(STORE, "privacy-policy")
    os.makedirs(d, exist_ok=True)
    sections = []
    for code in ("kk", "ru", "en"):
        title, body = PRIVACY[code]
        sections.append(f'<section id="{code}" lang="{code}"><h2>{title}</h2>{body.format(pkg=PACKAGE, contact=CONTACT_URL)}</section>')
    html = f"""<!DOCTYPE html><html lang="kk"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1"><title>Cloud Strike — Privacy policy</title>
<style>body{{font-family:system-ui,'Segoe UI',Roboto,'Noto Sans',sans-serif;max-width:760px;margin:0 auto;padding:24px 18px 60px;line-height:1.55;color:#1d2433}}
header{{display:flex;align-items:center;gap:14px}} header img{{width:64px;height:64px;border-radius:14px}}
nav a{{margin-right:14px;font-weight:600}} section{{border-top:1px solid #dde3ee;margin-top:28px;padding-top:6px}}
h3{{margin-bottom:4px}} code{{background:#eef2f8;padding:1px 5px;border-radius:4px}} .upd{{color:#5b6475;font-size:14px}}</style></head>
<body><header><img src="icon_512.png" alt=""><div><h1 style="margin:0">Cloud Strike</h1>
<div class="upd">Updated / Жаңартылды / Обновлено: 8 Dec 2026</div></div></header>
<nav><a href="#kk">Қазақша</a><a href="#ru">Русский</a><a href="#en">English</a></nav>
{''.join(sections)}</body></html>"""
    with open(os.path.join(d, "index.html"), "w", encoding="utf-8") as f:
        f.write(html)
    shutil.copy(os.path.join(STORE, "icon_512.png"), os.path.join(d, "icon_512.png"))
    print("saved", os.path.relpath(os.path.join(d, "index.html"), ROOT))


def store_page():
    shots = [s for s in SCREENSHOT_ORDER if os.path.exists(os.path.join(SHOTS, s + ".png"))]
    if len(shots) < 4:
        sys.exit("Need 4+ screenshots in Docs/Store/screenshots: run Tools -> Cloud Strike -> Smoke Test Release Pass first")

    def listing(code):
        l = LISTING[code]
        full = l["full"].replace("\n", "<br>")
        return f"""<div class="lang"><h2>{l['lang']}</h2>
<table><tr><th>App name</th><td><b>{l['name']}</b> <span class="n">{len(l['name'])}/30</span></td></tr>
<tr><th>Short description</th><td>{l['short']} <span class="n">{len(l['short'])}/80</span></td></tr>
<tr><th>Full description</th><td>{full} <span class="n">{len(l['full'])}/4000</span></td></tr>
<tr><th>Feature graphic</th><td><img class="fg" src="feature_graphic_{code}.png"></td></tr></table></div>"""

    html = f"""<!DOCTYPE html><html><head><meta charset="utf-8"><title>Cloud Strike — store page draft</title><style>{font_css()}
@page{{size:A4;margin:14mm}} body{{font-family:'Noto';color:#1b2232;font-size:11.5px;line-height:1.45}}
h1{{font-size:26px;margin:0}} h2{{font-size:17px;margin:18px 0 6px;color:#1f4fae}} .head{{display:flex;gap:16px;align-items:center}}
.head img{{width:96px;height:96px;border-radius:20px}} .sub{{color:#5b6475}}
table{{border-collapse:collapse;width:100%}} th{{text-align:left;vertical-align:top;width:150px;padding:5px 8px;background:#eef2f8}}
td{{padding:5px 8px;border-bottom:1px solid #e3e8f0}} .n{{color:#8a93a8;font-size:10px;margin-left:6px}}
.fg{{width:100%;max-width:520px;border-radius:8px}} .shots{{display:grid;grid-template-columns:1fr 1fr;gap:8px}}
.shots figure{{margin:0}} .shots img{{width:100%;border-radius:6px}} figcaption{{font-size:10px;color:#5b6475}}
.lang{{page-break-inside:avoid}} .brk{{page-break-before:always}} .ok{{color:#178a3a;font-weight:700}}</style></head><body>
<div class="head"><img src="icon_512.png"><div><h1>Cloud Strike — Google Play store page (draft)</h1>
<div class="sub">Everything up to the Publish button · Assignment 14–15 Release Sprint · Game Development Fundamentals</div></div></div>

<h2>App details</h2><table>
<tr><th>Package</th><td>{PACKAGE}</td></tr>
<tr><th>Version</th><td>1.0.0 · signed Android App Bundle (IL2CPP, ARM64) · min Android 8.0 (API 26)</td></tr>
<tr><th>Category</th><td>Game → Action · Tags: Action, Shooter, Platformer, Offline</td></tr>
<tr><th>Price</th><td>Free · no in-app purchases</td></tr>
<tr><th>Contains ads</th><td>Yes — Google AdMob (development uses Google TEST ids only)</td></tr>
<tr><th>Languages</th><td>Kazakh (kk), Russian (ru-RU), English (en-US) — store page and the whole game UI</td></tr>
<tr><th>Target audience</th><td>13+ (not designed for children)</td></tr>
<tr><th>Content rating</th><td>Questionnaire answers: fantasy/cartoon violence against human-like characters, no blood, no gambling, no user chat → expected PEGI 12 / ESRB Teen / IARC 12+</td></tr>
<tr><th>Privacy policy</th><td><a href="{PRIVACY_URL}">{PRIVACY_URL}</a></td></tr>
<tr><th>Data safety</th><td>Collected and shared by the AdMob SDK: Device or other IDs (advertising ID), app interactions, diagnostics — purpose: advertising, analytics of ads. Encrypted in transit. The game's own save data stays on the device. No account, deletion = uninstall.</td></tr>
<tr><th>Graphics</th><td>Icon 512×512 PNG · feature graphic 1024×500 (kk/ru/en) · {len(shots)} phone screenshots 1920×1080 (16:9) <span class="ok">✓</span></td></tr>
</table>
{listing('kk')}{listing('ru')}{listing('en')}
<h2 class="brk">Screenshots (from the game, 1920×1080)</h2><div class="shots">
{''.join(f'<figure><img src="screenshots/{s}.png"><figcaption>{s}.png</figcaption></figure>' for s in shots)}</div>
<h2>Release checklist</h2><table>
<tr><th>A · Ads</th><td>Banner only on menu screens (hidden in levels and over settings) · interstitial only between levels, ≥ 3 min apart · rewarded ad gives the bonus heart only in the user-earned-reward callback · test ids only</td></tr>
<tr><th>B · Build</th><td>Signed AAB (upload key kept outside the repository, *.keystore in .gitignore) · ObjectPool for bullets and enemy projectiles · 30+ FPS target on 2 phones</td></tr>
<tr><th>C · Store</th><td>Name ≤ 30, short ≤ 80, full description, icon, feature graphic, 4+ screenshots · game UI in kk/ru/en with Noto Sans (ә ғ қ ң ө ұ ү һ і)</td></tr>
</table></body></html>"""
    page = os.path.join(STORE, "store_page.html")
    with open(page, "w", encoding="utf-8") as f:
        f.write(html)
    pdf(page, os.path.join(STORE, "CloudStrike_StorePage.pdf"))


if __name__ == "__main__":
    check_limits()
    os.makedirs(STORE, exist_ok=True)
    icon()
    if "--icon-only" in sys.argv:
        sys.exit(0)
    for c in ("en", "ru", "kk"):
        feature(c)
    privacy()
    store_page()
