import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from levelgen import *
import gen_worlds as GW
def render(g, scale=4):
    img = Image.new('RGB', (COLS, ROWS), (11, 18, 48)); px = img.load()
    for r in range(ROWS):
        for c in range(COLS):
            k = g.a[r][c]
            if k in PAL: px[c, r] = PAL[k][:3]
    return img.resize((COLS * scale, ROWS * scale), Image.NEAREST)
for wn in map(int, sys.argv[1].split(',')):
    W = GW.WORLDS[wn]; sheet = Image.new('RGB', (10 * 164, 3 * 244), (0, 0, 0))
    for i, spec in enumerate(W['levels'], 1):
        cap = int(W['hits'][0] + (W['hits'][1] - W['hits'][0]) * (i - 1) / 29) + (150 if spec['boss'] else 0)
        g, left, b = GW.build(spec, wn * 1000 + i, *W['bricks'], cap)
        hits = sum(HITS[x] for row in g.a for x in row if x in HITS)
        print(f"{wn}-{i:02d} b={b} bricks={g.count(BREAKABLE)} hits={hits} gold={g.count('g')} ice={g.count('i')} mov={g.count('h')} bump={g.count('p')} key={g.count('k')} door={g.count('d')} left={left}{' BOSS' if spec['boss'] else ''}")
        sheet.paste(render(g), (((i - 1) % 10) * 164, ((i - 1) // 10) * 244))
    sheet.save(f'/home/claude/draft_w{wn}.png')
