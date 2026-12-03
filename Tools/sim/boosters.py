import sys, os, json, numpy as np
from multiprocessing import Pool
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from simlib import run
F = {r['key']: r for r in json.load(open('final.json'))}
ROWS = {x['key']: x for x in json.load(open('rows.json'))}
PADDLE = {1: 30, 2: 28, 3: 27, 4: 24, 5: 24}
KEYS = [k for k in sorted(ROWS, key=lambda k: (ROWS[k]['w'], ROWS[k]['i'])) if ROWS[k]['i'] % 3 == 2]
VAR = {'yok': {}, 'top+5': {'plus5': 5}, 'top+10': {'plus5': 10}, 'kalkan8': {'shield': 8}, 'kalkan15': {'shield': 15},
       'kalkan25': {'shield': 25}, 'genis15': {'wide': 15}, 'genis25': {'wide': 25}, 'genis40': {'wide': 40}, 'genisHep': {'wide': 1}}
def work(key):
    r = F[key]; x = ROWS[key]
    t = np.array(r['types'], np.uint8); h = np.array(r['hp'], np.uint8)
    out = {}
    for name, kw in VAR.items():
        rs = [run(t, h, x['start'], x['speed'], PADDLE[x['w']], x['w'], 12000 + s, 'orta', **kw) for s in range(40)]
        wins = [z for z in rs if z['win']]
        out[name] = dict(p=len(wins) / len(rs), t=float(np.mean([z['time'] for z in rs])),
                         p2=float(np.mean([z['ballsAtOpen'] >= x['two'] for z in wins])) if wins else 0)
    return key, out
if __name__ == '__main__':
    with Pool(2) as p: R = dict(p.map(work, KEYS))
    json.dump(R, open('boosters.json', 'w'))
    base = np.array([R[k]['yok']['p'] for k in R])
    for n in VAR:
        pv = np.array([R[k][n]['p'] for k in R])
        E0 = (1 / np.maximum(base, .05)).mean(); E1 = (1 / np.maximum(pv, .05)).mean()
        hard = base < 0.6
        print(f"{n:9s} p {pv.mean():.3f}  Δp {pv.mean()-base.mean():+.3f}  zor bölümlerde Δp {(pv[hard]-base[hard]).mean():+.3f}  beklenen deneme {E0:.2f}->{E1:.2f}  2yıldız {np.mean([R[k][n]['p2'] for k in R]):.2f}")
