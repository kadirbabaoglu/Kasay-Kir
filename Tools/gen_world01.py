# Kasayı Kır - 1. dünya bölüm üreteci (v2: dolu ekran, içine çizilmiş tüneller/labirentler)
import json, math, random
from collections import deque
from PIL import Image

COLS, ROWS = 40, 60
FRAME_B = None
PAL = {'y': (255, 223, 94, 255), 'g': (255, 176, 0, 255), 'w': (80, 91, 124, 255)}

class G:
    def __init__(s): s.a = [['.'] * COLS for _ in range(ROWS)]
    def ok(s, r, c): return 0 <= r < ROWS and 0 <= c < COLS
    def set(s, r, c, k):
        if s.ok(r, c): s.a[r][c] = k
    def get(s, r, c): return s.a[r][c] if s.ok(r, c) else None
    def rect(s, r0, r1, c0, c1, k):
        for r in range(r0, r1 + 1):
            for c in range(c0, c1 + 1): s.set(r, c, k)
    def box(s, r0, r1, c0, c1, k='w'):
        for r in range(r0, r1 + 1):
            for c in range(c0, c1 + 1):
                if r in (r0, r1) or c in (c0, c1): s.set(r, c, k)
    def hline(s, r, c0, c1, k='w'): s.rect(r, r, min(c0, c1), max(c0, c1), k)
    def vline(s, c, r0, r1, k='w'): s.rect(min(r0, r1), max(r0, r1), c, c, k)
    def disk(s, cy, cx, rad, k):
        for r in range(ROWS):
            for c in range(COLS):
                if math.hypot(r - cy, c - cx) <= rad: s.set(r, c, k)
    def ring(s, cy, cx, r_in, r_out, k='w', gaps=()):
        for r in range(ROWS):
            for c in range(COLS):
                d = math.hypot(r - cy, c - cx)
                if r_in <= d <= r_out:
                    a = math.degrees(math.atan2(r - cy, c - cx)) % 360
                    if any(abs((a - g + 180) % 360 - 180) < 14 for g in gaps): continue
                    s.set(r, c, k)
    def mass(s, bottoms):
        if FRAME_B is not None: bottoms = [FRAME_B] * COLS
        for c in range(COLS):
            for r in range(0, bottoms[c] + 1): s.set(r, c, 'y')
    def count(s, k): return sum(row.count(k) for row in s.a)

# --- alt kenar profilleri ---
def flat(b): return [b] * COLS
def stairs(b, step=4, h=3, rising=True):
    out = []
    for c in range(COLS):
        k = c // step
        out.append(b - (k * h if rising else (COLS // step - 1 - k) * h) // 3)
    return out
def notch(b, w, depth):
    return [b - depth if abs(c - 19.5) < w / 2 else b for c in range(COLS)]
def arch(b, depth):
    return [b - int(depth * (1 - ((c - 19.5) / 20) ** 2)) for c in range(COLS)]
def saw(b, w, depth):
    return [b - (depth if (c // w) % 2 else 0) for c in range(COLS)]

# --- şablonlar ---
def t_tunnel(g, rng, b, bar, stems, gold):
    g.mass(stairs(b, 5, 4, rng.random() < 0.5) if rng.random() < 0.6 else flat(b))
    g.hline(bar, 1, 38)
    for c in stems:
        g.vline(c - 1, bar, b + 1); g.vline(c + 2, bar, b + 1)
        g.rect(bar, b + 1, c, c + 1, '.')
    gr, gc, gh, gw = gold
    g.rect(gr, gr + gh - 1, gc, gc + gw - 1, 'g')

def spiral(g, rng, b, cy, cx, rings, gold_r):
    g.mass(arch(b, 4))
    sides = ['b', 'r', 't', 'l']
    start = rng.randrange(4)
    for i in range(rings):
        h = 3 * (i + 1) + gold_r; w = 3 * (i + 1) + gold_r + 2
        r0, r1, c0, c1 = cy - h, cy + h, cx - w, cx + w
        g.box(r0, r1, c0, c1)
        side = sides[(start + i) % 4]
        if side == 'b': g.rect(r1, r1, cx - 1, cx, '.')
        if side == 't': g.rect(r0, r0, cx - 1, cx, '.')
        if side == 'l': g.rect(cy - 1, cy, c0, c0, '.')
        if side == 'r': g.rect(cy - 1, cy, c1, c1, '.')
    g.rect(cy - gold_r + 1, cy + gold_r - 1, cx - gold_r - 1, cx + gold_r + 1, 'g')
    # en dış halkanın kapısı alttan erişilsin
    r1 = cy + 3 * rings + gold_r
    g.rect(r1, r1, cx - 1, cx, '.')

def zigzag(g, rng, b, legs, width, gold, lined):
    g.mass(saw(b, 8, 2) if rng.random() < 0.5 else flat(b))
    c = rng.choice([6, 33]); r = b + 1
    pts = [(r, c)]
    for i in range(legs):
        r2 = r - rng.randint(5, 8)
        pts.append((r2, c))
        c2 = 33 if c < 20 else 6
        pts.append((r2, c2))
        r, c = r2, c2
    for (r0, c0), (r1, c1) in zip(pts, pts[1:]):
        g.rect(min(r0, r1), max(r0, r1) + width - 1, min(c0, c1), max(c0, c1) + width - 1, '.')
    if lined:
        for (r0, c0), (r1, c1) in zip(pts[1:], pts[2:]):
            if r0 == r1:  # yatay kolun üstünü duvarla kapat
                g.hline(r0 - 1, min(c0, c1) + 3, max(c0, c1) - 2)
    gr, gc, gh, gw = gold
    g.rect(gr, gr + gh - 1, gc, gc + gw - 1, 'g')

def maze(g, rng, b, top, cell, gold_cells):
    g.mass(flat(b))
    nr = (b - top) // cell; nc = 38 // cell
    c_off = (COLS - nc * cell - 1) // 2
    # duvar ızgarası
    for i in range(nr + 1): g.hline(top + i * cell, c_off, c_off + nc * cell)
    for j in range(nc + 1): g.vline(c_off + j * cell, top, top + nr * cell)
    seen = set(); stack = [(nr - 1, nc // 2)]; seen.add(stack[0]); order = [stack[0]]
    while stack:
        i, j = stack[-1]
        nb = [(i + di, j + dj) for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= i + di < nr and 0 <= j + dj < nc and (i + di, j + dj) not in seen]
        if not nb: stack.pop(); continue
        ni, nj = rng.choice(nb)
        r0 = top + max(i, ni) * cell if ni != i else top + i * cell + 1
        if ni != i: g.rect(top + max(i, ni) * cell, top + max(i, ni) * cell, c_off + j * cell + 1, c_off + j * cell + cell - 1, 'y')
        else: g.rect(top + i * cell + 1, top + i * cell + cell - 1, c_off + max(j, nj) * cell, c_off + max(j, nj) * cell, 'y')
        seen.add((ni, nj)); stack.append((ni, nj)); order.append((ni, nj))
    # giriş: en alt orta hücre
    j = nc // 2
    g.rect(top + nr * cell, top + nr * cell, c_off + j * cell + 1, c_off + j * cell + cell - 1, 'y')
    # altın: girişten en uzak hücreler
    dist = {(nr - 1, nc // 2): 0}; q = deque([(nr - 1, nc // 2)])
    def open_between(a, bb):
        (i, j), (i2, j2) = a, bb
        if i2 != i:
            rr = top + max(i, i2) * cell
            return g.get(rr, c_off + j * cell + 1) != 'w'
        cc = c_off + max(j, j2) * cell
        return g.get(top + i * cell + 1, cc) != 'w'
    while q:
        a = q.popleft()
        for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nb = (a[0] + di, a[1] + dj)
            if 0 <= nb[0] < nr and 0 <= nb[1] < nc and nb not in dist and open_between(a, nb):
                dist[nb] = dist[a] + 1; q.append(nb)
    far = sorted(dist, key=lambda k: -dist[k])[:gold_cells]
    for (i, j) in far: g.rect(top + i * cell + 1, top + i * cell + cell - 1, c_off + j * cell + 1, c_off + j * cell + cell - 1, 'g')

def rooms(g, rng, b, rows_n, cols_n, gold_rooms):
    g.mass(notch(b, 10, 3))
    top = 2; rh = (b - 4 - top) // rows_n; cw = 38 // cols_n
    ids = [(i, j) for i in range(rows_n) for j in range(cols_n)]
    golds = set(rng.sample(ids, gold_rooms))
    for i, j in ids:
        r0 = top + i * rh; c0 = 1 + j * cw
        r1 = r0 + rh - 2; c1 = c0 + cw - 2
        g.box(r0, r1, c0, c1)
        if (i, j) in golds: g.rect(r0 + 2, r1 - 2, c0 + 2, c1 - 2, 'g')
        door = rng.choice(['b', 'l', 'r', 't'] if i < rows_n - 1 else ['b', 'l', 'r'])
        if door == 'b': g.rect(r1, r1, (c0 + c1) // 2 - 1, (c0 + c1) // 2, '.')
        if door == 't': g.rect(r0, r0, (c0 + c1) // 2 - 1, (c0 + c1) // 2, '.')
        if door == 'l': g.rect((r0 + r1) // 2, (r0 + r1) // 2 + 1, c0, c0, '.')
        if door == 'r': g.rect((r0 + r1) // 2, (r0 + r1) // 2 + 1, c1, c1, '.')

def comb(g, rng, b, teeth_gap, heights, gold_rows):
    g.mass(flat(b))
    g.rect(1, gold_rows, 2, 37, 'g')
    g.hline(gold_rows + 1, 0, 39)
    for k, c in enumerate(range(3, 38, teeth_gap)):
        h = heights[k % len(heights)]
        g.vline(c, b - h, b)
    for c in range(1, 39, 9): g.rect(gold_rows + 1, gold_rows + 1, c, c + 1, '.')

def bank(g, rng, b, cols_n, vault_r):
    g.mass(stairs(b, 6, 3, True))
    # çatı üçgeni
    for i in range(8):
        g.hline(2 + i, 19 - i * 2, 20 + i * 2)
    for i in range(1, 7): g.rect(3 + i, 3 + i, 20 - i * 2 + 1, 19 + i * 2 - 1, 'y')
    g.hline(10, 2, 37)
    xs = [4 + k * (31 // (cols_n - 1)) for k in range(cols_n)]
    for x in xs: g.vline(x, 12, b - 3); g.vline(x + 1, 12, b - 3)
    g.hline(b - 2, 2, 37)
    for x in xs[:-1]: g.rect(b - 2, b - 2, x + 3, x + 4, '.')
    cy, cx = 12 + (b - 15) // 2, 19.5
    g.ring(cy, cx, vault_r, vault_r + 0.9, 'w', gaps=(90, 270))
    g.disk(cy, cx, vault_r - 0.5, 'g')

def coin_pile(g, rng, b, n, rad):
    g.mass(arch(b, 5))
    placed = []
    for _ in range(200):
        if len(placed) >= n: break
        cy, cx = rng.randint(4, int(b - rad - 4)), rng.uniform(rad + 2, 37 - rad)
        if all(math.hypot(cy - y, cx - x) > 2 * rad + 3 for y, x in placed):
            placed.append((cy, cx))
    for i, (cy, cx) in enumerate(placed):
        g.ring(cy, cx, rad, rad + 0.9, 'w', gaps=(90 + rng.choice([0, 180, 90, -90]),))
        if i < max(1, n // 2): g.disk(cy, cx, rad - 0.6, 'g')

def tunnels_reward(g, rng, b, n):
    g.mass(saw(b, 5, 2))
    for k in range(n):
        c = 3 + k * (34 // max(1, n - 1)) if n > 1 else 19
        top = rng.randint(4, b - 12)
        g.rect(top, b + 1, c, c + 1, '.')
        g.rect(top - 3, top - 1, c - 2, c + 3, 'g')

def diagonals(g, rng, b, n, length, gold):
    g.mass(notch(b, 8, 4))
    placed = []
    for _ in range(300):
        if len(placed) >= n: break
        r = rng.randint(gold[0] + gold[2] + 3, b - length - 3); c = rng.randint(2, 37 - length)
        if any(abs(r - r2) < length + 2 and abs(c - c2) < length + 3 for r2, c2 in placed): continue
        placed.append((r, c))
        d = rng.choice([1, -1])
        for i in range(length):
            cc = c + i if d > 0 else c + length - 1 - i
            g.set(r + i, cc, 'w'); g.set(r + i, cc + (1 if d > 0 else -1), 'w')
    gr, gc, gh, gw = gold
    g.rect(gr, gr + gh - 1, gc, gc + gw - 1, 'g')

def padlock(g, rng, b):
    g.mass(arch(b, 4))
    cy, cx = 13, 19.5
    for r in range(ROWS):
        for c in range(COLS):
            d = math.hypot(r - cy, c - cx)
            if 7 <= d <= 8.9 and r <= cy: g.set(r, c, 'w')
    g.box(14, 32, 8, 31)
    g.rect(32, 32, 18, 21, '.')
    g.disk(21, 19.5, 2.6, 'g'); g.rect(22, 27, 18, 21, 'g')
    g.rect(14, 14, 12, 13, '.'); g.rect(14, 14, 26, 27, '.')

def frame(g, b, entrances, tlen):
    g.hline(b + 1, 0, 39)
    for c in entrances:
        g.rect(b + 1 - tlen, b + 1, c, c + 1, '.')
        g.vline(c - 1, b + 1 - tlen, b + 1); g.vline(c + 2, b + 1 - tlen, b + 1)

def reachable_bad(g):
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
    return [(r, c) for r in range(ROWS) for c in range(COLS) if g.a[r][c] in 'yg' and not seen[r][c]]

def fix_unreachable(g):
    # ulaşılamayan tuğlaları boşa çevirmek yerine çevredeki bir duvarı aç
    for _ in range(40):
        bad = reachable_bad(g)
        if not bad: return 0
        r, c = bad[len(bad) // 2]
        # aşağı doğru ilk duvarı aç
        rr = r
        while rr < ROWS - 1 and g.a[rr][c] != 'w': rr += 1
        if g.a[rr][c] == 'w': g.a[rr][c] = 'y'
        else: break
    return len(reachable_bad(g))

LEVELS = [
    ('t1',   lambda g, R, b: t_tunnel(g, R, b, b - 14, [19], (2, 14, 4, 12)), 38, [19], 6, 1, False),
    ('spi',  lambda g, R, b: spiral(g, R, b, 15, 19, 2, 2), 40, [10], 5, 1, False),
    ('zig',  lambda g, R, b: zigzag(g, R, b, 3, 2, (1, 14, 3, 12), False), 40, [], 0, 1, False),
    ('bank', lambda g, R, b: bank(g, R, b, 4, 4), 41, [30], 4, 1, False),
    ('t2',   lambda g, R, b: t_tunnel(g, R, b, b - 16, [8, 30], (2, 15, 5, 10)), 42, [8, 30], 6, 1, False),
    ('room', lambda g, R, b: rooms(g, R, b, 3, 3, 1), 42, [19], 4, 1, False),
    ('maze', lambda g, R, b: maze(g, R, b, 3, 4, 2), 42, [], 0, 1, False),
    ('coin', lambda g, R, b: coin_pile(g, R, b, 6, 3.2), 43, [5, 33], 5, 1, False),
    ('comb', lambda g, R, b: comb(g, R, b, 5, [8, 14, 11], 3), 43, [], 0, 1, False),
    ('boss1', lambda g, R, b: spiral(g, R, b, 19, 19, 4, 3), 45, [19], 4, 1, True),
    ('rew',  lambda g, R, b: tunnels_reward(g, R, b, 6), 40, [], 0, 1, False),
    ('diag', lambda g, R, b: diagonals(g, R, b, 8, 6, (2, 12, 4, 16)), 43, [12, 26], 5, 1, False),
    ('zig3', lambda g, R, b: zigzag(g, R, b, 5, 2, (0, 15, 3, 10), True), 44, [], 0, 3, False),
    ('t3',   lambda g, R, b: (t_tunnel(g, R, b, b - 12, [19], (2, 4, 4, 32)), g.hline(16, 6, 33), g.rect(16, 16, 18, 21, '.')), 44, [19], 10, 1, False),
    ('room2', lambda g, R, b: rooms(g, R, b, 4, 3, 2), 44, [8], 4, 1, False),
    ('maze2', lambda g, R, b: maze(g, R, b, 2, 4, 3), 45, [], 0, 1, False),
    ('spi2', lambda g, R, b: spiral(g, R, b, 19, 19, 4, 2), 45, [32], 6, 3, False),
    ('bank2', lambda g, R, b: bank(g, R, b, 5, 5), 44, [19], 3, 1, False),
    ('coin2', lambda g, R, b: coin_pile(g, R, b, 8, 3.4), 45, [19], 8, 1, False),
    ('boss2', lambda g, R, b: maze(g, R, b, 2, 4, 4), 46, [], 0, 1, True),
    ('rew2', lambda g, R, b: tunnels_reward(g, R, b, 8), 42, [], 0, 1, False),
    ('comb2', lambda g, R, b: comb(g, R, b, 4, [10, 18, 14, 22], 4), 45, [], 0, 1, False),
    ('diag2', lambda g, R, b: diagonals(g, R, b, 10, 7, (1, 8, 4, 24)), 45, [6, 32], 8, 1, False),
    ('zig4', lambda g, R, b: zigzag(g, R, b, 6, 2, (0, 4, 3, 32), True), 46, [], 0, 3, False),
    ('room3', lambda g, R, b: rooms(g, R, b, 4, 4, 3), 46, [30], 5, 1, False),
    ('t4',   lambda g, R, b: (t_tunnel(g, R, b, b - 10, [6, 19, 32], (1, 6, 4, 28)), g.hline(24, 3, 36), g.rect(24, 24, 12, 13, '.'), g.rect(24, 24, 26, 27, '.'), g.hline(12, 3, 36), g.rect(12, 12, 19, 20, '.')), 46, [19], 4, 1, False),
    ('maze3', lambda g, R, b: maze(g, R, b, 2, 3, 3), 46, [], 0, 3, False),
    ('spi3', lambda g, R, b: spiral(g, R, b, 20, 19, 5, 2), 47, [4], 6, 1, False),
    ('lock', lambda g, R, b: padlock(g, R, b), 46, [19], 10, 1, False),
    ('boss3', lambda g, R, b: maze(g, R, b, 2, 5, 5), 48, [], 0, 1, True),
]

meta = []; out = '/home/claude/kk-levels/v3'
for i, (name, fn, b, ents, tlen, start, boss) in enumerate(LEVELS, 1):
    R = random.Random(1000 + i)
    g = G()
    FRAME_B = b
    fn(g, R, b)
    FRAME_B = None
    if ents: frame(g, b, ents, tlen)
    left = fix_unreachable(g)
    y, gd, w = g.count('y'), g.count('g'), g.count('w')
    img = Image.new('RGBA', (COLS, ROWS), (0, 0, 0, 0)); px = img.load()
    for r in range(ROWS):
        for c in range(COLS):
            if g.a[r][c] in PAL: px[c, r] = PAL[g.a[r][c]]
    fname = f"Bolum_01_{i:02d}.png"; img.save(f"{out}/{fname}")
    bricks = y + gd; d = (i - 1) / 29
    two = max(5, int(round(bricks / 3 * 0.3 / 5)) * 5)
    meta.append({"file": fname, "startBalls": start, "twoStarBalls": two, "speed": round(9.0 + 1.5 * d + (0.3 if boss else 0), 2), "boss": boss})
    print(f"{i:02d} {name:6s} tuğla={bricks:5d} altın={gd:4d} duvar={w:4d} ulaşılamayan={left}{' PATRON' if boss else ''}")
json.dump({"levels": meta}, open(f"{out}/levels.json", "w"), ensure_ascii=False, indent=1)
