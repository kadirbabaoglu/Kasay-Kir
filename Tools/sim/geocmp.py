import sys, numpy as np
sys.path.insert(0,'.')
import simlib
from simlib import *
from tune import target_p
L=levels('../../Assets/_Project/Levels')
def geo_old(aspect=1080/2400, hud=0.145):
    mt=(60*0.25+2.2)/(1-hud-0.075); top=max(10/aspect,mt); return top*(1-hud), top*0.075
def geo_new(aspect=1080/2400, hud=0.145):
    mt=(60*0.25+1.8)/(1-hud-0.11); top=max(10/aspect,mt); return top*(1-hud), top*0.11
res={}
for name,g in (('old',geo_old),('new',geo_new)):
    simlib.geometry=g
    ps=[]
    for lv in L:
        w=sum(run(lv['types'],lv['hp'],lv['start'],lv['speed'],lv['paddle'],lv['world'],s+1,'orta')['win'] for s in range(32))
        ps.append(w/32)
    res[name]=np.array(ps)
print('gt/py old',geo_old(),'new',geo_new())
for w in range(5):
    sl=slice(w*30,w*30+30)
    tg=np.mean([target_p(w+1,i) for i in range(1,31)])
    print('W%d target %.2f old %.2f new %.2f'%(w+1,tg,res['old'][sl].mean(),res['new'][sl].mean()))
