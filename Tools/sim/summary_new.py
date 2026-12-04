# 6.-10. dünyaların özet tablosu (OyunTasarimBelgesi.md için): analyze.py'nin yeni dünyalar sürümü.
import json, sys, numpy as np
import tune_new as T
R = json.load(open('out_new/stats_new.json')); R.sort(key=lambda r: (r['world'], r['idx']))

def attempts(p, pg, nmax=400):
    E, alive = 0.0, 1.0
    for n in range(1, nmax):
        q = pg if n % 4 == 0 else p
        E += alive; alive *= (1 - q)
        if alive < 1e-9: break
    return E

def star_dist(o, two):
    # kazanılan denemede 1/2/3 yıldız olasılıkları (bölüm sonunda en az 1 yıldız)
    st = [1 + (1 if b >= two else 0) + t for b, t in zip(o['open'], o['three'])]
    if not st: return np.array([0, 1.0, 0, 0])
    c = np.bincount(st, minlength=4)[:4].astype(float); return c / c.sum()

out = []
for w in range(6, 11):
    W = [r for r in R if r['world'] == w]
    E = Tt = 0.0; dist = np.zeros(91); dist[0] = 1.0; es = 0.0
    for r in W:
        o = r['res']['orta']; two = T.two_star(o)
        p = max(o['p'], 0.01); pg = max(r['res']['gift']['p'], p)
        e = attempts(p, pg); E += e
        tw = o['tw'] or 120.0; Tt += (e - 1) * max(o['tl'], 10) + tw
        sd = star_dist(o, two); es += (sd * np.arange(4)).sum()
        nd = np.zeros(91)
        for s in range(1, 4):
            nd[s:] += dist[:91 - s] * sd[s]
        dist = nd
    err = [r['res']['orta']['p'] - r['target'] for r in W]
    row = dict(w=w, target=np.mean([r['target'] for r in W]), orta=np.mean([r['res']['orta']['p'] for r in W]),
               zayif=np.mean([r['res']['zayif']['p'] for r in W]), iyi=np.mean([r['res']['iyi']['p'] for r in W]),
               smin=min(r['speed'] for r in W), smax=max(r['speed'] for r in W), pad=T.PADDLE[w], E=E, T=Tt / 60,
               stars=es, p45=dist[45:].sum(), in10=sum(abs(x) <= .10 for x in err), in15=sum(abs(x) <= .15 for x in err))
    out.append(row)
    print(f"| {w} | {row['target']:.2f} | {row['orta']:.2f} | {row['zayif']:.2f} | {row['iyi']:.2f} | {row['smin']:.1f}–{row['smax']:.1f} | %{row['pad']} | {E:.0f} | {Tt/60:.0f} dk | {es:.1f} | {row['p45']:.2f} |".replace('.', ','))
allerr = np.array([r['res']['orta']['p'] - r['target'] for r in R])
print("sapma: ort mutlak %.3f RMS %.3f, ±0.10: %d, ±0.15: %d / %d" % (np.abs(allerr).mean(), np.sqrt((allerr**2).mean()), (np.abs(allerr) <= .1).sum(), (np.abs(allerr) <= .15).sum(), len(R)))
print("toplam deneme %.0f, süre %.0f dk" % (sum(r['E'] for r in out), sum(r['T'] for r in out)))
easy = [r['key'] for r in R if r['res']['orta']['p'] - r['target'] > .15]
hard = [r['key'] for r in R if r['res']['orta']['p'] - r['target'] < -.15]
print("kolay:", ', '.join(easy)); print("zor:", ', '.join(hard))
bo = [r for r in R if r['boss']]
print("patron: olculen %.2f hedef %.2f" % (np.mean([r['res']['orta']['p'] for r in bo]), np.mean([r['target'] for r in bo])))
tw = [r['res']['orta']['tw'] for r in R if r['res']['orta']['tw']]
print("kazanilan bolum ort. sure %.0f sn" % np.mean(tw))
