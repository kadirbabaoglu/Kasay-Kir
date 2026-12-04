# Kasayı Kır - bölüm üretici kütüphanesi (2. dünyadan itibaren).
# Her bölüm 40x60 karakter ızgarasıdır, sonra renkli PNG'ye yazılır.
#   .  boş          y  normal        g  altın kasa     w  çelik duvar
#   2-5 sert (vuruş) e  patlayan      m  çoğaltan       k  anahtar
#   d  kilitli kapı  j  elmas         i  buz            p  tampon (kırılmaz, saptırır)
#   h  hareketli tuğla (satırı boyunca kayar)
import math, random
from collections import deque

COLS, ROWS = 40, 60
PAL = {
    'y': (255, 223, 94, 255), 'g': (255, 176, 0, 255), 'w': (80, 91, 124, 255),
    '2': (160, 168, 188, 255), '3': (140, 149, 171, 255), '4': (120, 130, 154, 255), '5': (100, 111, 137, 255),
    'e': (255, 77, 77, 255), 'm': (168, 85, 247, 255), 'k': (45, 212, 191, 255), 'd': (15, 118, 110, 255),
    'i': (189, 231, 255, 255), 'p': (255, 122, 217, 255), 'j': (52, 211, 153, 255),
    'h': (255, 150, 90, 255),
}
BREAKABLE = set('yg2345ekjih')
HITS = {'y': 1, 'g': 1, '2': 2, '3': 3, '4': 4, '5': 5, 'e': 1, 'k': 1, 'j': 1, 'i': 2, 'h': 1}


class G:
    def __init__(s):
        s.a = [['.'] * COLS for _ in range(ROWS)]
        s.frame_b = None
    def ok(s, r, c): return 0 <= r < ROWS and 0 <= c < COLS
    def set(s, r, c, k):
        r, c = int(round(r)), int(round(c))
        if s.ok(r, c): s.a[r][c] = k
    def get(s, r, c): return s.a[r][c] if s.ok(r, c) else None
    def rect(s, r0, r1, c0, c1, k):
        for r in range(int(r0), int(r1) + 1):
            for c in range(int(c0), int(c1) + 1): s.set(r, c, k)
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
    def ring(s, cy, cx, r_in, r_out, k='w', gaps=(), gap_deg=14, half=None):
        for r in range(ROWS):
            for c in range(COLS):
                d = math.hypot(r - cy, c - cx)
                if r_in <= d <= r_out:
                    if half == 'top' and r > cy: continue
                    if half == 'bottom' and r < cy: continue
                    a = math.degrees(math.atan2(r - cy, c - cx)) % 360
                    if any(abs((a - g + 180) % 360 - 180) < gap_deg for g in gaps): continue
                    s.set(r, c, k)
    def ellipse(s, cy, cx, ry, rx, k='w', thick=1.3, gaps=(), gap_deg=16, fill=None):
        for r in range(ROWS):
            for c in range(COLS):
                d = math.hypot((r - cy) / ry, (c - cx) / rx)
                dout = math.hypot((r - cy) / (ry + thick), (c - cx) / (rx + thick))
                if d >= 1 and dout <= 1:
                    a = math.degrees(math.atan2(r - cy, c - cx)) % 360
                    if any(abs((a - g + 180) % 360 - 180) < gap_deg for g in gaps): continue
                    s.set(r, c, k)
                elif fill and d < 1:
                    s.set(r, c, fill)
    def line(s, r0, c0, r1, c1, k='w', thick=1):
        # 4 komşulu çizgi: çaprazda boşluk kalmaz, top sızmaz
        r0, c0, r1, c1 = int(round(r0)), int(round(c0)), int(round(r1)), int(round(c1))
        dr, dc = abs(r1 - r0), abs(c1 - c0)
        sr, sc = (1 if r1 > r0 else -1), (1 if c1 > c0 else -1)
        err = dc - dr
        r, c = r0, c0
        while True:
            for t in range(thick):
                s.set(r, c + t, k)
            if r == r1 and c == c1: break
            e2 = 2 * err
            if e2 > -dr:
                err -= dr; c += sc
                for t in range(thick): s.set(r, c + t, k)
            if e2 < dc and not (r == r1 and c == c1):
                err += dc; r += sr
    def poly(s, pts, k='w', closed=True, thick=1):
        n = len(pts)
        for i in range(n if closed else n - 1):
            (r0, c0), (r1, c1) = pts[i], pts[(i + 1) % n]
            s.line(r0, c0, r1, c1, k, thick)
    def fill_poly(s, pts, k, only=None):
        for r in range(ROWS):
            for c in range(COLS):
                if inside(r + 0.0, c + 0.0, pts) and (only is None or s.a[r][c] in only):
                    s.a[r][c] = k
    def mass(s, bottoms, k='y'):
        if s.frame_b is not None: bottoms = [s.frame_b] * COLS
        for c in range(COLS):
            for r in range(0, bottoms[c] + 1): s.set(r, c, k)
    def count(s, chars): return sum(1 for row in s.a for x in row if x in chars)
    def cells(s, chars): return [(r, c) for r in range(ROWS) for c in range(COLS) if s.a[r][c] in chars]


def inside(r, c, pts):
    res = False
    n = len(pts)
    for i in range(n):
        (r1, c1), (r2, c2) = pts[i], pts[(i + 1) % n]
        if (r1 > r) != (r2 > r) and c < (c2 - c1) * (r - r1) / (r2 - r1) + c1:
            res = not res
    return res


# ---------------- alt kenar profilleri ----------------
def flat(b): return [b] * COLS
def stairs(b, step=4, h=3, rising=True):
    return [b - ((c // step) * h if rising else (COLS // step - 1 - c // step) * h) // 3 for c in range(COLS)]
def notch(b, w, depth): return [b - depth if abs(c - 19.5) < w / 2 else b for c in range(COLS)]
def arch(b, depth): return [b - int(depth * (1 - ((c - 19.5) / 20) ** 2)) for c in range(COLS)]
def saw(b, w, depth): return [b - (depth if (c // w) % 2 else 0) for c in range(COLS)]


# ---------------- 1. dünyadan gelen genel şablonlar ----------------
def t_tunnel(g, R, b, bar, stems, gold):
    g.mass(stairs(b, 5, 4, R.random() < 0.5) if R.random() < 0.6 else flat(b))
    g.hline(bar, 1, 38)
    for c in stems:
        g.vline(c - 1, bar, b + 1); g.vline(c + 2, bar, b + 1)
        g.rect(bar, b + 1, c, c + 1, '.')
    gr, gc, gh, gw = gold
    g.rect(gr, gr + gh - 1, gc, gc + gw - 1, 'g')

def spiral(g, R, b, cy, cx, rings, gold_r):
    g.mass(arch(b, 4))
    sides = ['b', 'r', 't', 'l']; start = R.randrange(4)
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
    r1 = cy + 3 * rings + gold_r
    g.rect(r1, r1, cx - 1, cx, '.')

def zigzag(g, R, b, legs, width, gold, lined):
    g.mass(saw(b, 8, 2) if R.random() < 0.5 else flat(b))
    c = R.choice([6, 33]); r = b + 1
    pts = [(r, c)]
    for i in range(legs):
        r2 = r - R.randint(5, 8)
        pts.append((r2, c))
        c2 = 33 if c < 20 else 6
        pts.append((r2, c2))
        r, c = r2, c2
    for (r0, c0), (r1, c1) in zip(pts, pts[1:]):
        g.rect(min(r0, r1), max(r0, r1) + width - 1, min(c0, c1), max(c0, c1) + width - 1, '.')
    if lined:
        for (r0, c0), (r1, c1) in zip(pts[1:], pts[2:]):
            if r0 == r1: g.hline(r0 - 1, min(c0, c1) + 3, max(c0, c1) - 2)
    gr, gc, gh, gw = gold
    g.rect(gr, gr + gh - 1, gc, gc + gw - 1, 'g')

MAZE_BONUS = 0   # zorluk ayarı: labirent hücresini büyütür (koridorlar genişler)

def maze(g, R, b, top, cell, gold_cells):
    cell += MAZE_BONUS
    g.mass(flat(b))
    nr = (b - top) // cell; nc = 38 // cell
    c_off = (COLS - nc * cell - 1) // 2
    for i in range(nr + 1): g.hline(top + i * cell, c_off, c_off + nc * cell)
    for j in range(nc + 1): g.vline(c_off + j * cell, top, top + nr * cell)
    start = (nr - 1, nc // 2); seen = {start}; stack = [start]
    while stack:
        i, j = stack[-1]
        nb = [(i + di, j + dj) for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1))
              if 0 <= i + di < nr and 0 <= j + dj < nc and (i + di, j + dj) not in seen]
        if not nb: stack.pop(); continue
        ni, nj = R.choice(nb)
        if ni != i: g.rect(top + max(i, ni) * cell, top + max(i, ni) * cell, c_off + j * cell + 1, c_off + j * cell + cell - 1, 'y')
        else: g.rect(top + i * cell + 1, top + i * cell + cell - 1, c_off + max(j, nj) * cell, c_off + max(j, nj) * cell, 'y')
        seen.add((ni, nj)); stack.append((ni, nj))
    j = nc // 2
    g.rect(top + nr * cell, top + nr * cell, c_off + j * cell + 1, c_off + j * cell + cell - 1, 'y')
    dist = {start: 0}; q = deque([start])
    def open_between(a, bb):
        (i, j), (i2, j2) = a, bb
        if i2 != i: return g.get(top + max(i, i2) * cell, c_off + j * cell + 1) != 'w'
        return g.get(top + i * cell + 1, c_off + max(j, j2) * cell) != 'w'
    while q:
        a = q.popleft()
        for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nb = (a[0] + di, a[1] + dj)
            if 0 <= nb[0] < nr and 0 <= nb[1] < nc and nb not in dist and open_between(a, nb):
                dist[nb] = dist[a] + 1; q.append(nb)
    for (i, j) in sorted(dist, key=lambda k: -dist[k])[:gold_cells]:
        g.rect(top + i * cell + 1, top + i * cell + cell - 1, c_off + j * cell + 1, c_off + j * cell + cell - 1, 'g')

def rooms(g, R, b, rows_n, cols_n, gold_rooms, door_k='.'):
    g.mass(notch(b, 10, 3))
    top = 2; rh = (b - 4 - top) // rows_n; cw = 38 // cols_n
    ids = [(i, j) for i in range(rows_n) for j in range(cols_n)]
    golds = set(R.sample(ids, gold_rooms))
    for i, j in ids:
        r0 = top + i * rh; c0 = 1 + j * cw; r1 = r0 + rh - 2; c1 = c0 + cw - 2
        g.box(r0, r1, c0, c1)
        if (i, j) in golds: g.rect(r0 + 2, r1 - 2, c0 + 2, c1 - 2, 'g')
        k = door_k if (i, j) in golds else '.'
        door = R.choice(['b', 'l', 'r', 't'] if i < rows_n - 1 else ['b', 'l', 'r'])
        if door == 'b': g.rect(r1, r1, (c0 + c1) // 2 - 1, (c0 + c1) // 2, k)
        if door == 't': g.rect(r0, r0, (c0 + c1) // 2 - 1, (c0 + c1) // 2, k)
        if door == 'l': g.rect((r0 + r1) // 2, (r0 + r1) // 2 + 1, c0, c0, k)
        if door == 'r': g.rect((r0 + r1) // 2, (r0 + r1) // 2 + 1, c1, c1, k)

def comb(g, R, b, teeth_gap, heights, gold_rows):
    g.mass(flat(b))
    g.rect(1, gold_rows, 2, 37, 'g')
    g.hline(gold_rows + 1, 0, 39)
    for k, c in enumerate(range(3, 38, teeth_gap)):
        g.vline(c, b - heights[k % len(heights)], b)
    for c in range(1, 39, 9): g.rect(gold_rows + 1, gold_rows + 1, c, c + 1, '.')

def coin_pile(g, R, b, n, rad, fill='g'):
    g.mass(arch(b, 5))
    placed = []
    for _ in range(300):
        if len(placed) >= n: break
        cy, cx = R.randint(4, int(b - rad - 4)), R.uniform(rad + 2, 37 - rad)
        if all(math.hypot(cy - y, cx - x) > 2 * rad + 3 for y, x in placed): placed.append((cy, cx))
    for i, (cy, cx) in enumerate(placed):
        g.ring(cy, cx, rad, rad + 1.25, 'w', gaps=(90 + R.choice([0, 180, 90, -90]),), gap_deg=20)
        if i < max(1, n // 2): g.disk(cy, cx, rad - 0.6, fill)

def tunnels_reward(g, R, b, n):
    g.mass(saw(b, 5, 2))
    for k in range(n):
        c = 3 + k * (34 // max(1, n - 1)) if n > 1 else 19
        top = R.randint(4, b - 12)
        g.rect(top, b + 1, c, c + 1, '.')
        g.rect(top - 3, top - 1, c - 2, c + 3, 'g')

def diagonals(g, R, b, n, length, gold):
    g.mass(notch(b, 8, 4))
    placed = []
    for _ in range(300):
        if len(placed) >= n: break
        r = R.randint(gold[0] + gold[2] + 3, b - length - 3); c = R.randint(2, 37 - length)
        if any(abs(r - r2) < length + 2 and abs(c - c2) < length + 3 for r2, c2 in placed): continue
        placed.append((r, c))
        d = R.choice([1, -1])
        g.line(r, c if d > 0 else c + length - 1, r + length - 1, c + length - 1 if d > 0 else c, 'w', 2)
    gr, gc, gh, gw = gold
    g.rect(gr, gr + gh - 1, gc, gc + gw - 1, 'g')


# ---------------- 2. dünya: korsan sandığı ----------------
def chest(g, R, b, big=False):
    g.mass(arch(b, 3))
    c0, c1 = (3, 36) if big else (6, 33)
    top, bot = 15, b - 4
    g.ring(15, 19.5, (c1 - c0) / 2 - 0.6, (c1 - c0) / 2 + 0.6, 'w', half='top')   # kapak kemeri
    g.box(top, bot, c0, c1)
    g.hline(top + 4, c0, c1)                                                     # kapak çizgisi
    g.box(top + 1, top + 7, 17, 22)                                              # kilit plakası
    g.rect(top + 7, top + 7, 19, 20, '.')
    g.rect(top + 2, top + 5, 18, 21, 'g')
    g.rect(bot - (8 if big else 6), bot - 1, c0 + 1, c1 - 1, 'g')                # sandığın dibi altın
    g.rect(top + 4, top + 4, c0 + 3, c0 + 4, '.'); g.rect(top + 4, top + 4, c1 - 4, c1 - 3, '.')
    g.rect(bot, bot, c0 + 4, c0 + 5, '.'); g.rect(bot, bot, c1 - 5, c1 - 4, '.')

def anchor(g, R, b):
    g.mass(flat(b))
    g.ring(6, 19.5, 2.6, 3.9, 'w', gaps=(90,), gap_deg=22)
    g.disk(6, 19.5, 2.2, 'g')
    g.vline(17, 10, b - 9); g.vline(22, 10, b - 9)
    g.rect(10, 10, 18, 21, '.')
    g.hline(13, 8, 16); g.hline(13, 23, 31)
    cy = b - 21
    g.ring(cy, 19.5, 13.2, 14.5, 'w', half='bottom', gaps=(90,), gap_deg=8)
    for s in (-1, 1):
        x = 19.5 + s * 13.8
        g.line(cy, x, cy - 4, x + s * 3, 'w'); g.line(cy, x, cy - 1, x - s * 4, 'w')
    g.rect(b - 9, b - 9, 18, 21, '.')

def ship(g, R, b, hold_gold=5):
    g.mass(flat(b))
    deck = 22
    g.poly([(deck, 1), (deck + 12, 8), (deck + 12, 31), (deck, 38)], 'w', closed=False, thick=1)
    g.hline(deck, 1, 38)
    g.rect(deck, deck, 18, 21, '.')                                              # ambar kapağı
    for c in (11, 28):
        g.vline(c, 3, deck - 1)
        g.line(4, c + 1, deck - 4, c + 7, 'w'); g.hline(deck - 4, c + 1, c + 7)
    g.rect(deck + 12 - hold_gold, deck + 11, 10, 29, 'g')
    for c in (13, 26): g.rect(deck + 12, deck + 12, c, c + 1, '.')

def waves(g, R, b, n, amp, gold_rows):
    g.mass(saw(b, 6, 2))
    g.rect(1, gold_rows, 1, 38, 'g')
    span = (b - gold_rows - 6) / n
    for k in range(n):
        base = gold_rows + 4 + k * span; ph = R.uniform(0, 6.28)
        pts = [(base + amp * math.sin(c / 4.0 + ph), c) for c in range(0, 40)]
        for (r0, c0), (r1, c1) in zip(pts, pts[1:]): g.line(r0, c0, r1, c1, 'w')
        for gc in R.sample(range(3, 36, 4), 2):
            for c in range(gc, gc + 2):
                for r in range(int(base - amp - 1), int(base + amp + 2)):
                    if g.get(r, c) == 'w': g.set(r, c, 'y')

def compass(g, R, b, rad):
    g.mass(arch(b, 3))
    cy, cx = 4 + rad, 19.5
    g.ring(cy, cx, rad, rad + 1.25, 'w', gaps=(45, 135, 225, 315), gap_deg=8)
    for a in (0, 90, 180, 270):
        dy, dx = math.sin(math.radians(a)), math.cos(math.radians(a))
        g.line(cy + dy * 4.5, cx + dx * 4.5, cy + dy * (rad - 1), cx + dx * (rad - 1), 'w', 2)
    g.ring(cy, cx, 3.0, 4.3, 'w', gaps=(R.choice([45, 135, 225, 315]),), gap_deg=25)
    g.disk(cy, cx, 2.6, 'g')

def xmark(g, R, b):
    g.mass(notch(b, 12, 3))
    g.line(3, 3, b - 6, 34, 'w', 2); g.line(3, 35, b - 6, 4, 'w', 2)
    cy = (3 + b - 6) / 2
    for (r, c) in [(cy - 6, 19), (cy + 6, 19), (cy, 12), (cy, 27)]:
        g.rect(r - 1, r, c, c + 1, '.')
    g.box(int(cy) - 3, int(cy) + 3, 16, 23); g.rect(int(cy) - 2, int(cy) + 2, 17, 22, 'g')
    g.rect(int(cy) + 3, int(cy) + 3, 19, 20, '.')


# ---------------- 3. dünya: firavun mezarı ----------------
def pyramid(g, R, b, layers):
    # İç içe, aynı merkeze küçülen üçgenler; her katın kapısı farklı yerde.
    g.mass(flat(b))
    apex, base = 2, b - 2
    cy = apex + (base - apex) * 0.62
    tri = [(apex, 19.5), (base, 1.0), (base, 38.0)]
    def scaled(k):
        return [(cy + (r - cy) * k, 19.5 + (c - 19.5) * k) for r, c in tri]
    step = min(0.24, 0.72 / layers)
    sizes = [1 - step * i for i in range(layers + 1)]
    for i in range(layers):
        pts = scaled(sizes[i])
        g.poly(pts, 'w')
        side = (i + R.randrange(3)) % 3
        (ar, ac), (lr, lc), (rr, rc) = pts
        # kat kapıları geniş: dar kapı topları dış katta oyalayıp bölümü uzatıyordu (bot ölçümü)
        if side == 0: g.rect(round(lr), round(lr), 18, 21, '.')
        else:
            t = 0.55; r = round(ar + (lr - ar) * t); c = round(ac + ((lc if side == 1 else rc) - ac) * t)
            g.rect(r - 2, r + 2, c - 2, c + 2, '.')
    g.fill_poly(scaled(sizes[layers] + 0.05), 'g', only='y')

def ankh(g, R, b):
    g.mass(flat(b))
    g.ellipse(9, 19.5, 6.5, 5.5, 'w', 1.3, gaps=(90,), gap_deg=14, fill='g')
    g.hline(17, 5, 16); g.hline(17, 23, 34); g.hline(20, 5, 16); g.hline(20, 23, 34)
    g.vline(5, 17, 20); g.vline(34, 17, 20)
    g.vline(16, 17, b - 3); g.vline(23, 17, b - 3)
    g.rect(17, 17, 17, 22, '.')
    g.rect(b - 3, b - 3, 16, 16, '.'); g.rect(b - 6, b - 6, 23, 23, '.')
    g.rect(18, 19, 7, 14, 'g'); g.rect(18, 19, 25, 32, 'g')
    g.rect(18, 19, 16, 16, '.'); g.rect(18, 19, 23, 23, '.')

def eye(g, R, b):
    g.mass(arch(b, 4))
    cy, hw, hh = 16, 18, 9
    up = [(cy - hh * (1 - ((c - 19.5) / hw) ** 2), c) for c in range(2, 38)]
    dn = [(cy + hh * (1 - ((c - 19.5) / hw) ** 2), c) for c in range(2, 38)]
    for pts in (up, dn):
        for (r0, c0), (r1, c1) in zip(pts, pts[1:]): g.line(r0, c0, r1, c1, 'w')
    g.rect(cy - 1, cy + 1, 1, 2, '.'); g.rect(cy - 1, cy + 1, 37, 38, '.')
    g.ring(cy, 19.5, 3.6, 4.9, 'w', gaps=(R.choice([0, 180, 270]),), gap_deg=22)
    g.disk(cy, 19.5, 3.2, 'g')
    g.line(cy + hh + 1, 14, cy + hh + 7, 10, 'w'); g.line(cy + hh + 1, 25, cy + hh + 9, 29, 'w')  # gözyaşı çizgileri

def scarab(g, R, b):
    g.mass(flat(b))
    cy = 20
    g.ellipse(cy, 19.5, 10, 7.5, 'w', 1.3, gaps=(90,), gap_deg=12)
    g.vline(19, cy - 9, cy + 6); g.vline(20, cy - 9, cy + 6)
    g.ellipse(cy - 13, 19.5, 2.2, 3.5, 'w', 1.2, gaps=(90,), gap_deg=30, fill='g')
    for k, dy in enumerate((-5, 0, 5)):
        for s in (-1, 1):
            x0 = 19.5 + s * 8.5
            g.line(cy + dy, x0, cy + dy + 4 - k, x0 + s * 8, 'w')
    g.rect(cy - 6, cy + 4, 14, 17, 'g'); g.rect(cy - 6, cy + 4, 22, 25, 'g')
    g.rect(cy + 6, cy + 6, 19, 20, '.')

def temple(g, R, b, pillars):
    g.mass(stairs(b, 8, 3, True))
    for i in range(5): g.hline(2 + i, 19 - i * 3, 20 + i * 3)
    for i in range(1, 4): g.rect(2 + i, 2 + i, 20 - i * 3 + 1, 19 + i * 3 - 1, 'g')
    g.hline(8, 1, 38)
    xs = [3 + k * (32 // (pillars - 1)) for k in range(pillars)]
    for x in xs: g.vline(x, 9, b - 4); g.vline(x + 1, 9, b - 4)
    g.hline(b - 3, 1, 38)
    for x in xs[:-1]: g.rect(b - 3, b - 3, x + 3, x + 4, '.')
    g.box(13, 24, 14, 25); g.rect(14, 23, 15, 24, 'g'); g.rect(24, 24, 19, 20, '.')
    g.rect(8, 8, 9, 10, '.'); g.rect(8, 8, 29, 30, '.')

def sarcophagus(g, R, b, layers):
    g.mass(notch(b, 10, 3))
    cy, cx = (b - 2) // 2, 19.5
    for i in range(layers):
        h = 4 + 4 * i; w = 3 + 4 * i
        r0, r1, c0, c1 = cy - h, cy + h, int(cx - w), int(cx + w + 1)
        g.poly([(r0, c0 + 2), (r0, c1 - 2), (r0 + 2, c1), (r1 - 2, c1), (r1, c1 - 2), (r1, c0 + 2), (r1 - 2, c0), (r0 + 2, c0)], 'w')
        side = R.choice(['t', 'b', 'l', 'r'])
        if side == 't': g.rect(r0, r0, 19, 20, '.')
        if side == 'b': g.rect(r1, r1, 19, 20, '.')
        if side == 'l': g.rect(cy, cy + 1, c0, c0, '.')
        if side == 'r': g.rect(cy, cy + 1, c1, c1, '.')
    g.rect(cy - 3, cy + 3, 17, 22, 'g')


# ---------------- 4. dünya: ejderha ini ----------------
def cave(g, R, b, fill=0.43, steps=5, gold_n=40):
    g.mass(flat(b))
    top, bot = 1, b - 1
    m = [[(R.random() < fill) for c in range(COLS)] for r in range(ROWS)]
    for _ in range(steps):
        m2 = [[False] * COLS for _ in range(ROWS)]
        for r in range(top, bot + 1):
            for c in range(COLS):
                n = sum(1 for dr in (-1, 0, 1) for dc in (-1, 0, 1)
                        if (dr or dc) and (not (0 <= r + dr < ROWS and 0 <= c + dc < COLS) or m[r + dr][c + dc]))
                m2[r][c] = n >= 5 or (m[r][c] and n >= 4)
        m = m2
    for r in range(top, bot + 1):
        for c in range(COLS):
            if m[r][c]: g.a[r][c] = 'w'
    for c in range(COLS):
        if g.a[top][c] == 'w' and R.random() < 0.7: g.a[top][c] = 'y'
    dep = depth_map(g)
    cand = sorted(((d, rc) for rc, d in dep.items() if g.a[rc[0]][rc[1]] == 'y'), reverse=True)
    for d, (r, c) in cand[:gold_n]: g.a[r][c] = 'g'

def eggs(g, R, b, n, gold_eggs):
    g.mass(arch(b, 4))
    placed = []
    for _ in range(400):
        if len(placed) >= n: break
        cy, cx = R.randint(6, b - 9), R.uniform(6, 33)
        if all(abs(cy - y) > 11 or abs(cx - x) > 9 for y, x in placed): placed.append((cy, cx))
    placed.sort()
    for i, (cy, cx) in enumerate(placed):
        g.ellipse(cy, cx, 4.6, 3.3, 'w', 1.3, gaps=(R.choice([90, 0, 180]),), gap_deg=24,
                  fill='g' if i < gold_eggs else None)

def claws(g, R, b, n):
    g.mass(stairs(b, 5, 3, False))
    g.rect(1, 4, 25, 38, 'g')
    g.hline(5, 22, 39)
    g.rect(5, 5, 30, 31, '.')
    for k in range(n):
        c0 = 1 + k * 7
        g.line(8 + k, c0, b - 4, c0 + 14, 'w', 2)
        gr = R.randint(14, b - 10)
        for r in range(gr, gr + 3):
            for c in range(COLS):
                if g.a[r][c] == 'w' and c0 - 1 <= c <= c0 + 16: g.a[r][c] = 'y'

def jaws(g, R, b, teeth):
    g.mass(flat(b))
    up, lo = 10, b - 12
    g.hline(up, 0, 39); g.hline(lo, 0, 39)
    w = 38 // teeth
    for k in range(teeth):
        x = 1 + k * w
        g.line(up, x, up + 6, x + w // 2, 'w'); g.line(up + 6, x + w // 2, up, x + w, 'w')
        x2 = x + w // 2
        g.line(lo, x2, lo - 6, x2 + w // 2, 'w'); g.line(lo - 6, x2 + w // 2, lo, min(38, x2 + w), 'w')
    g.rect(1, up - 1, 4, 35, 'g')
    for c in (2, 37): g.rect(up, up, c, c, '.'); g.rect(lo, lo, c, c, '.')
    g.rect(up, up, 19, 20, '.')

def scales(g, R, b, rows_n):
    g.mass(saw(b, 8, 2))
    g.rect(1, 3, 1, 38, 'g'); g.hline(4, 0, 39)
    for c in (6, 19, 32): g.rect(4, 4, c, c + 1, '.')
    sp = (b - 10) / rows_n
    for i in range(rows_n):
        cy = 9 + i * sp; off = 0 if i % 2 == 0 else 4
        for cx in range(off, 44, 8):
            g.ring(cy, cx, 3.0, 4.2, 'w', half='bottom', gaps=(90,), gap_deg=10)

def lair(g, R, b):
    g.mass(flat(b))
    g.ring(b - 6, 19.5, 17, 18.3, 'w', half='top', gaps=(150, 30), gap_deg=5)
    g.disk(b - 9, 19.5, 6, 'g')
    for c in (8, 31): g.vline(c, b - 16, b - 6)
    g.ring(b - 6, 19.5, 9.5, 10.8, 'w', half='top', gaps=(R.choice([60, 120]),), gap_deg=12)
    g.rect(b - 6, b - 6, 0, 39, 'w'); g.rect(b - 6, b - 6, 3, 4, '.'); g.rect(b - 6, b - 6, 35, 36, '.')
    g.rect(b - 6, b - 6, 19, 20, '.')


# ---------------- 5. dünya: ninja dojosu ----------------
def pagoda(g, R, b, floors, door_k='d'):
    g.mass(flat(b))
    top = 3; fh = (b - 6 - top) // floors
    for i in range(floors):
        r = top + i * fh; half = 7 + i * 3
        c0, c1 = int(19.5 - half), int(19.5 + half)
        g.hline(r, c0, c1); g.line(r, c0, r - 2, c0 - 3, 'w'); g.line(r, c1, r - 2, c1 + 3, 'w')
        g.vline(c0 + 2, r + 1, r + fh - 1); g.vline(c1 - 2, r + 1, r + fh - 1)
        if i > 0: g.rect(r, r, 19, 20, door_k if i == 1 else '.')
    g.hline(top + floors * fh, 1, 38)
    g.rect(top + floors * fh, top + floors * fh, 19, 20, '.')
    g.rect(top + 1, top + fh - 1, 13, 26, 'g')
    g.rect(1, 2, 18, 21, 'g')

def shuriken(g, R, b, door_k='d'):
    g.mass(arch(b, 3))
    cy, cx = 19, 19.5
    for a in (0, 90, 180, 270):
        ang = math.radians(a)
        tip = (cy + math.sin(ang) * 15, cx + math.cos(ang) * 15)
        side = (cy + math.sin(ang + 1.2) * 6, cx + math.cos(ang + 1.2) * 6)
        g.line(*tip, *side, 'w')
        g.line(*tip, cy + math.sin(ang - 0.35) * 5, cx + math.cos(ang - 0.35) * 5, 'w')
    g.ring(cy, cx, 3.2, 4.5, 'w', gaps=(90,), gap_deg=22)
    g.disk(cy, cx, 2.8, 'g')
    g.rect(cy + 4, cy + 4, 19, 20, door_k)

def bamboo(g, R, b, stalks):
    g.mass(stairs(b, 4, 3, R.random() < 0.5))
    g.rect(1, 3, 1, 38, 'g'); g.hline(4, 0, 39)
    xs = [2 + k * (35 // (stalks - 1)) for k in range(stalks)]
    for x in xs:
        g.vline(x, 5, b - 2); g.vline(x + 1, 5, b - 2)
        for r in range(9, b - 3, 7): g.hline(r, x - 1, x + 2)
        gr = R.randint(8, b - 8); g.rect(gr, gr + 1, x, x + 1, '.')
    for k in range(stalks - 1):
        c = (xs[k] + xs[k + 1]) // 2 + 1
        g.rect(4, 4, c, c + 1, '.')

def torii(g, R, b, door_k='d'):
    g.mass(notch(b, 14, 3))
    g.rect(0, 3, 2, 37, 'g')
    g.hline(5, 1, 38); g.hline(6, 1, 38); g.line(5, 1, 3, 0, 'w'); g.line(5, 38, 3, 39, 'w')
    g.hline(11, 5, 34)
    for c in (8, 30): g.vline(c, 6, b - 1); g.vline(c + 1, 6, b - 1)
    g.vline(19, 6, 11); g.vline(20, 6, 11)
    g.rect(5, 6, 4, 5, door_k); g.rect(5, 6, 34, 35, door_k)
    g.rect(11, 11, 13, 14, '.'); g.rect(11, 11, 25, 26, '.')

def katana(g, R, b):
    g.mass(flat(b))
    g.line(4, 4, b - 8, 33, 'w', 2)
    g.box(b - 9, b - 4, 31, 38); g.rect(b - 8, b - 5, 32, 37, 'y')
    g.line(b - 12, 28, b - 6, 36, 'w')
    g.rect(1, 6, 10, 30, 'g')
    for t in (0.3, 0.6):
        r = int(4 + (b - 12) * t); c = int(4 + 29 * t)
        g.rect(r, r + 1, c, c + 2, '.')


# ---------------- çerçeve ----------------
def frame(g, b, entrances, tlen, door_k='.'):
    g.hline(b + 1, 0, 39)
    for i, c in enumerate(entrances):
        g.rect(b + 1 - tlen, b + 1, c, c + 1, '.')
        g.vline(c - 1, b + 1 - tlen, b + 1); g.vline(c + 2, b + 1 - tlen, b + 1)
        if door_k != '.' and i > 0: g.rect(b + 1 - tlen, b + 1 - tlen, c, c + 1, door_k)


# ---------------- erişim ----------------
def reach(g, blocked):
    seen = [[False] * COLS for _ in range(ROWS)]
    q = deque()
    for c in range(COLS):
        if g.a[ROWS - 1][c] not in blocked: q.append((ROWS - 1, c)); seen[ROWS - 1][c] = True
    while q:
        r, c = q.popleft()
        for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            rr, cc = r + dr, c + dc
            if 0 <= rr < ROWS and 0 <= cc < COLS and not seen[rr][cc] and g.a[rr][cc] not in blocked:
                seen[rr][cc] = True; q.append((rr, cc))
    return seen

def depth_map(g, blocked='wd'):
    dist = {}
    q = deque()
    for c in range(COLS):
        if g.a[ROWS - 1][c] not in blocked: dist[(ROWS - 1, c)] = 0; q.append((ROWS - 1, c))
    while q:
        r, c = q.popleft()
        for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            rr, cc = r + dr, c + dc
            if 0 <= rr < ROWS and 0 <= cc < COLS and (rr, cc) not in dist and g.a[rr][cc] not in blocked:
                dist[(rr, cc)] = dist[(r, c)] + 1; q.append((rr, cc))
    return dist

def connect(g, target, wall):
    # Ulaşılan bölgeden hedefe en az duvar kırarak giden yolu açar (0-1 BFS).
    INF = 10 ** 9
    cost = [[INF] * COLS for _ in range(ROWS)]
    prev = {}
    dq = deque()
    for c in range(COLS):
        k = 1 if g.a[ROWS - 1][c] in wall else 0
        cost[ROWS - 1][c] = k
        (dq.appendleft if k == 0 else dq.append)((ROWS - 1, c))
    while dq:
        r, c = dq.popleft()
        if (r, c) == target: break
        for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            rr, cc = r + dr, c + dc
            if not (0 <= rr < ROWS and 0 <= cc < COLS): continue
            k = 1 if g.a[rr][cc] in wall else 0
            if cost[r][c] + k < cost[rr][cc]:
                cost[rr][cc] = cost[r][c] + k; prev[(rr, cc)] = (r, c)
                (dq.appendleft if k == 0 else dq.append)((rr, cc))
    node = target; opened = 0
    while node in prev or node == target:
        r, c = node
        if g.a[r][c] in wall: g.a[r][c] = 'y'; opened += 1
        if node not in prev: break
        node = prev[node]
    return opened

def fix_unreachable(g):
    # 1) kapılar kapalıyken en az bir anahtara ulaşılmalı
    keys = g.cells('k')
    if keys:
        seen = reach(g, 'wdp')
        if not any(seen[r][c] for r, c in keys): connect(g, keys[0], 'wp')
    # 2) kapılar açıkken her kırılabilir tuğlaya ulaşılmalı
    for _ in range(80):
        seen = reach(g, 'wp')
        bad = [(r, c) for r in range(ROWS) for c in range(COLS) if g.a[r][c] in BREAKABLE and not seen[r][c]]
        if not bad: return 0
        if connect(g, bad[0], 'wp') == 0: break
    seen = reach(g, 'wp')
    return sum(1 for r in range(ROWS) for c in range(COLS) if g.a[r][c] in BREAKABLE and not seen[r][c])

def total_hits(g): return sum(HITS[x] for row in g.a for x in row if x in HITS)

def cap_hits(g, R, cap):
    # Toplam vuruş sınırı aşılırsa sert tuğlaların bir kısmı yumuşatılır.
    excess = total_hits(g) - cap
    hard = g.cells('2345'); R.shuffle(hard)
    while excess > 0 and hard:
        nxt = []
        for (r, c) in hard:
            if excess <= 0: break
            v = int(g.a[r][c]); g.a[r][c] = 'y' if v == 2 else str(v - 1); excess -= 1
            if v > 2: nxt.append((r, c))
        hard = nxt


# ---------------- özellikler (tuğla türleri) ----------------
def harden(g, R, maxhp, share, style='depth', minhp=2):
    if maxhp < 2 or share <= 0: return
    ys = g.cells('y')
    if not ys: return
    golds = g.cells('g')
    def hp_of(f):
        return max(minhp, min(maxhp, int(round(minhp + f * (maxhp - minhp) + R.uniform(-0.5, 0.5)))))
    if style == 'depth':
        dep = depth_map(g, 'wd'); md = max([dep.get(rc, 0) for rc in ys] + [1])
        for (r, c) in ys:
            f = dep.get((r, c), 0) / md
            if R.random() < share * 2 * f: g.a[r][c] = str(hp_of(f))
    elif style == 'bands':
        bh = R.choice([2, 3])
        hp = {}
        for (r, c) in ys:
            band = r // bh
            if band % 2 == 1 and R.random() < share * 2.2:
                hp.setdefault(band, hp_of(R.random()))
                g.a[r][c] = str(hp[band])
    elif style == 'guard':
        gr = 3
        for (r, c) in ys:
            if golds and min(max(abs(r - a), abs(c - b2)) for a, b2 in golds) <= gr:
                g.a[r][c] = str(maxhp)
            elif R.random() < share * 0.5:
                g.a[r][c] = str(hp_of(R.random() * 0.5))
    elif style == 'checker':
        for (r, c) in ys:
            if ((r // 2) + (c // 2)) % 2 == 0 and R.random() < share * 2:
                g.a[r][c] = str(minhp + ((r // 2) % (maxhp - minhp + 1)))
    elif style == 'clumps':
        target = share * len(ys); done = 0
        for _ in range(200):
            if done >= target: break
            r0, c0 = R.choice(ys); rad = R.uniform(1.5, 3.5); hp = str(hp_of(R.random()))
            for (r, c) in ys:
                if g.a[r][c] == 'y' and math.hypot(r - r0, c - c0) <= rad:
                    g.a[r][c] = hp; done += 1
    elif style == 'rings':
        if not golds: return harden(g, R, maxhp, share, 'depth', minhp)
        cy = sum(r for r, _ in golds) / len(golds); cx = sum(c for _, c in golds) / len(golds)
        md = max(math.hypot(r - cy, c - cx) for r, c in ys)
        for (r, c) in ys:
            d = math.hypot(r - cy, c - cx) / md
            if int(d * 9) % 2 == 0 and R.random() < share * 2:
                g.a[r][c] = str(hp_of(1 - d))

def explosives(g, R, style, n):
    ys = g.cells('y2345')
    if not ys or n <= 0: return
    if style == 'scatter':
        for (r, c) in R.sample(ys, min(n, len(ys))): g.a[r][c] = 'e'
    elif style == 'grid':
        step = max(3, n)
        for (r, c) in ys:
            if r % step == 1 and (c + (r // step) * 2) % step == 1: g.a[r][c] = 'e'
    elif style == 'chains':
        for _ in range(n):
            r, c = R.choice(ys)
            dr, dc = R.choice([(1, 0), (0, 1), (1, 1), (1, -1)])
            for k in range(R.randint(4, 8)):
                if g.get(r + dr * k, c + dc * k) in ('y', '2', '3', '4', '5'): g.a[r + dr * k][c + dc * k] = 'e'
    elif style == 'ring':
        golds = g.cells('g')
        if not golds: return explosives(g, R, 'scatter', n)
        for (r, c) in ys:
            d = min(max(abs(r - a), abs(c - b2)) for a, b2 in golds)
            if d == 2 and R.random() < 0.5: g.a[r][c] = 'e'
        explosives(g, R, 'scatter', n)

def multipliers(g, R, style, n, b):
    if n <= 0: return
    if style == 'row':
        rr = min(ROWS - 4, b + 6)
        xs = [int(2 + k * (34 / max(1, n - 1))) for k in range(n)] if n > 1 else [19]
        for x in xs: g.rect(rr, rr + 1, x, x + 1, 'm')
    elif style == 'tunnel':
        # çerçevedeki giriş tünellerinin içi
        placed = 0
        for c in range(COLS - 1):
            if placed >= n: break
            r = b + 1
            if g.a[r][c] == '.' and g.a[r][c + 1] == '.' and g.get(r, c - 1) == 'w':
                g.rect(r - 1, r, c, c + 1, 'm'); placed += 1
        if placed < n: multipliers(g, R, 'row', n - placed, b)
    elif style == 'inside':
        empties = [(r, c) for (r, c) in g.cells('.') if r < b and g.get(r + 1, c) == '.' and g.get(r, c + 1) == '.']
        for (r, c) in R.sample(empties, min(n, len(empties))): g.rect(r, r, c, c, 'm')
        if len(empties) < n: multipliers(g, R, 'row', n - len(empties), b)

def keys_doors(g, R, style, b, n_keys=1):
    golds = g.cells('g')
    if style == 'vault' and golds:
        r0 = min(r for r, _ in golds) - 1; r1 = max(r for r, _ in golds) + 1
        c0 = min(c for _, c in golds) - 1; c1 = max(c for _, c in golds) + 1
        for r in range(r0, r1 + 1):
            for c in range(c0, c1 + 1):
                if (r in (r0, r1) or c in (c0, c1)) and g.get(r, c) not in (None, 'g', 'w'): g.set(r, c, 'w')
        side = 'b' if r1 < ROWS - 1 else 'l'
        if side == 'b': g.rect(r1, r1, (c0 + c1) // 2 - 1, (c0 + c1) // 2 + 1, 'd')
        else: g.rect((r0 + r1) // 2, (r0 + r1) // 2 + 1, c0, c0, 'd')
    # anahtarlar: kapılar kapalıyken ulaşılan, orta derinlikteki normal tuğlalar
    dep = depth_map(g, 'wd')
    cand = [(d, rc) for rc, d in dep.items() if g.a[rc[0]][rc[1]] in 'y2345' and d > 6]
    if style == 'hang' or not cand:
        rr = min(ROWS - 6, b + 5)
        for k in range(n_keys):
            c = R.choice([6, 12, 27, 33]); g.box(rr - 1, rr + 2, c - 1, c + 2); g.rect(rr, rr + 1, c, c + 1, 'k')
            g.rect(rr + 2, rr + 2, c, c + 1, '.')
        return
    cand.sort()
    mid = cand[len(cand) // 3: 2 * len(cand) // 3] or cand
    for d, (r, c) in R.sample(mid, min(n_keys, len(mid))):
        for rr in (r, r + 1):
            for cc in (c, c + 1):
                if g.get(rr, cc) in ('y', '2', '3', '4', '5'): g.a[rr][cc] = 'k'

def diamonds(g, R, style, frac):
    ys = g.cells('y')
    if not ys or frac <= 0: return
    if style == 'sprinkle':
        for (r, c) in R.sample(ys, int(len(ys) * frac)): g.a[r][c] = 'j'
    elif style == 'pockets':
        n = max(1, int(len(ys) * frac / 9))
        for _ in range(n):
            r0, c0 = R.choice(ys)
            for r in range(r0 - 1, r0 + 2):
                for c in range(c0 - 1, c0 + 2):
                    if g.get(r, c) == 'y': g.a[r][c] = 'j'
    elif style == 'reward':
        # Ödül bölümü: frac = hedef elmas sayısı; 3x3'lük parlak yığınlar halinde, birbirinden aralıklı.
        target = int(frac); placed = 0; centers = []
        for _ in range(2000):
            if placed >= target: break
            r0, c0 = R.choice(ys)
            if any(abs(r0 - a) < 5 and abs(c0 - b2) < 5 for a, b2 in centers): continue
            centers.append((r0, c0))
            for r in range(r0 - 1, r0 + 2):
                for c in range(c0 - 1, c0 + 2):
                    if placed < target and g.get(r, c) == 'y': g.a[r][c] = 'j'; placed += 1


# ---------------- 1. dünya: banka ve asma kilit ----------------
def bank(g, R, b, cols_n, vault_r):
    g.mass(stairs(b, 6, 3, True))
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

def padlock(g, R, b):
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


# ================= 6.-10. dünyalar: yeni özellikler =================
def ice(g, R, share, style='depth'):
    """Normal tuğlaların bir kısmını buza (2 vuruş) çevirir."""
    ys = g.cells('y')
    if not ys or share <= 0: return
    golds = g.cells('g')
    if style == 'depth':
        dep = depth_map(g, 'wdp'); md = max([dep.get(rc, 0) for rc in ys] + [1])
        for (r, c) in ys:
            if R.random() < share * 2 * dep.get((r, c), 0) / md: g.a[r][c] = 'i'
    elif style == 'shell' and golds:
        for (r, c) in ys:
            d = min(max(abs(r - a), abs(c - b2)) for a, b2 in golds)
            if d <= 3 or R.random() < share * 0.4: g.a[r][c] = 'i'
    elif style == 'bands':
        for (r, c) in ys:
            if (r // 2) % 3 == 0 and R.random() < share * 3: g.a[r][c] = 'i'
    else:
        for (r, c) in R.sample(ys, int(len(ys) * share)): g.a[r][c] = 'i'

def mover_lane(g, r, c0, c1, seg, gap, phase=0):
    """r satırında c0..c1 arası boş bir şerit açar, içine seg uzunlukta, gap aralıklı hareketli tuğlalar koyar.
    Şeridin iki ucu duvarla kapanır; tuğlalar şerit içinde gidip gelir."""
    g.rect(r, r, c0, c1, '.')
    g.set(r, c0 - 1, 'w'); g.set(r, c1 + 1, 'w')
    c = c0 + phase
    while c + seg - 1 <= c1 - 1:
        g.rect(r, r, c, c + seg - 1, 'h')
        c += seg + gap

def movers(g, R, style, n, b):
    """Hareketli sıralar. 'mass': tuğla kütlesinin içinden geçen şeritler; 'gate': kasanın hemen altında bir kapı;
    'open': açık alanda, çerçevenin altında süpüren sıralar."""
    if n <= 0: return
    golds = g.cells('g')
    if style == 'gate' and golds:
        r = min(ROWS - 3, max(r for r, _ in golds) + 2)
        c0 = max(1, min(c for _, c in golds) - 4); c1 = min(38, max(c for _, c in golds) + 4)
        mover_lane(g, r, c0, c1, 3, 3)
        n -= 1
    if style in ('mass', 'gate'):
        top = max(4, (min(r for r, _ in golds) if golds else 8) + 2)
        rows = [r for r in range(top, b - 1) if g.count('w') >= 0 and sum(1 for c in range(2, 38) if g.a[r][c] == 'w') <= 3]
        R.shuffle(rows); used = []
        for r in rows:
            if n <= 0: break
            if any(abs(r - u) < 4 for u in used): continue
            # şerit duvar kesmesin: duvarsız en uzun aralık
            best = (0, 0, 0); c = 1
            while c < 39:
                if g.a[r][c] in 'wd': c += 1; continue
                s = c
                while c < 39 and g.a[r][c] not in 'wd': c += 1
                if c - s > best[0]: best = (c - s, s, c - 1)
            ln, c0, c1 = best
            if ln < 12: continue
            mover_lane(g, r, c0 + 1, c1 - 1, R.choice([3, 4, 5]), R.choice([3, 4]), R.randrange(3))
            used.append(r); n -= 1
    if style == 'open' or n > 0:
        for k in range(n):
            r = min(ROWS - 6, b + 4 + 3 * k)
            mover_lane(g, r, 1, 38, R.choice([4, 5, 6]), R.choice([5, 6, 7]), R.randrange(4))

def bumpers(g, R, style, n, b):
    """Tamponlar (kırılmaz, topu saptırır). 'field': çerçevenin altında, açık alanda üçgen düzen;
    'pockets': kütlenin içindeki boş ceplerde; 'plinko': n satırlık çivi tahtası (önceden açılmış boşluğa)."""
    if n <= 0: return
    if style == 'field':
        rows = [b + 5, b + 8, b + 11][:max(1, min(3, n // 3))]
        for k, r in enumerate(rows):
            if r >= ROWS - 5: break
            cnt = 3 + k
            for j in range(cnt):
                c = int(round(6 + (27 / max(1, cnt - 1)) * j)) if cnt > 1 else 19
                if g.get(r, c) == '.': g.set(r, c, 'p')
    elif style == 'pockets':
        cand = [(r, c) for (r, c) in g.cells('.') if r < b and all(g.get(r + dr, c + dc) == '.' for dr in (-1, 0, 1) for dc in (-1, 0, 1))]
        R.shuffle(cand); placed = []
        for (r, c) in cand:
            if len(placed) >= n: break
            if any(abs(r - a) < 3 and abs(c - b2) < 3 for a, b2 in placed): continue
            g.set(r, c, 'p'); placed.append((r, c))
        if len(placed) < n: bumpers(g, R, 'field', n - len(placed), b)

def plinko_area(g, r0, r1, c0, c1, step=3):
    g.rect(r0, r1, c0, c1, '.')
    for i, r in enumerate(range(r0 + 1, r1, 2)):
        off = (step // 2) if i % 2 else 0
        for c in range(c0 + 1 + off, c1, step): g.set(r, c, 'p')

# ---------------- 6. dünya: buz kalesi ----------------
def castle(g, R, b, towers=2):
    g.mass(flat(b))
    top = 6
    g.box(top, b - 2, 4, 35)
    for c in range(4, 36, 2): g.set(top - 1, c, 'w')          # mazgallar
    for c in ([5, 30] if towers == 2 else [5, 17, 30]):
        g.box(top - 4, top + 10, c, c + 4); g.rect(top + 10, top + 10, c + 2, c + 2, '.')
        g.rect(top - 3, top - 2, c + 1, c + 3, 'g')
    g.box(top + 8, top + 18, 14, 25); g.rect(top + 9, top + 17, 15, 24, 'g')   # iç kale
    g.rect(top + 18, top + 18, 19, 20, '.')
    g.rect(b - 2, b - 2, 18, 21, '.')                             # kapı
    g.hline(top + 22, 8, 31); g.rect(top + 22, top + 22, R.choice([9, 29]), R.choice([9, 29]) + 1, '.')

def snowflake(g, R, b, arms=6, rad=14):
    g.mass(arch(b, 4))
    cy, cx = 19, 19.5
    for k in range(arms):
        a = math.radians(90 + k * 360 / arms)
        ex, ey = cx + math.cos(a) * rad, cy - math.sin(a) * rad
        g.line(cy, cx, ey, ex, 'w')
        for t in (0.45, 0.75):
            bx, by = cx + math.cos(a) * rad * t, cy - math.sin(a) * rad * t
            for s in (-1, 1):
                a2 = a + s * math.radians(45)
                g.line(by, bx, by - math.sin(a2) * 3.5, bx + math.cos(a2) * 3.5, 'w')
    g.ring(cy, cx, 3.0, 4.2, 'w', gaps=(R.choice([30, 150, 270]),), gap_deg=25)
    g.disk(cy, cx, 2.6, 'g')

def icicles(g, R, b, n=7):
    g.mass(flat(b))
    g.rect(1, 4, 2, 37, 'g'); g.hline(5, 0, 39)
    xs = [3 + k * (34 // (n - 1)) for k in range(n)]
    for x in xs:
        ln = R.randint(b // 2, b - 6)
        for r in range(6, 6 + ln):
            w = max(0, int(2 * (1 - (r - 6) / ln)))
            g.rect(r, r, x - w, x + w, 'w')
    for k in range(n - 1):
        c = (xs[k] + xs[k + 1]) // 2
        g.rect(5, 5, c, c + 1, '.')

def igloo(g, R, b):
    g.mass(flat(b))
    cy, cx = b - 6, 19.5
    for rr, gap in ((16, R.choice([45, 135])), (11, R.choice([60, 120])), (6.5, 90)):
        g.ring(cy, cx, rr, rr + 1.1, 'w', half='top', gaps=(gap,), gap_deg=10)
    g.hline(cy, 2, 37)
    g.rect(cy, cy, 18, 21, '.')
    g.disk(cy - 2, cx, 4.2, 'g'); g.rect(cy - 1, cy - 1, 14, 25, 'y')

# ---------------- 7. dünya: şeker fabrikası ----------------
def lollipops(g, R, b, n=3, gold_n=2):
    g.mass(flat(b))
    xs = [8, 19.5, 31] if n == 3 else [10, 29.5]
    golds = set(R.sample(range(len(xs)), min(gold_n, len(xs))))
    for k, x in enumerate(xs):
        cy = R.randint(10, 15)
        g.ring(cy, x, 4.6, 5.8, 'w', gaps=(R.choice([0, 180, 270]),), gap_deg=22)
        g.ring(cy, x, 2.0, 2.9, 'w', gaps=(R.choice([90, 0, 180]),), gap_deg=30)
        if k in golds: g.disk(cy, x, 1.6, 'g'); g.rect(cy - 4, cy - 3, int(x) - 1, int(x) + 1, 'g')
        g.vline(int(x), cy + 6, b - 2); g.vline(int(x) + 1, cy + 6, b - 2)

def candy_cane(g, R, b, stripes=5):
    g.mass(flat(b))
    for k in range(stripes):
        c0 = -6 + k * 9
        g.line(4, c0 + 12, b - 4, c0, 'w', 2)
        g.rect(R.randint(10, b - 10), 0, 0, 0, '.')
    for k in range(stripes):
        c0 = -6 + k * 9; r = R.randint(12, b - 8); c = int(c0 + 12 - (r - 4) * 12 / (b - 8))
        g.rect(r, r + 1, c - 1, c + 2, '.')
    g.rect(1, 3, 26, 37, 'g'); g.hline(4, 24, 39)
    g.rect(4, 4, 30, 31, '.')

def conveyor(g, R, b, belts=4):
    g.mass(flat(b))
    g.rect(1, 3, 10, 29, 'g'); g.hline(4, 6, 33); g.vline(6, 1, 4); g.vline(33, 1, 4)
    g.rect(4, 4, 19, 20, '.')
    step = (b - 10) // belts
    for k in range(belts):
        r = 8 + k * step
        left = k % 2 == 0
        g.hline(r, 0 if left else 6, 33 if left else 39)
        mover_lane(g, r + 2, 2, 37, R.choice([4, 5]), R.choice([4, 5]), R.randrange(3))

def gumball(g, R, b):
    g.mass(flat(b))
    cy, cx = 15, 19.5
    g.ring(cy, cx, 11, 12.3, 'w', gaps=(270,), gap_deg=8)
    for k in range(7):
        a = R.uniform(0, 2 * math.pi); d = R.uniform(2, 7.5)
        g.disk(cy + math.sin(a) * d, cx + math.cos(a) * d, 1.5, 'g' if k < 4 else 'e')
    g.box(cy + 12, b - 3, 14, 25); g.rect(cy + 13, b - 4, 15, 24, 'y')
    g.rect(b - 3, b - 3, 18, 21, '.')

# ---------------- 8. dünya: langirt salonu ----------------
def flippers(g, R, b):
    g.mass(flat(b))
    g.line(b - 10, 1, b - 3, 16, 'w', 2); g.line(b - 10, 38, b - 3, 22, 'w', 2)
    g.rect(b - 3, b - 1, 18, 21, '.')
    for x in (8, 31):
        g.line(b - 20, x - 3, b - 14, x + 2, 'w')
    g.rect(1, 4, 12, 27, 'g'); g.hline(5, 8, 31); g.rect(5, 5, 19, 20, '.')
    plinko_area(g, 9, 17, 6, 33, 4)

def table(g, R, b, lanes=4):
    g.mass(flat(b))
    xs = [4 + k * (31 // lanes) for k in range(lanes + 1)]
    for x in xs: g.vline(x, 1, 12)
    golds = R.sample(range(lanes), max(1, lanes // 2))
    for k in golds: g.rect(1, 4, xs[k] + 1, xs[k + 1] - 1, 'g')
    g.hline(13, 3, 36); g.rect(13, 13, 9, 10, '.'); g.rect(13, 13, 29, 30, '.')
    for (r, c, d) in ((b - 12, 5, 1), (b - 12, 34, -1)):
        g.poly([(r, c), (r + 6, c), (r + 6, c + 5 * d)], 'w')
    plinko_area(g, 17, 25, 8, 31, 3)

def plinko(g, R, b, rows=4):
    g.mass(flat(b))
    g.rect(1, 5, 4, 35, 'g'); g.hline(6, 2, 37)
    for c in (8, 19, 30): g.rect(6, 6, c, c + 1, '.')
    plinko_area(g, 10, 10 + rows * 2, 2, 37, 4)
    g.hline(12 + rows * 2, 4, 35); g.rect(12 + rows * 2, 12 + rows * 2, 18, 21, '.')

# ---------------- 9. dünya: robot laboratuvarı ----------------
def circuit(g, R, b, traces=7):
    g.mass(flat(b))
    g.box(2, 9, 12, 27); g.rect(3, 8, 13, 26, 'g')
    for c in range(14, 26, 3): g.vline(c, 10, 12)
    g.rect(9, 9, 19, 20, '.')
    for _ in range(traces):
        r, c = R.randint(14, b - 6), R.randint(3, 36)
        for _ in range(R.randint(3, 5)):
            if R.random() < 0.5:
                c2 = max(1, min(38, c + R.choice([-1, 1]) * R.randint(4, 10))); g.hline(r, c, c2); c = c2
            else:
                r2 = max(13, min(b - 3, r + R.choice([-1, 1]) * R.randint(3, 7))); g.vline(c, r, r2); r = r2

def robot(g, R, b):
    g.mass(flat(b))
    g.vline(19, 1, 4); g.vline(20, 1, 4); g.rect(0, 1, 18, 21, 'g')
    g.box(5, b - 6, 5, 34)
    for x in (10, 25):
        g.box(9, 15, x, x + 5); g.rect(10, 14, x + 1, x + 4, 'g'); g.rect(15, 15, x + 2, x + 3, '.')
    for c in range(9, 31, 3): g.vline(c, b - 14, b - 9)
    g.hline(b - 15, 8, 31); g.hline(b - 8, 8, 31)
    g.rect(b - 6, b - 6, 18, 21, '.')
    g.rect(b - 15, b - 15, 19, 20, '.')

def gears(g, R, b, n=3):
    g.mass(flat(b))
    spots = [(12, 10), (12, 29.5), (26, 19.5)][:n]
    gold = R.randrange(n)
    for k, (cy, cx) in enumerate(spots):
        teeth = [a for a in range(0, 360, 45)]
        g.ring(cy, cx, 5.2, 6.4, 'w', gaps=[a + 22 for a in teeth][::2], gap_deg=9)
        g.ring(cy, cx, 1.6, 2.6, 'w', gaps=(R.choice([0, 90, 180, 270]),), gap_deg=35)
        if k == gold: g.disk(cy, cx, 1.3, 'g'); g.ring(cy, cx, 3.0, 4.6, 'g')
        else: g.ring(cy, cx, 3.0, 4.6, 'e' if R.random() < 0.5 else 'y')

# ---------------- 10. dünya: altın şehir ----------------
def skyline(g, R, b, n=6):
    g.mass(flat(b))
    w = 38 // n; tallest = R.randrange(n)
    for k in range(n):
        c0 = 1 + k * w; h = R.randint(14, b - 8) if k != tallest else b - 4
        top = b - h
        g.box(top, b - 1, c0, c0 + w - 1)
        for r in range(top + 3, b - 2, 4): g.rect(r, r, c0 + w // 2 - 1, c0 + w // 2, '.')
        if k == tallest: g.rect(top + 1, top + 4, c0 + 1, c0 + w - 2, 'g')
        g.rect(b - 1, b - 1, c0 + 1, c0 + 2, '.')
    g.rect(0, 1, 2, 37, 'g')

def crown(g, R, b):
    g.mass(flat(b))
    pts = [(6, 3), (16, 9), (4, 13), (14, 19.5), (4, 26), (16, 30), (6, 36), (24, 36), (24, 3)]
    g.poly(pts, 'w')
    g.rect(24, 24, 18, 21, '.')
    for (r, c) in ((8, 3), (6, 13), (6, 26), (8, 36)): g.disk(r - 3, c, 1.3, 'j')
    g.rect(17, 22, 12, 27, 'g')
    g.hline(15, 6, 33); g.rect(15, 15, R.choice([10, 29]), R.choice([10, 29]) + 1, '.')

def treasury(g, R, b, vaults=4):
    g.mass(flat(b))
    xs = [2, 11, 20, 29][:vaults]
    for x in xs:
        top = R.randint(3, 10)
        g.box(top, top + 10, x, x + 8)
        g.rect(top + 2, top + 8, x + 2, x + 6, 'g')
        g.rect(top + 10, top + 10, x + 3, x + 5, '.')
    g.hline(24, 1, 38); g.rect(24, 24, 6, 7, '.'); g.rect(24, 24, 32, 33, '.')
