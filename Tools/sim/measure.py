import sys, os, json, time, statistics as st
from multiprocessing import Pool
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from simlib import *

ROOT = sys.argv[1] if len(sys.argv) > 1 else 'levels'
SEEDS = int(sys.argv[2]) if len(sys.argv) > 2 else 12
OUT = sys.argv[3] if len(sys.argv) > 3 else 'measure.json'
OVR = json.load(open(sys.argv[4])) if len(sys.argv) > 4 else {}
L = levels(ROOT)

def job(args):
    i, sk = args
    lv = L[i]
    o = OVR.get(f"{lv['world']}-{lv['idx']}", {})
    start = o.get('start', lv['start']); speed = o.get('speed', lv['speed'])
    rs = [run(lv['types'], lv['hp'], start, speed, lv['paddle'], lv['world'], 1000 * i + s + 1, sk) for s in range(SEEDS)]
    return i, sk, rs

if __name__ == '__main__':
    t0 = time.time()
    tasks = [(i, sk) for i in range(len(L)) for sk in SKILLS]
    out = {}
    with Pool(2) as p:
        for i, sk, rs in p.imap_unordered(job, tasks, chunksize=4):
            lv = L[i]; key = f"{lv['world']}-{lv['idx']}"
            d = out.setdefault(key, dict(world=lv['world'], idx=lv['idx'], boss=lv['boss'], start=lv['start'], speed=lv['speed'], two=lv['two'],
                                          bricks=int(rs[0]['bricksTotal']), gold=int(rs[0]['goldTotal'])))
            wins = [r for r in rs if r['win']]
            d[sk] = dict(
                p=len(wins) / len(rs),
                timeout=sum(1 for r in rs if not r['win'] and r['time'] >= 399) / len(rs),
                t_win=st.mean(r['time'] for r in wins) if wins else None,
                t_all=st.mean(r['time'] for r in rs),
                open=sorted(r['ballsAtOpen'] for r in wins),
                three=sum(1 for r in wins if r['bricksLeftAtOpen'] == 0) / len(rs),
                dia=st.mean(r['diamonds'] for r in wins) if wins else 0,
                bonus=st.mean(r['bonusGold'] for r in wins) if wins else 0,
            )
    json.dump(out, open(OUT, 'w'))
    print("bitti %.0f sn" % (time.time() - t0))
