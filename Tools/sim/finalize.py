import sys, os, json, os, numpy as np
from multiprocessing import Pool
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from simlib import run, SKILLS, levels

F = json.load(open('final.json'))
ORIG = {f"{l['world']}-{l['idx']}": l for l in levels('levels')}
PADDLE = {1: 30, 2: 28, 3: 27, 4: 24, 5: 24}   # dünya başına raket genişliği (ekranın %'si)
PAL = {(1, 1): (255, 223, 94), (2, 1): (255, 176, 0), (3, 0): (80, 91, 124), (4, 2): (160, 168, 188), (4, 3): (140, 149, 171),
       (4, 4): (120, 130, 154), (4, 5): (100, 111, 137), (5, 1): (255, 77, 77), (6, 0): (168, 85, 247), (7, 1): (45, 212, 191),
       (8, 0): (15, 118, 110), (9, 1): (52, 211, 153), (10, 2): (189, 231, 255)}

def meas(r, speed, start, tier, seeds=64, base=7000, wide=0):
    t = np.array(r['types'], np.uint8); h = np.array(r['hp'], np.uint8)
    lv = ORIG[r['key']]
    return [run(t, h, start, speed, PADDLE[lv['world']], lv['world'], base + s + 1, tier, wide=wide) for s in range(seeds)]

def summarize(rs):
    wins = [x for x in rs if x['win']]; loss = [x for x in rs if not x['win']]
    return dict(p=len(wins) / len(rs), tw=float(np.mean([x['time'] for x in wins])) if wins else None,
                tl=float(np.mean([x['time'] for x in loss])) if loss else 0.0,
                tout=sum(1 for x in rs if x['time'] >= 399) / len(rs),
                open=[x['ballsAtOpen'] for x in wins], bonus=[x['bonusGold'] for x in wins],
                three=[1 if x['bricksLeftAtOpen'] == 0 else 0 for x in wins], dia=[x['diamonds'] for x in wins],
                broken=float(np.mean([x['broken'] for x in rs])), peak=float(np.mean([x['peakBalls'] for x in rs])))

def work(i):
    r = F[i]
    speed = round(min(r['speed'], r['ramp'] + 1.0), 2)
    out = dict(key=r['key'], world=r['world'], idx=r['idx'], boss=r['boss'], target=r['target'], ramp=r['ramp'],
               speed=speed, start=r['start'], cand=r['cand'])
    for tier in SKILLS:
        out[tier] = summarize(meas(r, speed, r['start'], tier))
    out['gift'] = summarize(meas(r, speed, r['start'] + 3, 'orta', seeds=32, base=9000, wide=1))
    return out

if __name__ == '__main__':
    with Pool(2) as p:
        R = p.map(work, range(len(F)))
    json.dump(R, open('stats.json', 'w'))
    print("ok", len(R))
