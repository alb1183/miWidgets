import sys, os
import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw, ImageFont, ImageFilter
# readme-images.py <preview folder> <output folder> [es|en|fr]  (the language only changes the theme names)
S = sys.argv[1]; OUT = sys.argv[2]; LANG = sys.argv[3] if len(sys.argv) > 3 else "es"
os.makedirs(OUT, exist_ok=True)
BG = np.array([0x2A,0x3A,0x4A], float)
F = "C:/Windows/Fonts/"
def font(sz, bold=False): return ImageFont.truetype(F + ("segoeuib.ttf" if bold else "segoeui.ttf"), sz)

def card(name):
    """Widget PNG rendered over #2A3A4A -> RGBA with the background keyed out (shadow kept as black alpha)."""
    im = np.array(Image.open(os.path.join(S, f"preview-widget-{name}.png")).convert("RGB"), float)
    r = im / BG
    a = np.ones(im.shape[:2]); rgb = im.copy()
    uniform = (r.max(2) - r.min(2) < 0.06) & (r.max(2) <= 1.02)
    # only background/shadow connected to the image border (not tinted rows inside the card)
    lab, _ = ndimage.label(uniform)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    uniform = np.isin(lab, list(edge))
    a[uniform] = np.clip(1 - r.mean(2), 0, 1)[uniform]
    rgb[uniform] = 0
    out = np.dstack([rgb, a * 255]).clip(0, 255).astype(np.uint8)
    img = Image.fromarray(out, "RGBA")
    return img.crop(img.getbbox())

def gradient(w, h, c1, c2, c3):
    y, x = np.mgrid[0:h, 0:w]; t = (x / w * 0.6 + y / h * 0.4)
    c1, c2, c3 = (np.array(c, float) for c in (c1, c2, c3))
    t = t[..., None]
    g = np.where(t < .5, c1 + (c2 - c1) * (t / .5), c2 + (c3 - c2) * ((t - .5) / .5))
    # soft glows
    for cx, cy, rad, col, k in [(.15, .2, .45, (124,108,242), .35), (.85, .85, .5, (232,128,111), .22), (.7, .1, .35, (205,168,105), .12)]:
        d = np.sqrt((x / w - cx) ** 2 + (y / h - cy) ** 2) / rad
        f = np.clip(1 - d, 0, 1) ** 2 * k
        g = g * (1 - f[..., None]) + np.array(col) * f[..., None]
    return Image.fromarray(g.clip(0, 255).astype(np.uint8)).convert("RGBA")

def scale(im, k): return im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)

# ---------- hero: an invented desktop full of widgets ----------
K = 0.8
cols = [["0-clock", "7-weather", "9-media"],
        ["5-agenda", "8-network"],
        ["6-month", "4-sensorgraph"],
        ["3-hardware", "16-calculator"]]
gap, margin = 22, 44
cards = [[scale(card(n), K) for n in c] for c in cols]
colw = [max(c.width for c in col) for col in cards]
colh = [sum(c.height for c in col) + gap * (len(col) - 1) for col in cards]
W = sum(colw) + gap * (len(cols) - 1) + margin * 2
H = max(colh) + margin * 2
hero = gradient(W, H, (18, 20, 34), (34, 30, 58), (52, 34, 50))
x = margin
for col, cw in zip(cards, colw):
    y = margin + (max(colh) - sum(c.height for c in col) - gap * (len(col) - 1)) // 2
    for c in col:
        hero.alpha_composite(c, (x, y)); y += c.height + gap
    x += cw + gap
hero.convert("RGB").save(os.path.join(OUT, "hero.png"), optimize=True)

# ---------- individual widget cards (transparent) ----------
for n, out in [("3-hardware", "w-sensors"), ("2-soundboard", "w-soundboard"), ("1-notes", "w-note"),
               ("11-calculator", "w-calculator")]:
    scale(card(n), 0.67).save(os.path.join(OUT, out + ".png"), optimize=True)

# ---------- themes grid: widget sample of each theme ----------
NAMES = {  # id: (es, en, fr), as in Core\Themes.cs / Lang\Tx.Main.cs
    "noche": ("Noche", "Night", "Nuit"), "medianoche": ("Medianoche", "Midnight", "Minuit"),
    "espresso": ("Espresso", "Espresso", "Espresso"), "bosque": ("Bosque", "Forest", "Forêt"),
    "neon-morado": ("Neón morado", "Purple neon", "Néon violet"), "synthwave": ("Synthwave", "Synthwave", "Synthwave"),
    "ciberpunk": ("Ciberpunk", "Cyberpunk", "Cyberpunk"), "terminal": ("Terminal", "Terminal", "Terminal"),
    "aurora": ("Aurora", "Aurora", "Aurore"), "claro": ("Claro", "Light", "Clair"),
    "arena": ("Arena", "Sand", "Sable"), "lavanda": ("Lavanda", "Lavender", "Lavande"),
}
themes = [(t, NAMES[t]["es en fr".split().index(LANG)]) for t in NAMES]
box = (687, 320, 1413, 643)
tw = 420; th = round(tw * (box[3] - box[1]) / (box[2] - box[0])); lab = 40; g = 18
gw = 4 * tw + 3 * g + 2 * g; gh = 3 * (th + lab) + 2 * g + 2 * g
grid = Image.new("RGBA", (gw, gh), (22, 22, 26, 255)); d = ImageDraw.Draw(grid)
for i, (tid, name) in enumerate(themes):
    im = Image.open(os.path.join(S, f"preview-main-themes-{tid}.png")).convert("RGBA").crop(box).resize((tw, th), Image.LANCZOS)
    m = Image.new("L", (tw, th), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, tw - 1, th - 1), 12, fill=255)
    cx = g + (i % 4) * (tw + g); cy = g + (i // 4) * (th + lab + g)
    grid.paste(im, (cx, cy), m)
    d.text((cx + 4, cy + th + 6), name, font=font(22, True), fill=(237, 233, 227))
grid.convert("RGB").save(os.path.join(OUT, "themes.png"), optimize=True)

# ---------- animated GIF of the Themes page ----------
order = ["noche","synthwave","claro","ciberpunk","espresso","aurora","neon-azul","arena","terminal","ciruela","lavanda","acido"]
frames = [Image.open(os.path.join(S, f"preview-main-themes-{t}.png")).convert("RGB").resize((980, 680), Image.LANCZOS) for t in order]
frames = [f.quantize(colors=200, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for f in frames]
frames[0].save(os.path.join(OUT, "themes.gif"), save_all=True, append_images=frames[1:], duration=1300, loop=0, optimize=True)

# ---------- windows ----------
def win(src, out, w):
    im = Image.open(os.path.join(S, src)).convert("RGB")
    scale(im, w / im.width).save(os.path.join(OUT, out), optimize=True)
win("preview-main-gallery.png", "window-widgets.png", 1100)
win("preview-main-themes.png", "window-themes.png", 1100)
win("preview-monitor-0.png", "monitor.png", 1100)
win("preview-soundboard.png", "soundboard.png", 1100)
print("ok")
