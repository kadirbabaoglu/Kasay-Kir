# refine_new.py sonrası hâlâ sapan bölümler: zorlar daha çok kolaylaştırılır, kolaylar zorlaştırılır.
import sys, os, json, time
from multiprocessing import Pool
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import refine_new as RN

def run_set(keys, opt, R):
    RN.OPT.update(opt)
    with Pool(2) as p:
        N = p.map(RN.slot2, keys, chunksize=1)
    by = {r['key']: r for r in R}
    for n in N:
        if n is None: continue
        o = by[n['key']]
        err = lambda r: abs(r['res']['orta']['p'] - r['target']) + max(0, 0.7 - r['res']['gift']['p'])
        if err(n) < err(o): by[n['key']] = n
    return list(by.values())

if __name__ == '__main__':
    path = os.path.join(HERE, 'out_new', 'stats_new.json')
    R = json.load(open(path)); t0 = time.time()
    hard = [(r['world'], r['idx']) for r in R if r['res']['orta']['p'] < r['target'] - 0.12 or r['res']['gift']['p'] < 0.65]
    easy = [(r['world'], r['idx']) for r in R if r['res']['orta']['p'] > r['target'] + 0.12 and (r['world'], r['idx']) not in hard]
    print("zor:", len(hard), "kolay:", len(easy), flush=True)
    R = run_set(hard, dict(es=(2, 3, 4, 5), starts=(1, 2, 3, 4, 5, 6, 8), lo_min=8.0, ks=10), R)
    json.dump(R, open(path, 'w'))
    R = run_set(easy, dict(es=(-1, -2, -3), starts=(1,), lo_min=8.5, ks=8), R)
    json.dump(R, open(path, 'w'))
    print("bitti %.0f sn" % (time.time() - t0))
