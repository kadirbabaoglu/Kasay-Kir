import json, numpy as np
R = json.load(open('stats.json'))
R.sort(key=lambda r: (r['world'], r['idx']))

def two_star(o):
    a = sorted(o['open'])
    if not a: return 50
    v = a[int(0.40 * (len(a) - 1))]           # orta oyuncunun kazandığı denemelerin %60'ı 2. yıldızı alır
    return max(5, int(round(v / 5.0)) * 5)

def attempts(p, pg, nmax=400):
    # 3 kayıptan sonra hediyeli deneme (+3 top, geniş raket), sonra sayaç sıfırlanır
    E, alive = 0.0, 1.0
    for n in range(1, nmax):
        q = pg if n % 4 == 0 else p
        E += alive
        alive *= (1 - q)
        if alive < 1e-9: break
    return E

rows = []
for r in R:
    o = r['orta']; two = two_star(o)
    wins = len(o['open'])
    st = [1 + (1 if b >= two else 0) + t for b, t in zip(o['open'], o['three'])]
    gold = [b + bo + 10 * s for b, bo, s in zip(o['open'], o['bonus'], st)]
    p = max(o['p'], 0.01); pg = max(r['gift']['p'], p)
    E = attempts(p, pg)
    tw = o['tw'] or 120.0
    T = (E - 1) * max(o['tl'], 10) + tw
    rows.append(dict(key=r['key'], w=r['world'], i=r['idx'], boss=r['boss'], target=r['target'], p=o['p'],
                     pz=r['zayif']['p'], pi=r['iyi']['p'], pg=r['gift']['p'], speed=r['speed'], start=r['start'], two=two,
                     E=E, T=T, tw=tw, gold_med=float(np.median(gold)) if gold else 0, gold_mean=float(np.mean(gold)) if gold else 0,
                     stars_mean=float(np.mean(st)) if st else 1, p2=float(np.mean([s >= 2 for s in st])) if st else 0,
                     p3=float(np.mean([s >= 3 for s in st])) if st else 0, tout=o['tout'], broken=o['broken'], peak=o['peak'], cand=r['cand']))
json.dump(rows, open('rows.json', 'w'))

err = np.array([x['p'] - x['target'] for x in rows])
print("hedeften sapma: ortalama mutlak %.3f, RMS %.3f, |sapma|>0.15: %d" % (np.abs(err).mean(), np.sqrt((err ** 2).mean()), (np.abs(err) > 0.15).sum()))
for w in range(1, 6):
    W = [x for x in rows if x['w'] == w]
    print(f"Dünya {w}: ort. p_orta {np.mean([x['p'] for x in W]):.2f}  p_zayıf {np.mean([x['pz'] for x in W]):.2f}  p_iyi {np.mean([x['pi'] for x in W]):.2f}  "
          f"deneme {sum(x['E'] for x in W):.0f}  süre {sum(x['T'] for x in W)/60:.0f} dk  ort.altın/kazanma {np.mean([x['gold_mean'] for x in W]):.0f} (medyan {np.median([x['gold_med'] for x in W]):.0f})  "
          f"yıldız beklentisi {sum(x['stars_mean'] for x in W):.1f}/90  hız {min(x['speed'] for x in W):.1f}-{max(x['speed'] for x in W):.1f}")
print()
print("bölüm hedef  orta  zayıf iyi  hediye hız   top  2yıl  deneme süre(sn) altın(ort)")
for x in rows:
    print(f"{x['key']:5s}{'P' if x['boss'] else ' '} {x['target']:.2f}  {x['p']:.2f}  {x['pz']:.2f}  {x['pi']:.2f}  {x['pg']:.2f}  {x['speed']:5.2f} {x['start']}  {x['two']:4d}  {x['E']:4.1f}  {x['T']:5.0f}  {x['gold_mean']:6.0f}")
