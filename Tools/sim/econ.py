# Ekonomi modeli: ölçülen bölüm geliri + yan gelir (günlük, görev, başarım) ile harcama kalemlerinin zaman çizelgesi.
import json, numpy as np
rows = json.load(open('rows.json')); rows.sort(key=lambda x: (x['w'], x['i']))
UPG = [300, 550, 850, 1150, 1500]            # güç başına seviye fiyatı
PADDLE = [2200, 3400, 5000, 6800, 9500]
BALL = [1800, 2800, 4000, 5500, 7500]
FX = [4500, 6500, 9500, 13500]
DAILY = [100, 150, 200, 250, 300, 400, 800]
TASK_DAY = 3 * 220                           # günde 3 görev ortalaması
MIN_PER_DAY = 20                             # varsayım: günde 20 dk oynayan orta oyuncu
ACH = {('w', 1): 600, ('w', 3): 1200, ('w', 5): 2000, ('win', 1): 100, ('win', 25): 400, ('win', 100): 1200,
       ('boss', 5): 500, ('boss', 15): 1500, ('lvl', 15): 300, ('lvl', 120): 1500, ('lvl', 95): 500, ('lvl', 50): 500,
       ('three', 1): 200, ('three', 10): 800, ('day', 7): 400}
cos = sorted(PADDLE + BALL + FX)
print('kalem toplamları: güç', 4 * sum(UPG), ' görünüm', sum(cos), ' hepsi', 4 * sum(UPG) + sum(cos))
gold = 0.0; minutes = 0.0; day_done = 0; upg = [0] * 4; owned = []; three = 0.0; boss = 0
log = {}; side = 0.0; lvl_income = 0.0
for n, x in enumerate(rows, 1):
    minutes += x['T'] / 60
    g = x['gold_med']; gold += g; lvl_income += g
    three += x['p3']; boss += x['boss']
    # yan gelir
    days = int(minutes // MIN_PER_DAY) + 1
    while day_done < days:
        r = DAILY[day_done % 7] + TASK_DAY; gold += r; side += r; day_done += 1
        if day_done == 7: gold += ACH[('day', 7)]; side += ACH[('day', 7)]
    for (k, v), a in ACH.items():
        hit = (k == 'win' and n == v) or (k == 'boss' and x['boss'] and boss == v) or (k == 'lvl' and n == v) or \
              (k == 'three' and three >= v and ('t', v) not in log) or (k == 'w' and x['i'] == 30 and x['w'] == v)
        if hit:
            gold += a; side += a
            if k == 'three': log[('t', v)] = 1
    # harcama: önce yükseltme (dünya tavanı), sonra en ucuz görünüm
    cap = min(5, x['w']) if x['w'] >= 2 else 0
    bought = True
    while bought:
        bought = False
        for k in range(4):
            if upg[k] < cap and gold >= UPG[upg[k]]:
                gold -= UPG[upg[k]]; upg[k] += 1; bought = True
        if not bought and cos and gold >= cos[0] and min(upg) >= cap:
            price = cos.pop(0); gold -= price; owned.append((price, f"{x['w']}-{x['i']}")); bought = True
    if x['i'] == 30:
        print(f"Dünya {x['w']} sonu: {minutes:4.0f} dk, {day_done:2d} gün, bölüm geliri {lvl_income:7.0f}, yan gelir {side:6.0f}, "
              f"yükseltme {upg}, görünüm {len(owned)}/14, cepte {gold:6.0f}")
print('görünüm alımları:', owned)
