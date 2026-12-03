import sys, os, json, numpy as np
from multiprocessing import Pool
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from simlib import run
F = {r['key']: r for r in json.load(open('final.json'))}
ROWS = {x['key']: x for x in json.load(open('rows.json'))}
PADDLE = {1: 30, 2: 28, 3: 27, 4: 24, 5: 24}
KEYS = [k for k in sorted(ROWS, key=lambda k: (ROWS[k]['w'], ROWS[k]['i'])) if ROWS[k]['i'] % 3 == 1]
VAR = {'0': {}, '+2': {'plus5': 2}, '+3': {'plus5': 3}, '+5': {'plus5': 5}, 'pad+2': {'padd': 2}, 'pad+4': {'padd': 4}}
def work(key):
    r = F[key]; x = ROWS[key]
    t = np.array(r['types'], np.uint8); h = np.array(r['hp'], np.uint8)
    out = {}
    for n, kw in VAR.items():
        kw = dict(kw); pd = kw.pop('padd', 0)
        rs = [run(t, h, x['start'], x['speed'], PADDLE[x['w']] + pd, x['w'], 17000 + s, 'orta', **kw) for s in range(48)]
        out[n] = sum(z['win'] for z in rs) / len(rs)
    return key, out
if __name__ == '__main__':
    with Pool(2) as p: R = dict(p.map(work, KEYS))
    json.dump(R, open('startballs.json', 'w'))
    for w in range(1, 6):
        ks = [k for k in R if ROWS[k]['w'] == w]
        print(w, {n: round(np.mean([R[k][n] for k in ks]), 3) for n in VAR})
    print('hepsi', {n: round(np.mean([R[k][n] for k in R]), 3) for n in VAR})
