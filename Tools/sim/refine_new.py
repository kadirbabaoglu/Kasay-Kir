# tune_new.py sonrası: hedeften 0,12'den çok sapan ya da hediyeli denemesi zayıf bölümleri geniş aramayla yeniden ayarlar.
import sys, os, json, time, numpy as np
from multiprocessing import Pool
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import tune_new as T
from simlib import SKILLS

OPT = dict(es=(0, 1, 2, 3, -1), starts=(1, 2, 3, 4, 5), lo_min=8.5, ks=8, lo_off=1.8, tout_continue=False, tcap=240)

def slot2(key):
    w, i = key
    boss = T.GW.WORLDS[w]['levels'][i - 1]['boss']
    pt = T.target_p(w, i); rp = T.ramp(w, i, boss)
    lo, hi = max(OPT['lo_min'], rp - OPT['lo_off']), min(13.0, rp + 1.6)
    best = None; t0 = time.time()
    for e in OPT['es']:
        if best and time.time() - t0 > OPT['tcap']: break
        for k in range(OPT['ks']):
            g, left = T.gen(w, i, k, e)
            if left: continue
            t, h = T.to_arrays(g)
            for start in OPT['starts']:
                m_lo = T.measure(t, h, start, lo, w, seeds=32, base=500)
                if m_lo['tout'] > 0.08:
                    pen = 1.0 + m_lo['tout'] + max(0.0, pt - m_lo['p'])
                    if best is None or pen < best[0]: best = (pen, f"k{k}e{e}", g, t, h, start)
                    if OPT['tout_continue']: continue   # daha çok topla bölüm daha çabuk biter
                    break
                m_hi = T.measure(t, h, start, hi, w, seeds=32, base=500)
                gm = T.measure(t, h, start + 3, lo, w, seeds=16, base=900, wide=1)['p']
                # hedef bu hız aralığında yakalanabiliyor mu: p_lo >= hedef >= p_hi (ya da en yakını)
                if m_lo['p'] < pt: pen = pt - m_lo['p']
                elif m_hi['p'] > pt: pen = m_hi['p'] - pt
                else: pen = 0.0
                pen += max(0.0, 0.8 - gm) * 0.5 + 0.01 * (start - 1)
                if best is None or pen < best[0]: best = (pen, f"k{k}e{e}", g, t, h, start)
                if m_lo['p'] >= pt: break       # daha çok top gerekmiyor
            if best and best[0] < 0.03: break
        if best and best[0] < 0.03: break
    if best is None: return None
    pen, name, g, t, h, start = best
    a, b = lo, hi
    M = lambda s: T.measure(t, h, start, s, w, seeds=64, base=3000)['p']
    if M(b) >= pt: s = b
    elif M(a) <= pt: s = a
    else:
        for _ in range(7):
            m = (a + b) / 2
            if M(m) >= pt: a = m
            else: b = m
        s = (a + b) / 2
    s = round(s, 2)
    res = {}
    for tier in SKILLS:
        m = T.measure(t, h, start, s, w, tier=tier, seeds=64, base=7000)
        wins = [r for r in m['rs'] if r['win']]; loss = [r for r in m['rs'] if not r['win']]
        res[tier] = dict(p=m['p'], tout=m['tout'], tw=m['tw'] if wins else None,
                         tl=float(np.mean([r['time'] for r in loss])) if loss else 0.0,
                         open=[r['ballsAtOpen'] for r in wins], bonus=[r['bonusGold'] for r in wins],
                         three=[1 if r['bricksLeftAtOpen'] == 0 else 0 for r in wins])
    res['gift'] = dict(p=T.measure(t, h, start + 3, s, w, seeds=32, base=9000, wide=1)['p'])
    out = dict(key=f"{w}-{i}", world=w, idx=i, boss=boss, target=pt, ramp=round(rp, 2), speed=s, start=start,
                cand=name, pen=round(pen, 3), tried=-1, rows=[''.join(r) for r in g.a], res=res)
    print(f"{w}-{i} hedef {pt:.2f} orta {res['orta']['p']:.2f} hediye {res['gift']['p']:.2f} hiz {s} start {start} ({time.time()-t0:.0f} sn)", flush=True)
    return out

if __name__ == '__main__':
    path = os.path.join(HERE, 'out_new', 'stats_new.json')
    R = json.load(open(path))
    thr = float(sys.argv[1]) if len(sys.argv) > 1 else 0.12
    bad = [(r['world'], r['idx']) for r in R if abs(r['res']['orta']['p'] - r['target']) > thr or r['res']['gift']['p'] < 0.7]
    print("yeniden:", len(bad)); t0 = time.time()
    with Pool(2) as p:
        N = p.map(slot2, bad, chunksize=1)
    by = {r['key']: r for r in R}
    for n in N:
        if n is None: continue
        o = by[n['key']]
        old_err = abs(o['res']['orta']['p'] - o['target']) + max(0, 0.7 - o['res']['gift']['p'])
        new_err = abs(n['res']['orta']['p'] - n['target']) + max(0, 0.7 - n['res']['gift']['p'])
        if new_err < old_err: by[n['key']] = n
    R = list(by.values())
    json.dump(R, open(path, 'w'))
    print("bitti %.0f sn" % (time.time() - t0))
