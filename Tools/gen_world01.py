import json, math, sys
from collections import deque
from PIL import Image

COLS, ROWS = 40, 60
PAL = {'y': (255, 223, 94, 255), 'g': (255, 176, 0, 255), 'w': (80, 91, 124, 255)}

class G:
    def __init__(s): s.a = [['.'] * COLS for _ in range(ROWS)]
    def set(s, r, c, k):
        if 0 <= r < ROWS and 0 <= c < COLS: s.a[r][c] = k
    def get(s, r, c): return s.a[r][c] if 0 <= r < ROWS and 0 <= c < COLS else None
    def rect(s, r0, r1, c0, c1, k):
        for r in range(r0, r1 + 1):
            for c in range(c0, c1 + 1): s.set(r, c, k)
    def border(s, r0, r1, c0, c1, slot=None, side=None, top_gap=None):
        for r in range(r0, r1 + 1):
            for c in range(c0, c1 + 1):
                if r in (r0, r1) or c in (c0, c1):
                    if r == r1 and slot and slot[0] <= c <= slot[1]: s.set(r, c, '.'); continue
                    if r == r0 and top_gap and top_gap[0] <= c <= top_gap[1]: s.set(r, c, '.'); continue
                    if side and c in (c0, c1) and side[0] <= r <= side[1]: s.set(r, c, '.'); continue
                    s.set(r, c, 'w')
    def disk(s, cy, cx, rad, k, ring=False):
        for r in range(ROWS):
            for c in range(COLS):
                d = math.hypot(r - cy, c - cx)
                if d > rad: continue
                if ring:
                    gap = abs(r - cy) < 1 or abs(c - cx) < 1
                    if d < 1.2 or (rad * 0.55 <= d <= rad * 0.55 + 0.9 and not gap): s.set(r, c, 'w'); continue
                s.set(r, c, k)
    def diamond(s, cy, cx, rad, k):
        for r in range(ROWS):
            for c in range(COLS):
                if abs(r - cy) + abs(c - cx) <= rad: s.set(r, c, k)
    def funnel(s, top, c_left, c_right, depth):
        # c_left/c_right: açıklığın iki kenarındaki ilk boş sütunlar
        for k in range(depth):
            r = top + k
            for c in (c_left - 1 - k, c_left - 2 - k, c_right + 1 + k, c_right + 2 + k):
                if 0 <= c < COLS: s.set(r, c, 'w')
    def count(s, k): return sum(row.count(k) for row in s.a)

def klasik(g, top, h, w, slot, gr, gdepth, ring=False, side=True, fdepth=9, cx=19.5):
    c0 = int(cx + 0.5 - w // 2); c1 = c0 + w - 1; r1 = top + h - 1
    g.rect(top + 1, r1 - 1, c0 + 1, c1 - 1, 'y')
    g.disk(top + gdepth, cx, gr, 'g', ring)
    s0 = int(cx + 0.5 - slot // 2)
    g.border(top, r1, c0, c1, slot=(s0, s0 + slot - 1), side=(top + 3, top + 5) if side else None)
    if fdepth: g.funnel(r1 + 1, s0, s0 + slot - 1, fdepth)

def labirent(g, top, h, w, shelves, gap, gold_rows, fdepth=8, slot=6):
    c0 = 20 - w // 2; c1 = c0 + w - 1; r1 = top + h - 1
    g.rect(top + 1, r1 - 1, c0 + 1, c1 - 1, 'y')
    g.rect(top + 1, top + gold_rows, c0 + 1, c1 - 1, 'g')
    step = (h - gold_rows - 3) // (shelves + 1)
    for i in range(shelves):
        r = top + gold_rows + 2 + step * (i + 1)
        if i % 2 == 0: g.rect(r, r, c0 + 1 + gap, c1 - 1, 'w')
        else: g.rect(r, r, c0 + 1, c1 - 1 - gap, 'w')
    s0 = 20 - slot // 2
    g.border(top, r1, c0, c1, slot=(s0, s0 + slot - 1))
    if fdepth: g.funnel(r1 + 1, s0, s0 + slot - 1, fdepth)

def kule(g, top, h, w, side_w, gold_r, fdepth=8, slot=4, shelves=0):
    c0 = 20 - w // 2; c1 = c0 + w - 1; r1 = top + h - 1
    g.rect(top + 1, r1 - 1, c0 + 1, c1 - 1, 'y')
    g.diamond(top + 1 + gold_r, 19.5, gold_r, 'g')
    for i in range(shelves):
        r = top + 2 * gold_r + 4 + i * 4
        if r < r1 - 2:
            if i % 2 == 0: g.rect(r, r, c0 + 3, c1 - 1, 'w')
            else: g.rect(r, r, c0 + 1, c1 - 3, 'w')
    g.rect(top + 4, top + h - 4, c0 - side_w, c0 - 1, 'y')
    g.rect(top + 4, top + h - 4, c1 + 1, c1 + side_w, 'y')
    s0 = 20 - slot // 2
    g.border(top, r1, c0, c1, slot=(s0, s0 + slot - 1), top_gap=None, side=(top + h // 2, top + h // 2 + 2))
    if fdepth: g.funnel(r1 + 1, s0, s0 + slot - 1, fdepth)

def piramit(g, base_row, base_w, steps, step_h, gold_r):
    for i in range(steps):
        w = base_w - i * (base_w // (steps + 1))
        c0 = 20 - w // 2; c1 = c0 + w - 1
        r1 = base_row - i * step_h; r0 = r1 - step_h + 1
        g.rect(r0, r1, c0, c1, 'y')
        g.set(r0, c0, 'w'); g.set(r0, c1, 'w')
        if i > 0: g.rect(r1 + 1, r1 + 1, c0 - 2, c0 - 1, 'w'); g.rect(r1 + 1, r1 + 1, c1 + 1, c1 + 2, 'w')
    peak = base_row - steps * step_h + 1
    g.diamond(peak + gold_r, 19.5, gold_r, 'g')

def blok(g, r0, r1, c0, c1, gold_rows):
    g.rect(r0, r1, c0, c1, 'y')
    for gr in gold_rows: g.rect(gr, gr, c0 + 3, c1 - 3, 'g')

def reachable_all(g):
    seen = [[False] * COLS for _ in range(ROWS)]
    q = deque()
    for c in range(COLS):
        if g.a[ROWS - 1][c] != 'w': q.append((ROWS - 1, c)); seen[ROWS - 1][c] = True
    while q:
        r, c = q.popleft()
        for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            rr, cc = r + dr, c + dc
            if 0 <= rr < ROWS and 0 <= cc < COLS and not seen[rr][cc] and g.a[rr][cc] != 'w':
                seen[rr][cc] = True; q.append((rr, cc))
    bad = [(r, c) for r in range(ROWS) for c in range(COLS) if g.a[r][c] in 'yg' and not seen[r][c]]
    return bad

L = []
def lv(fn, start=1, boss=False): L.append((fn, start, boss))

lv(lambda g: blok(g, 6, 16, 6, 33, [11]))                                   # 1 tanışma
lv(lambda g: (blok(g, 4, 18, 5, 34, []), g.disk(10, 19.5, 3.2, 'g')))       # 2
lv(lambda g: klasik(g, 3, 14, 24, 10, 3.5, 6, side=False, fdepth=6))        # 3 ilk huni
lv(lambda g: klasik(g, 3, 16, 26, 8, 4.2, 7, fdepth=8))                     # 4
lv(lambda g: piramit(g, 24, 30, 4, 4, 3))                                   # 5
lv(lambda g: klasik(g, 2, 17, 28, 8, 4.6, 7, ring=True, fdepth=9))          # 6 kasa kapısı
lv(lambda g: (klasik(g, 3, 14, 16, 6, 3.2, 6, cx=9.5, fdepth=5, side=False), klasik(g, 3, 14, 16, 6, 3.2, 6, cx=29.5, fdepth=5, side=False)))  # 7 ikiz
lv(lambda g: kule(g, 2, 26, 14, 5, 4, fdepth=8, slot=6))                    # 8 kule
lv(lambda g: labirent(g, 2, 22, 26, 2, 6, 3, fdepth=8, slot=6))             # 9 ilk labirent
lv(lambda g: klasik(g, 1, 31, 36, 6, 6.6, 15, ring=True, fdepth=12), boss=True)  # 10 patron
lv(lambda g: (blok(g, 4, 20, 4, 35, []), g.diamond(12, 19.5, 5, 'g')))      # 11 ödül
lv(lambda g: klasik(g, 2, 20, 30, 6, 5, 7, ring=True, fdepth=10))           # 12
lv(lambda g: labirent(g, 1, 30, 24, 4, 5, 3, fdepth=6, slot=4), start=3)    # 13 derin, 3 top
lv(lambda g: piramit(g, 30, 34, 6, 4, 4))                                   # 14
lv(lambda g: (klasik(g, 2, 18, 18, 6, 3.8, 7, cx=10.5, fdepth=6), klasik(g, 2, 18, 18, 6, 3.8, 7, cx=29.5, fdepth=6)))  # 15 ikiz
lv(lambda g: kule(g, 1, 28, 16, 3, 5, fdepth=8, slot=4, shelves=3))         # 16
lv(lambda g: klasik(g, 1, 24, 24, 4, 4.5, 6, fdepth=10), start=3)           # 17 derin, 3 top
lv(lambda g: labirent(g, 2, 24, 28, 3, 5, 4, fdepth=10, slot=6))            # 18
lv(lambda g: klasik(g, 2, 22, 30, 6, 6, 9, ring=True, fdepth=12))           # 19
lv(lambda g: (klasik(g, 1, 30, 20, 6, 5, 9, ring=True, cx=9.5, fdepth=8), klasik(g, 1, 30, 20, 6, 5, 9, ring=True, cx=29.5, fdepth=8)), boss=True)  # 20 patron
lv(lambda g: (blok(g, 4, 20, 6, 33, [8, 13, 18])))                          # 21 ödül
lv(lambda g: kule(g, 1, 30, 16, 4, 6, fdepth=8, slot=4, shelves=4))         # 22
lv(lambda g: labirent(g, 1, 28, 30, 5, 4, 4, fdepth=10, slot=4))            # 23
lv(lambda g: klasik(g, 1, 28, 26, 4, 5, 6, ring=True, fdepth=10), start=3)  # 24 derin, 3 top
lv(lambda g: piramit(g, 32, 34, 6, 4, 5))                                   # 25
lv(lambda g: (klasik(g, 1, 22, 16, 4, 4.2, 7, cx=9.5, fdepth=8), klasik(g, 1, 22, 16, 4, 4.2, 7, cx=29.5, fdepth=8)))  # 26
lv(lambda g: labirent(g, 1, 32, 26, 6, 4, 3, fdepth=8, slot=4), start=3)    # 27 derin, 3 top
lv(lambda g: kule(g, 1, 30, 18, 3, 7, fdepth=7, slot=4, shelves=5))         # 28
lv(lambda g: klasik(g, 1, 24, 30, 4, 7, 10, ring=True, fdepth=10))          # 29
lv(lambda g: (labirent(g, 1, 40, 38, 6, 4, 6, fdepth=6, slot=4)), boss=True)  # 30 final patron

meta = []
problems = 0
for i, (fn, start, boss) in enumerate(L, 1):
    g = G(); fn(g)
    y, gd, w = g.count('y'), g.count('g'), g.count('w')
    bad = reachable_all(g)
    if bad or gd == 0:
        problems += 1
        print(f"!! {i:02d} ulaşılamayan {len(bad)} gold={gd}")
    img = Image.new('RGBA', (COLS, ROWS), (0, 0, 0, 0))
    px = img.load()
    for r in range(ROWS):
        for c in range(COLS):
            k = g.a[r][c]
            if k in PAL: px[c, r] = PAL[k]
    name = f"Bolum_01_{i:02d}.png"
    img.save(f"/home/claude/kk-levels/out/{name}")
    bricks = y + gd
    d = (i - 1) / 29
    two = max(5, int(round(bricks / 3 * 0.35 / 5)) * 5)
    meta.append({"file": name, "startBalls": start, "twoStarBalls": two, "speed": round(9.0 + 1.5 * d + (0.3 if boss else 0), 2), "boss": boss})
    print(f"{i:02d} tuğla={bricks:5d} (altın {gd:3d}) duvar={w:4d} 2★={two:3d} hız={meta[-1]['speed']} top={start}{' PATRON' if boss else ''}")
json.dump({"levels": meta}, open("/home/claude/kk-levels/out/levels.json", "w"), ensure_ascii=False, indent=1)
print("problems", problems)
