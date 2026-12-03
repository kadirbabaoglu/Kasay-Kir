# Üret-ve-ölç: her bölüm yeri için aday haritalar (tohum, kolaylık, başlangıç topu) botla ölçülür;
# zorluk hedefine ve süre sınırına uyan ilk aday seçilir, sonra hız ikiye bölmeyle ayarlanır.
import sys, os, json, math, random, time, numpy as np
from multiprocessing import Pool
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.path.insert(0, os.path.dirname(HERE))
from simlib import run, levels, SKILLS
import levelgen as LG
import gen_worlds as GW
from tune import target_p, speed_ramp

ORIG = levels(os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Levels'))
CH = {'.': (0, 0), 'y': (1, 1), 'g': (2, 1), 'w': (3, 0), '2': (4, 2), '3': (4, 3), '4': (4, 4), '5': (4, 5),
      'e': (5, 1), 'm': (6, 0), 'k': (7, 1), 'd': (8, 0), 'j': (9, 1), 'i': (10, 2), 'p': (1, 1)}
SEEDS = 32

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
    cap = int(cap * (1.0 - 0.12 * e)) if cap < 99999 else cap
    g, left, b = GW.build(spec, w * 1000 + i + 7919 * k, blo, bhi, cap)
    LG.MAZE_BONUS = 0
    return g, left

def measure(t, h, start, speed, lv, tier='orta', seeds=SEEDS, base=0):
    rs = [run(t, h, start, speed, lv['paddle'], lv['world'], base + s + 1, tier) for s in range(seeds)]
    wins = [r['time'] for r in rs if r['win']]
    return dict(p=sum(1 for r in rs if r['win']) / len(rs), tout=sum(1 for r in rs if r['time'] >= 399) / len(rs),
                tw=float(np.mean(wins)) if wins else 999.0, rs=rs)

def slot(idx):
    lv = ORIG[idx]; w, i = lv['world'], lv['idx']
    pt = target_p(w, i)
    ramp = speed_ramp(w, i, lv['boss'])
    lo, hi = max(8.0, ramp - 1.2), min(13.0, ramp + 2.0)
    onboarding = (w == 1 and i <= 5)
    if onboarding: lo = 8.0
    cands = [('orig', lv['types'].copy(), lv['hp'].copy())] if w == 1 else []
    order = [(k, e) for e in (0, 1, -1, 2) for k in range(6)]
    best, best_pen, tried = None, 1e9, 0
    gen_cache = {}
    def candidates():
        for c in cands: yield c
        for k, e in order:
            if w == 1 and e < 0: continue
            g, left = gen(w, i, k, e)
            if left: continue
            t, h = to_arrays(g)
            yield (f"k{k}e{e}", t, h)
    for name, t, h in candidates():
        for start in ((3,) if onboarding else (1, 2, 3)):
            tried += 1
            mlo = measure(t, h, start, lo, lv)
            if mlo['tout'] > 0.05 or mlo['tw'] > 150:
                pen = 2 * mlo['tout'] + max(0, mlo['tw'] - 150) / 100 + max(0, pt - mlo['p'])
                if pen < best_pen: best, best_pen = (name, t, h, start), pen
                break     # yapı yavaş: başlangıç topu çözmez
            if mlo['p'] < pt - 0.04:
                pen = pt - mlo['p']
                if pen < best_pen: best, best_pen = (name, t, h, start), pen
                continue  # daha çok başlangıç topu dene
            mhi = measure(t, h, start, hi, lv)
            if mhi['p'] > pt + 0.08:
                pen = mhi['p'] - pt
                if pen < best_pen: best, best_pen = (name, t, h, start), pen
                break     # çok kolay: başka harita dene
            if onboarding:
                mw = measure(t, h, start, lo, lv, tier='zayif')
                if mw['p'] < 0.5:
                    pen = 0.5 - mw['p']
                    if pen < best_pen: best, best_pen = (name, t, h, start), pen
                    continue
            best, best_pen = (name, t, h, start), 0
            break
        if best_pen == 0: break
        if tried > 60: break
    name, t, h, start = best
    # hız ayarı
    a, b = lo, hi
    pa = measure(t, h, start, a, lv, seeds=64, base=3000)['p']; pb = measure(t, h, start, b, lv, seeds=64, base=3000)['p']
    if pb >= pt: s = b
    elif pa <= pt: s = a
    else:
        for _ in range(7):
            m = (a + b) / 2
            if measure(t, h, start, m, lv, seeds=64, base=3000)['p'] >= pt: a = m
            else: b = m
        s = (a + b) / 2
    s = round(s, 2)
    res = {}
    for tier in SKILLS:
        m = measure(t, h, start, s, lv, tier=tier, seeds=64, base=7000)
        wins = [r for r in m['rs'] if r['win']]
        res[tier] = dict(p=m['p'], tout=m['tout'], tw=m['tw'], t=float(np.mean([r['time'] for r in m['rs']])),
                         open=[r['ballsAtOpen'] for r in wins], bonus=[r['bonusGold'] for r in wins],
                         three=[1 if r['bricksLeftAtOpen'] == 0 else 0 for r in wins], dia=[r['diamonds'] for r in wins])
    return dict(key=f"{w}-{i}", world=w, idx=i, boss=lv['boss'], target=pt, ramp=round(ramp, 2), speed=s, start=start,
                cand=name, pen=round(best_pen, 3), tried=tried, types=t.tolist(), hp=h.tolist(), res=res)

if __name__ == '__main__':
    t0 = time.time()
    sel = [int(x) for x in sys.argv[1].split(',')] if len(sys.argv) > 1 else range(len(ORIG))
    with Pool(2) as p:
        out = p.map(slot, list(sel), chunksize=1)
    json.dump(out, open('tuned2.json' if len(sys.argv) <= 1 else 'tuned2_part.json', 'w'))
    print("bitti %.0f sn" % (time.time() - t0))
