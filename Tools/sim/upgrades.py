import sys, os, json, numpy as np
from multiprocessing import Pool
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from simlib import run
F = {r['key']: r for r in json.load(open('final.json'))}
ROWS = {x['key']: x for x in json.load(open('rows.json'))}
PADDLE = {1: 30, 2: 28, 3: 27, 4: 24, 5: 24}
KEYS = [k for k in sorted(ROWS, key=lambda k: (ROWS[k]['w'], ROWS[k]['i'])) if ROWS[k]['w'] >= 2 and ROWS[k]['i'] % 3 == 1]
def work(key):
    r = F[key]; x = ROWS[key]
    t = np.array(r['types'], np.uint8); h = np.array(r['hp'], np.uint8)
    out = {}
    for u in (0, 2, 5):
        rs = [run(t, h, x['start'], x['speed'], PADDLE[x['w']], x['w'], 15000 + s, 'orta', upg=u) for s in range(48)]
        out[u] = sum(z['win'] for z in rs) / len(rs)
    return key, out
if __name__ == '__main__':
    with Pool(2) as p: R = dict(p.map(work, KEYS))
    json.dump(R, open('upgrades.json', 'w'))
    for u in ('0', '2', '5'):
        print('yükseltme +%s sn' % u, 'p', round(np.mean([R[k][int(u)] for k in R]), 3))
    for w in range(2, 6):
        ks = [k for k in R if ROWS[k]['w'] == w]
        print(w, [round(np.mean([R[k][u] for k in ks]), 3) for u in (0, 2, 5)])
