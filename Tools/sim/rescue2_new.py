# rescue_new.py sonrası hâlâ çok zor kalanlar: uzun süren (zaman aşımına düşen) bölümlerde daha çok başlangıç topu
# ve daha düşük hız da denenir.
import sys, os, json, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import rescue_new as RS
if __name__ == '__main__':
    path = os.path.join(HERE, 'out_new', 'stats_new.json')
    R = json.load(open(path)); t0 = time.time()
    hard = [(r['world'], r['idx']) for r in R if r['res']['orta']['p'] < r['target'] - 0.12 or r['res']['gift']['p'] < 0.65]
    print("zor:", len(hard), hard, flush=True)
    R = RS.run_set(hard, dict(es=(0, 1, 2, 3, 4), starts=(1, 2, 3, 4, 6, 8, 10), lo_min=8.0, lo_off=2.6, ks=8,
                              tout_continue=True, tcap=300), R)
    json.dump(R, open(path, 'w'))
    print("bitti %.0f sn" % (time.time() - t0))
