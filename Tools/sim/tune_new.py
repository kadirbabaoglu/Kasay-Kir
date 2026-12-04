# 6.-10. dünyalar için üret-ve-ölç ayarı (tune2.py'nin yeni dünyalar sürümü).
# Her bölüm yeri için aday haritalar (tohum k, kolaylık e, başlangıç topu) orta botla ölçülür; hedefe en yakın
# aday seçilir, hız ikiye bölmeyle ayarlanır, sonra üç bot + hediye denemesi ölçülür.
# Çıktı: out_new/WorldNN/*.png + levels.json, out_new/stats_new.json
import sys, os, json, time, numpy as np
from multiprocessing import Pool
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.path.insert(0, os.path.dirname(HERE))
from simlib import run, SKILLS
import levelgen as LG
import gen_worlds as GW

PADDLE = {6: 24, 7: 23, 8: 23, 9: 22, 10: 22}
A = {6: 0.77, 7: 0.75, 8: 0.73, 9: 0.71, 10: 0.69}
Z = {6: 0.48, 7: 0.47, 8: 0.46, 9: 0.45, 10: 0.44}
RAMP = {6: (10.3, 11.5), 7: (10.5, 11.7), 8: (10.7, 11.9), 9: (10.9, 12.1), 10: (11.1, 12.3)}
CH = {'.': (0, 0), 'y': (1, 1), 'g': (2, 1), 'w': (3, 0), '2': (4, 2), '3': (4, 3), '4': (4, 4), '5': (4, 5),
      'e': (5, 1), 'm': (6, 0), 'k': (7, 1), 'd': (8, 0), 'j': (9, 1), 'i': (10, 2), 'h': (11, 1), 'p': (12, 0)}
SEEDS = 24

def target_p(w, i):
    a, z = A[w], Z[w]
    p = a - (a - z) * (i - 1) / 29
    if i in (11, 21): return 0.95
    if i in (12, 13, 22, 23): p += 0.05
    p += 0.04 if i % 2 == 1 else -0.04
    if i in (10, 20, 30): p = a - (a - z) * (i - 1) / 29 - 0.12
    return max(0.33, min(0.97, p))

def ramp(w, i, boss):
    lo, hi = RAMP[w]
    return lo + (hi - lo) * (i - 1) / 29 + (0.3 if boss else 0)

def to_arrays(g):
    t = np.zeros(2400, np.uint8); h = np.zeros(2400, np.uint8)
    for r in range(60):
        for c in range(40):
            t[r * 40 + c], h[r * 40 + c] = CH[g.a[r][c]]
    return t, h

def gen(w, i, k, e):
    W = GW.WORLDS[w]; spec = dict(W['levels'][i - 1])
    if e != 0 and spec['ent']:
        ent = list(spec['ent'])
        if e > 0:
            extra = [c for c in (38 - x for x in spec['ent']) if all(abs(c - x) > 4 for x in ent)]
            if not extra: extra = [c for c in (5, 33, 19) if all(abs(c - x) > 4 for x in ent)][:1]
            ent += extra[:e]
            if e >= 2: ent += [c for c in (5, 33, 12, 26) if all(abs(c - x) > 4 for x in ent)][:1]
            spec['tlen'] = max(2, spec['tlen'] - 2 * e)
        else:
            if len(ent) > 1: ent = ent[:-1]
            else: spec['tlen'] = spec['tlen'] + 3
        spec['ent'] = ent
    LG.MAZE_BONUS = max(0, e)
    blo, bhi = W['bricks']
    cap = int(W['hits'][0] + (W['hits'][1] - W['hits'][0]) * (i - 1) / 29) + (150 if spec['boss'] else 0)
    if spec['hard']:
        mh, share, style = spec['hard']
        spec['hard'] = (mh, max(0.0, share * (1.0 - 0.3 * e)), style)
    if spec.get('ice'):
        sh, st = spec['ice']; spec['ice'] = (max(0.0, sh * (1.0 - 0.3 * e)), st)
    cap = int(cap * (1.0 - 0.12 * e))
    g, left, b = GW.build(spec, w * 1000 + i + 7919 * k, blo, bhi, cap)
    LG.MAZE_BONUS = 0
    return g, left

def measure(t, h, start, speed, w, tier='orta', seeds=SEEDS, base=0, wide=0):
    rs = [run(t, h, start, speed, PADDLE[w], w, base + s + 1, tier, wide=wide) for s in range(seeds)]
    wins = [r['time'] for r in rs if r['win']]
    return dict(p=sum(1 for r in rs if r['win']) / len(rs), tout=sum(1 for r in rs if r['time'] >= 399) / len(rs),
                tw=float(np.mean(wins)) if wins else 999.0, rs=rs)

def slot(key):
    w, i = key
    boss = GW.WORLDS[w]['levels'][i - 1]['boss']
    pt = target_p(w, i); rp = ramp(w, i, boss)
    lo, hi = max(9.0, rp - 1.2), min(13.0, rp + 1.6)
    order = [(k, e) for e in (0, 1, -1, 2) for k in range(5)]
    best, best_pen, tried = None, 1e9, 0
    for k, e in order:
        g, left = gen(w, i, k, e)
        if left: continue
        t, h = to_arrays(g)
        for start in (1, 2, 3):
            tried += 1
            mlo = measure(t, h, start, lo, w)
            if mlo['tout'] > 0.05 or mlo['tw'] > 150:
                pen = 2 * mlo['tout'] + max(0, mlo['tw'] - 150) / 100 + max(0, pt - mlo['p'])
                if pen < best_pen: best, best_pen = (f"k{k}e{e}", g, t, h, start), pen
                break
            if mlo['p'] < pt - 0.04:
                pen = pt - mlo['p']
                if pen < best_pen: best, best_pen = (f"k{k}e{e}", g, t, h, start), pen
                continue
            mhi = measure(t, h, start, hi, w)
            if mhi['p'] > pt + 0.08:
                pen = mhi['p'] - pt
                if pen < best_pen: best, best_pen = (f"k{k}e{e}", g, t, h, start), pen
                break
            best, best_pen = (f"k{k}e{e}", g, t, h, start), 0
            break
        if best_pen == 0 or tried > 45: break
    name, g, t, h, start = best
    a, b = lo, hi
    M = lambda s: measure(t, h, start, s, w, seeds=48, base=3000)['p']
    pa, pb = M(a), M(b)
    if pb >= pt: s = b
    elif pa <= pt: s = a
    else:
        for _ in range(6):
            m = (a + b) / 2
            if M(m) >= pt: a = m
            else: b = m
        s = (a + b) / 2
    s = round(min(s, rp + 1.0), 2)
    res = {}
    for tier in SKILLS:
        m = measure(t, h, start, s, w, tier=tier, seeds=48, base=7000)
        wins = [r for r in m['rs'] if r['win']]; loss = [r for r in m['rs'] if not r['win']]
        res[tier] = dict(p=m['p'], tout=m['tout'], tw=m['tw'] if wins else None,
                         tl=float(np.mean([r['time'] for r in loss])) if loss else 0.0,
                         open=[r['ballsAtOpen'] for r in wins], bonus=[r['bonusGold'] for r in wins],
                         three=[1 if r['bricksLeftAtOpen'] == 0 else 0 for r in wins])
    gm = measure(t, h, start + 3, s, w, seeds=24, base=9000, wide=1)
    res['gift'] = dict(p=gm['p'])
    return dict(key=f"{w}-{i}", world=w, idx=i, boss=boss, target=pt, ramp=round(rp, 2), speed=s, start=start,
                cand=name, pen=round(best_pen, 3), tried=tried, rows=[''.join(r) for r in g.a], res=res)

def two_star(o):
    a = sorted(o['open'])
    if not a: return 50
    v = a[int(0.40 * (len(a) - 1))]
    return max(5, int(round(v / 5.0)) * 5)


def write_out(R, worlds):
    out_root = os.path.join(HERE, 'out_new')
    for w in worlds:
        folder = os.path.join(out_root, f"World{w:02d}"); os.makedirs(folder, exist_ok=True)
        meta = []
        for r in sorted([x for x in R if x['world'] == w], key=lambda x: x['idx']):
            img = Image.new('RGBA', (40, 60), (0, 0, 0, 0)); px = img.load()
            for rr, row in enumerate(r['rows']):
                for cc, ch in enumerate(row):
                    if ch in LG.PAL: px[cc, rr] = LG.PAL[ch]
            fn = f"Bolum_{w:02d}_{r['idx']:02d}.png"; img.save(os.path.join(folder, fn))
            meta.append({"file": fn, "startBalls": r['start'], "twoStarBalls": two_star(r['res']['orta']),
                         "speed": r['speed'], "boss": r['boss']})
        json.dump({"name": GW.WORLDS[w]['name'], "paddle": PADDLE[w], "levels": meta},
                  open(os.path.join(folder, "levels.json"), "w"), ensure_ascii=False, indent=1)


if __name__ == '__main__':
    worlds = [int(x) for x in sys.argv[1].split(',')] if len(sys.argv) > 1 else [6, 7, 8, 9, 10]
    out_root = os.path.join(HERE, 'out_new')
    t0 = time.time()
    keys = [(w, i) for w in worlds for i in range(1, 31)]
    with Pool(2) as p:
        R = p.map(slot, keys, chunksize=1)
    old = json.load(open(os.path.join(out_root, 'stats_new.json'))) if os.path.exists(os.path.join(out_root, 'stats_new.json')) else []
    old = [x for x in old if x['world'] not in worlds] + R
    json.dump(old, open(os.path.join(out_root, 'stats_new.json'), 'w'))
    write_out(old, worlds)
    print("bitti %.0f sn" % (time.time() - t0))
