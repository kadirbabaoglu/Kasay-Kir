import sys, os, json
from PIL import Image, ImageDraw, ImageFont
root = sys.argv[1]; wn = int(sys.argv[2]); out = sys.argv[3]
folder = os.path.join(root, f"World{wn:02d}")
meta = json.load(open(os.path.join(folder, "levels.json")))
S = 5; W, H = 40 * S, 60 * S; cols = 10
sheet = Image.new('RGB', (cols * (W + 8) + 8, 3 * (H + 26) + 8), (11, 18, 48))
d = ImageDraw.Draw(sheet)
for i, lv in enumerate(meta['levels']):
    im = Image.open(os.path.join(folder, lv['file'])).convert('RGBA')
    big = Image.new('RGB', (W, H), (11, 18, 48))
    bd = ImageDraw.Draw(big)
    px = im.load()
    for r in range(60):
        for c in range(40):
            p = px[c, r]
            if p[3] < 128: continue
            g = 0 if p[:3] == (80, 91, 124) or p[:3] == (15, 118, 110) else 1
            bd.rectangle([c * S + g, r * S + g, c * S + S - 1 - g, r * S + S - 1 - g], fill=p[:3])
    x = 8 + (i % cols) * (W + 8); y = 8 + (i // cols) * (H + 26)
    sheet.paste(big, (x, y + 18))
    d.text((x, y + 2), f"{wn}-{i+1}" + (" P" if lv['boss'] else "") + f"  {lv['startBalls']}t", fill=(255, 214, 107))
sheet.save(out)
