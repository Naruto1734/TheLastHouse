"""
THE LAST HOUSE - Art asset preparation for Unity 6.
1. Converts supplied .jfif/.png concept art into Unity-friendly PNGs.
2. Generates 12 individually separated transparent UI icons (white + muted red).
Run: python -I Tools/prepare_art.py
"""
import os, math
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DL = r"C:\Users\Asish Koirala\Downloads"
ART = os.path.join(ROOT, "Assets", "Art")
GHOSTS = os.path.join(ART, "Ghosts")
CONCEPTS = os.path.join(ART, "Concepts")
UI = os.path.join(ART, "UI")
ICONS = os.path.join(UI, "Icons")
for folder in (GHOSTS, CONCEPTS, UI, ICONS):
    os.makedirs(folder, exist_ok=True)

WHITE = (238, 238, 238, 255)
RED = (179, 38, 46, 255)

CONVERSIONS = [
    ("STARTING.jfif",        CONCEPTS, "main_menu_concept.png"),
    ("lobby.jfif",           CONCEPTS, "lobby_concept.png"),
    ("GHOST SELECTION.jfif", CONCEPTS, "ghost_selection_concept.png"),
    ("TOUCH UI.jfif",        CONCEPTS, "hud_concept.png"),
    ("MENU PANEL.jfif",      UI,       "menu_panel.png"),
    ("RED BUTTON.jfif",      UI,       "red_button.png"),
    ("INVENTORY.jfif",       UI,       "inventory_panel.png"),
    ("HUD ICONS.jfif",       UI,       "hud_icons_reference.png"),
    ("mobile ui.png",        CONCEPTS, "ghost_character_concept.png"),
    ("the stalker.jfif",     GHOSTS,   "ghost_stalker.png"),
    ("the shadow.jfif",      GHOSTS,   "ghost_shadow.png"),
    ("the crawler.jfif",     GHOSTS,   "ghost_crawler.png"),
    ("the mimic.jfif",       GHOSTS,   "ghost_mimic.png"),
]
for src, dst_dir, dst_name in CONVERSIONS:
    src_path = os.path.join(DL, src)
    if os.path.exists(src_path):
        Image.open(src_path).convert("RGBA").save(os.path.join(dst_dir, dst_name), "PNG")
        print("Converted", src, "->", dst_name)
    else:
        print("MISSING source:", src_path)

S, SIZE, CANVAS, STROKE = 4, 256, 1024, 44

def new_icon():
    im = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)

def line(d, pts, fill=WHITE, width=STROKE):
    d.line([(x * S, y * S) for x, y in pts], fill=fill, width=width, joint="curve")

def ellipse(d, box, outline=WHITE, fill=None, width=STROKE):
    d.ellipse(tuple(v * S for v in box), outline=outline, fill=fill, width=width)

def rect(d, box, outline=WHITE, fill=None, width=STROKE, radius=0):
    b = tuple(v * S for v in box)
    if radius:
        d.rounded_rectangle(b, radius=radius * S, outline=outline, fill=fill, width=width)
    else:
        d.rectangle(b, outline=outline, fill=fill, width=width)

def poly(d, pts, outline=WHITE, fill=None, width=STROKE):
    p = [(x * S, y * S) for x, y in pts]
    d.polygon(p, fill=fill)
    if outline:
        d.line(p + [p[0]], fill=outline, width=width, joint="curve")

def person(d, head, spine, limbs, fill=WHITE):
    ellipse(d, head, outline=None, fill=fill, width=0)
    line(d, spine, fill=fill, width=STROKE + 12)
    for limb in limbs:
        line(d, limb, fill=fill, width=STROKE)

def draw_flashlight(d):
    poly(d, [(52,128),(126,108),(126,148),(52,128)], fill=WHITE, outline=None)
    rect(d, (120,102,152,154), outline=WHITE, fill=WHITE, width=0, radius=4)
    rect(d, (146,98,164,158), outline=RED, fill=RED, width=0, radius=3)
    line(d, [(176,86),(220,60)], fill=RED, width=28)
    line(d, [(180,128),(232,128)], fill=RED, width=28)
    line(d, [(176,170),(220,196)], fill=RED, width=28)

def draw_microphone(d):
    rect(d, (104,40,152,138), outline=WHITE, width=STROKE, radius=24)
    line(d, [(72,118),(72,134),(184,134),(184,118)], fill=WHITE)
    line(d, [(128,134),(128,184)], fill=WHITE)
    line(d, [(96,186),(160,186)], fill=WHITE)
    line(d, [(190,72),(208,90),(190,108)], fill=RED, width=32)
    line(d, [(210,52),(238,90),(210,128)], fill=RED, width=32)

def draw_footsteps(d):
    for ox, oy, flip in [(62,44,1),(136,126,-1)]:
        poly(d, [(ox+22,oy),(ox+56,oy+12),(ox+62,oy+56),(ox+44,oy+86),(ox+18,oy+76),(ox+10,oy+34)], fill=WHITE, outline=None)
        for i in range(3):
            tx = ox+18+i*14 if flip>0 else ox+50-i*14
            ellipse(d, (tx-6,oy-12,tx+6,oy+2), fill=RED, outline=None, width=0)

def draw_crouch(d):
    person(d, (146,54,176,84), [(154,88),(132,132),(112,152)],
           [[(150,96),(190,116),(206,148)],[(132,132),(150,164),(196,168)],[(112,152),(78,170),(76,202)]])

def draw_run(d):
    person(d, (148,34,178,64), [(158,68),(132,120)],
           [[(152,78),(194,96),(214,78)],[(152,82),(104,100),(84,78)],[(132,120),(176,152),(206,200)],[(132,120),(98,166),(56,180)]])
    line(d, [(38,118),(66,118)], fill=RED, width=28)
    line(d, [(30,146),(60,146)], fill=RED, width=28)

def draw_interact(d):
    ellipse(d, (44,44,212,212), outline=WHITE)
    line(d, [(128,82),(128,144)], fill=RED, width=STROKE+8)
    ellipse(d, (121,162,135,176), fill=RED, outline=None, width=0)

def draw_inventory(d):
    rect(d, (62,74,194,208), outline=WHITE, radius=18)
    line(d, [(96,74),(96,52),(160,52),(160,74)], fill=WHITE)
    rect(d, (90,128,166,178), outline=RED, width=32, radius=8)

def draw_key(d):
    ellipse(d, (48,88,118,158), outline=WHITE)
    line(d, [(114,123),(212,123)], fill=WHITE)
    line(d, [(176,123),(176,154)], fill=WHITE)
    line(d, [(202,123),(202,148)], fill=RED)
    ellipse(d, (72,112,94,134), fill=RED, outline=None, width=0)

def draw_battery(d):
    rect(d, (44,78,196,178), outline=WHITE, radius=10)
    rect(d, (196,106,216,150), outline=WHITE, fill=WHITE, width=0, radius=4)
    rect(d, (62,96,88,160), outline=RED, fill=RED, width=0, radius=3)
    rect(d, (98,96,124,160), outline=RED, fill=RED, width=0, radius=3)
    rect(d, (134,96,160,160), outline=WHITE, fill=WHITE, width=0, radius=3)

def draw_health(d):
    poly(d, [(128,32),(206,62),(196,146),(128,220),(60,146),(50,62)], outline=WHITE)
    rect(d, (114,76,142,168), outline=RED, fill=RED, width=0, radius=4)
    rect(d, (88,104,168,132), outline=RED, fill=RED, width=0, radius=4)

def draw_pause(d):
    rect(d, (76,52,110,204), outline=WHITE, fill=WHITE, width=0, radius=6)
    rect(d, (146,52,180,204), outline=RED, fill=RED, width=0, radius=6)

def draw_settings(d):
    cx, cy = 128, 128
    pts = []
    for i in range(24):
        ang = i * math.pi / 12
        r = 78 if i % 4 in (0, 1) else 62
        pts.append((cx + math.cos(ang)*r, cy + math.sin(ang)*r))
    poly(d, pts, outline=WHITE)
    ellipse(d, (100,100,156,156), outline=RED)

ICON_LIST = [("ic_flashlight.png",draw_flashlight),("ic_microphone.png",draw_microphone),
         ("ic_footsteps.png",draw_footsteps),("ic_crouch.png",draw_crouch),
         ("ic_run.png",draw_run),("ic_interact.png",draw_interact),
         ("ic_inventory.png",draw_inventory),("ic_key.png",draw_key),
         ("ic_battery.png",draw_battery),("ic_health.png",draw_health),
         ("ic_pause.png",draw_pause),("ic_settings.png",draw_settings)]
for name, fn in ICON_LIST:
    im, d = new_icon()
    fn(d)
    im.resize((SIZE, SIZE), Image.Resampling.LANCZOS).save(os.path.join(ICONS, name), "PNG")
    print("Generated icon", name)
print("Art preparation complete.")

