# 10-1 ve 10-13 şablonları değişti (gökdelen 5 kule, sikke yığını): yalnız bu ikisi yeniden ayarlanır.
import sys, os, json
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import rescue_new as RS
if __name__ == '__main__':
    path = os.path.join(HERE, 'out_new', 'stats_new.json'); R = json.load(open(path))
    keys = [(10, 1), (10, 13)]
    for r in R:
        if (r['world'], r['idx']) in keys: r['res']['orta']['p'] = -5.0   # eski şablonun sonucu ne olursa olsun yenisi alınır
    R = RS.run_set(keys, dict(es=(0, 1, 2, 3), starts=(1, 2, 3, 4, 6), lo_min=8.0, lo_off=2.0, ks=8, tout_continue=True, tcap=240), R)
    json.dump(R, open(path, 'w')); print("bitti")
