# Zorluk eğrisine göre bölüm ayarı: hız (sürekli), başlangıç topu (1-3) ve gerekirse kısa yol açma.
import sys, os, json, heapq, math, os, numpy as np
from multiprocessing import Pool
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from simlib import *

L = levels('levels')
SEEDS = 32

def target_p(w, i):
    """Ortalama oyuncu (orta bot) için bölümü bir denemede kazanma olasılığı hedefi."""
    a = [0.92, 0.88, 0.85, 0.82, 0.79][w - 1]      # dünyanın ilk bölümü
    z = [0.62, 0.58, 0.55, 0.52, 0.50][w - 1]      # dünyanın son normal bölümü
    p = a - (a - z) * (i - 1) / 29
    if i in (11, 21): return 0.95                   # ödül bölümü
    if i in (12, 13, 22, 23): p += 0.05             # ödülden sonra yumuşak dönüş
    p += 0.04 if i % 2 == 1 else -0.04              # kolay-zor ritmi
    if i in (10, 20, 30): p = a - (a - z) * (i - 1) / 29 - 0.12   # patron
    return max(0.35, min(0.97, p))

def speed_ramp(w, i, boss):
    lo, hi = [(8.8, 10.0), (9.2, 10.4), (9.6, 10.8), (9.9, 11.1), (10.2, 11.4)][w - 1]
    return lo + (hi - lo) * (i - 1) / 29 + (0.3 if boss else 0)

def p_win(t, h, start, speed, lv, seeds=SEEDS, tier='orta', base_seed=0):
    rs = [run(t, h, start, speed, lv['paddle'], lv['world'], base_seed + s + 1, tier) for s in range(seeds)]
    return sum(r['win'] for r in rs) / len(rs), rs

def dijkstra(types, hp, sources):
    INF = 10 ** 9
    D = np.full(2400, INF, np.int64)
    pq = []
    for s in sources:
        c = 4 + int(hp[s]) if types[s] not in (0, 6, 8) else 4
        D[s] = c; heapq.heappush(pq, (c, s))
    while pq:
        d, u = heapq.heappop(pq)
        if d > D[u]: continue
        r, c = divmod(u, 40)
        for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            rr, cc = r + dr, c + dc
            if not (0 <= rr < 60 and 0 <= cc < 40): continue
            v = rr * 40 + cc
            if types[v] == 3: continue
            w_ = 4 + int(hp[v]) if types[v] not in (0, 6, 8) else 4
            if d + w_ < D[v]:
                D[v] = d + w_; heapq.heappush(pq, (d + w_, v))
    return D

def shortcut(types, hp, n=1):
    """En uzaktaki altın tuğlalara giden yolu en çok kısaltan duvar hücresini normal tuğlaya çevirir.
    Açılan hücre sayısını döner."""
    opened = 0
    for _ in range(n):
        bottom = [59 * 40 + c for c in range(40) if types[59 * 40 + c] != 3]
        golds = [i for i in range(2400) if types[i] == 2]
        if not golds: break
        Ds = dijkstra(types, hp, bottom)
        far = max(Ds[g] for g in golds)
        cluster = [g for g in golds if Ds[g] >= far - 12]
        Dg = dijkstra(types, hp, cluster)
        cur = min(Ds[g] for g in cluster)
        best, bw = 0, None
        for wc in range(2400):
            if types[wc] != 3: continue
            r, c = divmod(wc, 40)
            if r >= 59: continue
            nb = [rr * 40 + cc for rr, cc in ((r + 1, c), (r - 1, c), (r, c + 1), (r, c - 1)) if 0 <= rr < 60 and 0 <= cc < 40 and types[rr * 40 + cc] != 3]
            for a in nb:
                for b in nb:
                    if a == b: continue
                    gain = cur - (Ds[a] + 5 + Dg[b])
                    if gain > best: best, bw = gain, wc
        if bw is None: break
        types[bw] = 1; hp[bw] = 1; opened += 1
    return opened

def tune(i):
    lv = L[i]; w, k = lv['world'], lv['idx']
    t, h = lv['types'].copy(), lv['hp'].copy()
    pt = target_p(w, k)
    ramp = speed_ramp(w, k, lv['boss'])
    lo_s, hi_s = max(8.0, ramp - 1.2), min(13.0, ramp + 0.6)
    start, cuts, log = 1, 0, []
    for it in range(40):
        p_lo, rs_lo = p_win(t, h, start, lo_s, lv, seeds=32)
        wins = [r['time'] for r in rs_lo if r['win']]
        t_win = float(np.mean(wins)) if wins else 999.0
        tout = sum(1 for r in rs_lo if r['time'] >= 399) / len(rs_lo)
        slow = t_win > 150 or tout > 0.05
        if p_lo >= pt - 0.03 and not slow: break
        if not slow and start < 3 and cuts == 0:
            start += 1; log.append(f"start{start}"); continue
        if cuts < 30 and os.environ.get('KK_CUTS') == '1':
            o = shortcut(t, h, 1)
            if o: cuts += o; log.append("kısayol"); continue
        break
        break
    # hız: hedefe göre ikiye bölme (aynı tohumlarla)
    a, b = lo_s, hi_s
    pa, _ = p_win(t, h, start, a, lv); pb, _ = p_win(t, h, start, b, lv)
    if pb >= pt: s = b
    elif pa <= pt: s = a
    else:
        for _ in range(6):
            m = (a + b) / 2
            pm, _ = p_win(t, h, start, m, lv)
            if pm >= pt: a = m
            else: b = m
        s = (a + b) / 2
    s = round(s, 2)
    # son ölçüm: üç beceri, 48 tohum, başka tohumlar
    res = {}
    for tier in ('zayif', 'orta', 'iyi'):
        p, rs = p_win(t, h, start, s, lv, seeds=48, tier=tier, base_seed=5000)
        wins = [r for r in rs if r['win']]
        res[tier] = dict(p=p, t=float(np.mean([r['time'] for r in rs])), t_win=float(np.mean([r['time'] for r in wins])) if wins else None,
                         open=[r['ballsAtOpen'] for r in wins], bonus=[r['bonusGold'] for r in wins],
                         three=[1 if r['bricksLeftAtOpen'] == 0 else 0 for r in wins], timeout=sum(1 for r in rs if r['time'] >= 399) / 48)
    return dict(key=f"{w}-{k}", world=w, idx=k, boss=lv['boss'], target=pt, speed=s, ramp=round(ramp, 2), start=start, cuts=cuts,
                log=log, types=t.tolist() if cuts else None, hp=h.tolist() if cuts else None, res=res, file=lv['file'])

if __name__ == '__main__':
    import time
    t0 = time.time()
    with Pool(2) as p:
        out = p.map(tune, range(len(L)), chunksize=3)
    json.dump(out, open('tuned.json', 'w'))
    print("bitti %.0f sn" % (time.time() - t0))
