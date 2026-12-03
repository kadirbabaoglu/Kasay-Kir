# Kasayı Kır - 2.-5. dünya bölümleri (her dünya 30 bölüm).
# Çalıştır: python3 Tools/gen_worlds.py <çıkış_klasörü>   (klasörde WorldNN alt klasörleri oluşur)
import json, os, random, sys
from PIL import Image
from levelgen import *

def L(fn, b, ent=(), tlen=0, start=1, boss=False, hard=None, exp=None, mul=None, door=None, dia=None, ent_door=False, keys=1):
    return dict(fn=fn, b=b, ent=list(ent), tlen=tlen, start=start, boss=boss, hard=hard, exp=exp, mul=mul,
                door=door, dia=dia, ent_door=ent_door, keys=keys)

# ---------------- 1. dünya: Banka kasası (gen_world01.py ile aynı şablonlar) ----------------
W1 = [
    L(lambda g, R, b: t_tunnel(g, R, b, b - 14, [19], (2, 14, 4, 12)), 38, [19], 6),
    L(lambda g, R, b: spiral(g, R, b, 15, 19, 2, 2), 40, [10], 5),
    L(lambda g, R, b: zigzag(g, R, b, 3, 2, (1, 14, 3, 12), False), 40, [], 0),
    L(lambda g, R, b: bank(g, R, b, 4, 4), 41, [30], 4),
    L(lambda g, R, b: t_tunnel(g, R, b, b - 16, [8, 30], (2, 15, 5, 10)), 42, [8, 30], 6),
    L(lambda g, R, b: rooms(g, R, b, 3, 3, 1), 42, [19], 4),
    L(lambda g, R, b: maze(g, R, b, 3, 4, 2), 42, [], 0),
    L(lambda g, R, b: coin_pile(g, R, b, 6, 3.2), 43, [5, 33], 5),
    L(lambda g, R, b: comb(g, R, b, 5, [8, 14, 11], 3), 43, [], 0),
    L(lambda g, R, b: spiral(g, R, b, 19, 19, 4, 3), 45, [19], 4, boss=True),
    L(lambda g, R, b: tunnels_reward(g, R, b, 6), 40, [], 0),
    L(lambda g, R, b: diagonals(g, R, b, 8, 6, (2, 12, 4, 16)), 43, [12, 26], 5),
    L(lambda g, R, b: zigzag(g, R, b, 5, 2, (0, 15, 3, 10), True), 44, [], 0, start=3),
    L(lambda g, R, b: (t_tunnel(g, R, b, b - 12, [19], (2, 4, 4, 32)), g.hline(16, 6, 33), g.rect(16, 16, 18, 21, '.')), 44, [19], 10),
    L(lambda g, R, b: rooms(g, R, b, 4, 3, 2), 44, [8], 4),
    L(lambda g, R, b: maze(g, R, b, 2, 4, 3), 45, [], 0),
    L(lambda g, R, b: spiral(g, R, b, 19, 19, 4, 2), 45, [32], 6, start=3),
    L(lambda g, R, b: bank(g, R, b, 5, 5), 44, [19], 3),
    L(lambda g, R, b: coin_pile(g, R, b, 8, 3.4), 45, [19], 8),
    L(lambda g, R, b: maze(g, R, b, 2, 4, 4), 46, [], 0, boss=True),
    L(lambda g, R, b: tunnels_reward(g, R, b, 8), 42, [], 0),
    L(lambda g, R, b: comb(g, R, b, 4, [10, 18, 14, 22], 4), 45, [], 0),
    L(lambda g, R, b: diagonals(g, R, b, 10, 7, (1, 8, 4, 24)), 45, [6, 32], 8),
    L(lambda g, R, b: zigzag(g, R, b, 6, 2, (0, 4, 3, 32), True), 46, [], 0, start=3),
    L(lambda g, R, b: rooms(g, R, b, 4, 4, 3), 46, [30], 5),
    L(lambda g, R, b: (t_tunnel(g, R, b, b - 10, [6, 19, 32], (1, 6, 4, 28)), g.hline(24, 3, 36), g.rect(24, 24, 12, 13, '.'), g.rect(24, 24, 26, 27, '.'), g.hline(12, 3, 36), g.rect(12, 12, 19, 20, '.')), 46, [19], 4),
    L(lambda g, R, b: maze(g, R, b, 2, 3, 3), 46, [], 0, start=3),
    L(lambda g, R, b: spiral(g, R, b, 20, 19, 5, 2), 47, [4], 6),
    L(lambda g, R, b: padlock(g, R, b), 46, [19], 10),
    L(lambda g, R, b: maze(g, R, b, 2, 5, 5), 48, [], 0, boss=True),
]

# ---------------- 2. dünya: Korsan sandığı (sert tuğla, elmas) ----------------
W2 = [
    L(lambda g, R, b: chest(g, R, b), 39, [19], 5, hard=(2, .10, 'depth'), dia=('sprinkle', .03)),
    L(lambda g, R, b: t_tunnel(g, R, b, b - 14, [19], (2, 13, 4, 14)), 39, [19], 6, hard=(2, .15, 'bands'), dia=('sprinkle', .03)),
    L(lambda g, R, b: waves(g, R, b, 3, 1.6, 3), 40, [], 0, hard=(2, .15, 'depth'), dia=('pockets', .04)),
    L(lambda g, R, b: anchor(g, R, b), 41, [8, 31], 5, hard=(2, .2, 'guard'), dia=('sprinkle', .03)),
    L(lambda g, R, b: spiral(g, R, b, 16, 19, 3, 2), 41, [10], 5, hard=(3, .15, 'rings'), dia=('sprinkle', .03)),
    L(lambda g, R, b: compass(g, R, b, 12), 41, [19], 5, hard=(3, .18, 'depth'), dia=('pockets', .04)),
    L(lambda g, R, b: rooms(g, R, b, 3, 3, 2), 42, [8, 30], 4, hard=(3, .2, 'checker'), dia=('sprinkle', .03)),
    L(lambda g, R, b: ship(g, R, b, 5), 42, [19], 6, hard=(3, .2, 'bands'), dia=('sprinkle', .03)),
    L(lambda g, R, b: zigzag(g, R, b, 4, 2, (1, 13, 3, 14), True), 42, [], 0, hard=(3, .22, 'clumps'), dia=('sprinkle', .03)),
    L(lambda g, R, b: (chest(g, R, b, True), g.hline(10, 2, 37), g.rect(10, 10, 4, 5, '.'), g.rect(10, 10, 34, 35, '.')), 44, [19], 6, boss=True, hard=(3, .3, 'guard'), dia=('sprinkle', .04)),
    L(lambda g, R, b: tunnels_reward(g, R, b, 6), 40, [], 0, dia=('reward', 150)),
    L(lambda g, R, b: xmark(g, R, b), 42, [12, 26], 5, hard=(3, .22, 'depth'), dia=('pockets', .04)),
    L(lambda g, R, b: coin_pile(g, R, b, 7, 3.2), 42, [5, 33], 5, hard=(3, .25, 'clumps'), dia=('sprinkle', .04)),
    L(lambda g, R, b: diagonals(g, R, b, 8, 6, (2, 12, 4, 16)), 43, [12, 26], 5, hard=(3, .25, 'bands'), dia=('sprinkle', .03)),
    L(lambda g, R, b: waves(g, R, b, 4, 2.0, 3), 43, [8, 31], 4, start=3, hard=(3, .28, 'depth'), dia=('pockets', .04)),
    L(lambda g, R, b: maze(g, R, b, 2, 4, 3), 43, [], 0, hard=(3, .25, 'checker'), dia=('sprinkle', .03)),
    L(lambda g, R, b: anchor(g, R, b), 44, [19], 7, hard=(3, .3, 'rings'), dia=('sprinkle', .03)),
    L(lambda g, R, b: comb(g, R, b, 5, [9, 15, 12], 3), 43, [], 0, hard=(3, .28, 'depth'), dia=('sprinkle', .03)),
    L(lambda g, R, b: ship(g, R, b, 6), 44, [6, 33], 6, hard=(3, .3, 'clumps'), dia=('pockets', .04)),
    L(lambda g, R, b: spiral(g, R, b, 19, 19, 4, 3), 45, [19], 4, boss=True, hard=(3, .35, 'rings'), dia=('sprinkle', .04)),
    L(lambda g, R, b: chest(g, R, b), 40, [8, 31], 4, dia=('reward', 150)),
    L(lambda g, R, b: rooms(g, R, b, 4, 3, 2), 44, [30], 4, hard=(3, .3, 'guard'), dia=('sprinkle', .03)),
    L(lambda g, R, b: compass(g, R, b, 14), 45, [8, 31], 6, hard=(3, .32, 'rings'), dia=('pockets', .04)),
    L(lambda g, R, b: zigzag(g, R, b, 5, 2, (0, 14, 3, 12), True), 45, [], 0, start=3, hard=(3, .32, 'bands'), dia=('sprinkle', .03)),
    L(lambda g, R, b: t_tunnel(g, R, b, b - 11, [6, 19, 32], (1, 6, 4, 28)), 45, [19], 4, hard=(3, .35, 'depth'), dia=('sprinkle', .03)),
    L(lambda g, R, b: maze(g, R, b, 2, 3, 3), 45, [], 0, hard=(3, .3, 'clumps'), dia=('pockets', .04)),
    L(lambda g, R, b: xmark(g, R, b), 45, [19], 8, hard=(3, .35, 'guard'), dia=('sprinkle', .03)),
    L(lambda g, R, b: spiral(g, R, b, 20, 19, 5, 2), 46, [4], 6, hard=(3, .35, 'rings'), dia=('sprinkle', .03)),
    L(lambda g, R, b: (waves(g, R, b, 5, 1.8, 2), g.box(4, 9, 14, 25), g.rect(5, 8, 15, 24, 'g'), g.rect(9, 9, 19, 20, '.')), 46, [12, 26], 6, hard=(3, .38, 'depth'), dia=('sprinkle', .03)),
    L(lambda g, R, b: maze(g, R, b, 2, 4, 5), 47, [], 0, boss=True, hard=(3, .4, 'guard'), dia=('pockets', .05)),
]

# ---------------- 3. dünya: Firavun mezarı (patlayan tuğla) ----------------
W3 = [
    L(lambda g, R, b: pyramid(g, R, b, 2), 40, [19], 5, hard=(3, .15, 'depth'), exp=('scatter', 10), dia=('sprinkle', .02)),
    L(lambda g, R, b: ankh(g, R, b), 41, [19], 6, hard=(3, .18, 'bands'), exp=('scatter', 14), dia=('sprinkle', .02)),
    L(lambda g, R, b: eye(g, R, b), 41, [8, 31], 5, hard=(3, .2, 'rings'), exp=('chains', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: temple(g, R, b, 5), 42, [19], 4, hard=(3, .2, 'depth'), exp=('grid', 6), dia=('sprinkle', .02)),
    L(lambda g, R, b: scarab(g, R, b), 42, [10, 29], 5, hard=(3, .22, 'clumps'), exp=('chains', 5), dia=('pockets', .03)),
    L(lambda g, R, b: sarcophagus(g, R, b, 3), 42, [19], 5, hard=(3, .25, 'guard'), exp=('ring', 8), dia=('sprinkle', .02)),
    L(lambda g, R, b: maze(g, R, b, 3, 4, 2), 42, [], 0, hard=(3, .22, 'checker'), exp=('scatter', 20), dia=('sprinkle', .02)),
    L(lambda g, R, b: eye(g, R, b), 43, [12, 26], 5, hard=(4, .25, 'depth'), exp=('chains', 6), dia=('sprinkle', .02)),
    L(lambda g, R, b: zigzag(g, R, b, 4, 2, (1, 13, 3, 14), True), 43, [], 0, hard=(4, .25, 'bands'), exp=('grid', 5), dia=('sprinkle', .02)),
    L(lambda g, R, b: (temple(g, R, b, 5), g.box(26, 32, 12, 27), g.rect(27, 31, 13, 26, 'g'), g.rect(32, 32, 19, 20, '.')), 45, [19], 4, boss=True, hard=(4, .3, 'rings'), exp=('chains', 8), dia=('sprinkle', .02)),
    L(lambda g, R, b: tunnels_reward(g, R, b, 7), 41, [], 0, exp=('scatter', 12), dia=('reward', 150)),
    L(lambda g, R, b: ankh(g, R, b), 43, [8, 31], 6, hard=(4, .28, 'guard'), exp=('ring', 10), dia=('sprinkle', .02)),
    L(lambda g, R, b: eye(g, R, b), 43, [19], 7, hard=(4, .28, 'clumps'), exp=('scatter', 18), dia=('pockets', .03)),
    L(lambda g, R, b: temple(g, R, b, 6), 44, [12, 26], 4, hard=(4, .3, 'bands'), exp=('chains', 6), dia=('sprinkle', .02)),
    L(lambda g, R, b: rooms(g, R, b, 3, 4, 2), 43, [19], 5, start=3, hard=(4, .3, 'checker'), exp=('scatter', 16), dia=('sprinkle', .02)),
    L(lambda g, R, b: scarab(g, R, b), 44, [19], 6, hard=(4, .3, 'depth'), exp=('grid', 5), dia=('sprinkle', .02)),
    L(lambda g, R, b: sarcophagus(g, R, b, 4), 44, [8, 31], 5, hard=(4, .32, 'rings'), exp=('chains', 7), dia=('pockets', .03)),
    L(lambda g, R, b: diagonals(g, R, b, 9, 6, (1, 10, 4, 20)), 44, [12, 26], 5, hard=(4, .3, 'clumps'), exp=('scatter', 18), dia=('sprinkle', .02)),
    L(lambda g, R, b: coin_pile(g, R, b, 7, 3.3), 44, [5, 33], 6, hard=(4, .32, 'bands'), exp=('ring', 10), dia=('sprinkle', .02)),
    L(lambda g, R, b: (temple(g, R, b, 6), g.box(27, 33, 12, 27), g.rect(28, 32, 13, 26, 'g'), g.rect(33, 33, 19, 20, '.')), 46, [19], 4, boss=True, hard=(4, .35, 'guard'), exp=('chains', 8), dia=('sprinkle', .02)),
    L(lambda g, R, b: pyramid(g, R, b, 2), 41, [19], 4, exp=('scatter', 14), dia=('reward', 150)),
    L(lambda g, R, b: maze(g, R, b, 2, 4, 3), 45, [], 0, hard=(4, .32, 'depth'), exp=('grid', 6), dia=('sprinkle', .02)),
    L(lambda g, R, b: eye(g, R, b), 45, [8, 31], 8, hard=(4, .35, 'rings'), exp=('chains', 8), dia=('sprinkle', .02)),
    L(lambda g, R, b: zigzag(g, R, b, 5, 2, (0, 14, 3, 12), True), 45, [], 0, start=3, hard=(4, .35, 'clumps'), exp=('scatter', 20), dia=('pockets', .03)),
    L(lambda g, R, b: ankh(g, R, b), 45, [19], 8, hard=(4, .38, 'bands'), exp=('grid', 5), dia=('sprinkle', .02)),
    L(lambda g, R, b: sarcophagus(g, R, b, 4), 46, [19], 6, hard=(4, .38, 'guard'), exp=('chains', 9), dia=('sprinkle', .02)),
    L(lambda g, R, b: spiral(g, R, b, 20, 19, 5, 2), 46, [32], 6, hard=(4, .38, 'rings'), exp=('ring', 12), dia=('sprinkle', .02)),
    L(lambda g, R, b: scarab(g, R, b), 45, [19], 4, hard=(4, .35, 'checker'), exp=('scatter', 22), dia=('sprinkle', .02)),
    L(lambda g, R, b: pyramid(g, R, b, 2), 46, [12, 26], 5, hard=(4, .4, 'depth'), exp=('chains', 9), dia=('pockets', .03)),
    L(lambda g, R, b: maze(g, R, b, 2, 4, 5), 48, [], 0, boss=True, hard=(4, .42, 'guard'), exp=('grid', 5), dia=('sprinkle', .02)),
]

# ---------------- 4. dünya: Ejderha ini (çoğaltan tuğla) ----------------
W4 = [
    L(lambda g, R, b: lair(g, R, b), 41, [19], 5, hard=(3, .2, 'depth'), mul=('tunnel', 1), dia=('sprinkle', .02)),
    L(lambda g, R, b: eggs(g, R, b, 5, 3), 41, [8, 31], 5, hard=(3, .22, 'clumps'), mul=('row', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: cave(g, R, b, .42, 5, 40), 42, [12, 26], 5, hard=(3, .2, 'depth'), mul=('tunnel', 2), dia=('pockets', .03)),
    L(lambda g, R, b: claws(g, R, b, 5), 42, [], 0, hard=(4, .22, 'bands'), mul=('row', 5), exp=('scatter', 8)),
    L(lambda g, R, b: jaws(g, R, b, 6), 42, [19], 5, hard=(4, .25, 'guard'), mul=('tunnel', 1), exp=('chains', 3), dia=('sprinkle', .02)),
    L(lambda g, R, b: scales(g, R, b, 5), 42, [8, 31], 5, hard=(4, .25, 'checker'), mul=('row', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: spiral(g, R, b, 17, 19, 3, 2), 43, [10], 5, hard=(4, .25, 'rings'), mul=('tunnel', 1), dia=('sprinkle', .02)),
    L(lambda g, R, b: cave(g, R, b, .45, 5, 50), 43, [19], 6, hard=(4, .28, 'clumps'), mul=('row', 5), exp=('scatter', 10), dia=('pockets', .03)),
    L(lambda g, R, b: eggs(g, R, b, 6, 3), 43, [19], 5, hard=(4, .28, 'depth'), mul=('tunnel', 1), dia=('sprinkle', .02)),
    L(lambda g, R, b: (lair(g, R, b), g.hline(8, 2, 37), g.rect(8, 8, 9, 10, '.'), g.rect(8, 8, 29, 30, '.')), 45, [8, 31], 5, boss=True, hard=(4, .32, 'guard'), mul=('tunnel', 2), exp=('chains', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: tunnels_reward(g, R, b, 7), 41, [], 0, mul=('row', 6), dia=('reward', 150)),
    L(lambda g, R, b: jaws(g, R, b, 5), 43, [8, 31], 5, hard=(4, .3, 'bands'), mul=('row', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: claws(g, R, b, 5), 44, [], 0, start=3, hard=(4, .3, 'depth'), mul=('inside', 6), exp=('scatter', 8)),
    L(lambda g, R, b: maze(g, R, b, 3, 4, 3), 44, [], 0, hard=(4, .3, 'checker'), mul=('row', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: scales(g, R, b, 6), 44, [19], 6, hard=(4, .32, 'clumps'), mul=('tunnel', 1), dia=('pockets', .03)),
    L(lambda g, R, b: cave(g, R, b, .44, 6, 50), 44, [8, 31], 6, hard=(4, .32, 'rings'), mul=('tunnel', 2), dia=('sprinkle', .02)),
    L(lambda g, R, b: eggs(g, R, b, 7, 4), 44, [12, 26], 5, hard=(5, .32, 'depth'), mul=('row', 5), exp=('chains', 3), dia=('sprinkle', .02)),
    L(lambda g, R, b: zigzag(g, R, b, 5, 2, (0, 14, 3, 12), True), 45, [], 0, hard=(5, .32, 'bands'), mul=('inside', 6), dia=('sprinkle', .02)),
    L(lambda g, R, b: lair(g, R, b), 45, [19], 7, hard=(5, .35, 'guard'), mul=('tunnel', 1), exp=('scatter', 10), dia=('pockets', .03)),
    L(lambda g, R, b: (cave(g, R, b, .43, 6, 60)), 46, [6, 19, 33], 5, boss=True, hard=(5, .38, 'depth'), mul=('tunnel', 3), exp=('chains', 5), dia=('sprinkle', .02)),
    L(lambda g, R, b: eggs(g, R, b, 6, 6), 41, [19], 4, mul=('row', 6), dia=('reward', 150)),
    L(lambda g, R, b: jaws(g, R, b, 7), 45, [19], 6, hard=(5, .35, 'rings'), mul=('row', 5), dia=('sprinkle', .02)),
    L(lambda g, R, b: claws(g, R, b, 5), 45, [], 0, hard=(5, .35, 'clumps'), mul=('inside', 7), exp=('scatter', 10)),
    L(lambda g, R, b: rooms(g, R, b, 4, 3, 3), 45, [8, 30], 4, hard=(5, .35, 'checker'), mul=('tunnel', 2), dia=('sprinkle', .02)),
    L(lambda g, R, b: scales(g, R, b, 6), 46, [8, 31], 6, start=3, hard=(5, .38, 'depth'), mul=('row', 5), dia=('pockets', .03)),
    L(lambda g, R, b: cave(g, R, b, .43, 6, 50), 46, [19], 7, hard=(5, .38, 'bands'), mul=('tunnel', 1), exp=('chains', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: spiral(g, R, b, 20, 19, 5, 2), 46, [4], 6, hard=(5, .4, 'rings'), mul=('tunnel', 1), dia=('sprinkle', .02)),
    L(lambda g, R, b: eggs(g, R, b, 7, 5), 46, [19], 6, hard=(5, .4, 'guard'), mul=('row', 5), exp=('scatter', 12), dia=('sprinkle', .02)),
    L(lambda g, R, b: maze(g, R, b, 2, 3, 4), 46, [], 0, hard=(5, .4, 'clumps'), mul=('row', 5), dia=('pockets', .03)),
    L(lambda g, R, b: (lair(g, R, b), g.hline(6, 1, 38), g.rect(6, 6, 19, 20, '.')), 48, [6, 19, 33], 6, boss=True, hard=(5, .42, 'guard'), mul=('tunnel', 3), exp=('chains', 6), dia=('sprinkle', .02)),
]

# ---------------- 5. dünya: Ninja dojosu (anahtar ve kilitli kapı) ----------------
W5 = [
    L(lambda g, R, b: pagoda(g, R, b, 3), 41, [19], 5, hard=(3, .2, 'depth'), door='keys', dia=('sprinkle', .02)),
    L(lambda g, R, b: shuriken(g, R, b), 41, [8, 31], 5, hard=(3, .22, 'rings'), door='keys', dia=('sprinkle', .02)),
    L(lambda g, R, b: bamboo(g, R, b, 5), 42, [], 0, hard=(4, .22, 'bands'), door='vault', dia=('pockets', .03)),
    L(lambda g, R, b: torii(g, R, b), 42, [19], 5, hard=(4, .25, 'depth'), door='keys', dia=('sprinkle', .02)),
    L(lambda g, R, b: rooms(g, R, b, 3, 3, 2, 'd'), 42, [8, 30], 4, hard=(4, .25, 'checker'), door='keys', dia=('sprinkle', .02)),
    L(lambda g, R, b: katana(g, R, b), 42, [8, 26], 5, hard=(4, .25, 'clumps'), door='vault', exp=('scatter', 8), dia=('sprinkle', .02)),
    L(lambda g, R, b: t_tunnel(g, R, b, b - 14, [8, 30], (2, 14, 5, 12)), 43, [8, 30], 6, hard=(4, .28, 'bands'), door='keys', ent_door=True, dia=('sprinkle', .02)),
    L(lambda g, R, b: pagoda(g, R, b, 4), 43, [19], 5, hard=(4, .28, 'guard'), door='keys', mul=('tunnel', 1), dia=('sprinkle', .02)),
    L(lambda g, R, b: maze(g, R, b, 3, 4, 3), 43, [], 0, hard=(4, .28, 'depth'), door='vault', dia=('pockets', .03)),
    L(lambda g, R, b: pagoda(g, R, b, 4), 45, [8, 31], 5, boss=True, hard=(5, .32, 'rings'), door='keys', keys=2, exp=('chains', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: tunnels_reward(g, R, b, 6), 41, [], 0, dia=('reward', 150)),
    L(lambda g, R, b: shuriken(g, R, b), 44, [19], 6, hard=(5, .3, 'guard'), door='keys', mul=('row', 3), dia=('sprinkle', .02)),
    L(lambda g, R, b: bamboo(g, R, b, 6), 44, [], 0, start=3, hard=(5, .3, 'depth'), door='vault', exp=('scatter', 10), dia=('sprinkle', .02)),
    L(lambda g, R, b: torii(g, R, b), 44, [8, 31], 6, hard=(5, .3, 'bands'), door='keys', ent_door=True, dia=('pockets', .03)),
    L(lambda g, R, b: rooms(g, R, b, 4, 3, 3, 'd'), 44, [19], 4, hard=(5, .32, 'checker'), door='keys', keys=2, dia=('sprinkle', .02)),
    L(lambda g, R, b: katana(g, R, b), 44, [19], 7, hard=(5, .32, 'rings'), door='vault', mul=('tunnel', 1), dia=('sprinkle', .02)),
    L(lambda g, R, b: spiral(g, R, b, 18, 19, 4, 2), 44, [32], 6, hard=(5, .32, 'clumps'), door='vault', dia=('sprinkle', .02)),
    L(lambda g, R, b: zigzag(g, R, b, 5, 2, (0, 14, 3, 12), True), 45, [], 0, hard=(5, .35, 'bands'), door='vault', exp=('chains', 4), dia=('sprinkle', .02)),
    L(lambda g, R, b: torii(g, R, b), 45, [12, 26], 5, hard=(5, .35, 'depth'), door='keys', dia=('pockets', .03)),
    L(lambda g, R, b: (shuriken(g, R, b), g.hline(36, 1, 38), g.rect(36, 36, 3, 4, 'd'), g.rect(36, 36, 18, 21, '.')), 46, [19], 6, boss=True, hard=(5, .38, 'guard'), door='keys', keys=2, mul=('tunnel', 1), exp=('chains', 5), dia=('sprinkle', .02)),
    L(lambda g, R, b: bamboo(g, R, b, 5), 41, [], 0, dia=('reward', 150)),
    L(lambda g, R, b: maze(g, R, b, 2, 4, 4), 45, [], 0, hard=(5, .35, 'checker'), door='vault', mul=('row', 3), dia=('sprinkle', .02)),
    L(lambda g, R, b: torii(g, R, b), 45, [19], 8, hard=(5, .38, 'rings'), door='keys', exp=('scatter', 12), dia=('sprinkle', .02)),
    L(lambda g, R, b: rooms(g, R, b, 4, 4, 3, 'd'), 45, [8, 30], 4, start=3, hard=(5, .38, 'clumps'), door='keys', keys=2, dia=('pockets', .03)),
    L(lambda g, R, b: katana(g, R, b), 46, [8, 26], 6, hard=(5, .38, 'bands'), door='vault', exp=('chains', 5), dia=('sprinkle', .02)),
    L(lambda g, R, b: pagoda(g, R, b, 5), 46, [19], 7, hard=(5, .4, 'guard'), door='keys', ent_door=True, mul=('tunnel', 1), dia=('sprinkle', .02)),
    L(lambda g, R, b: spiral(g, R, b, 20, 19, 5, 2), 46, [4], 6, hard=(5, .4, 'rings'), door='vault', dia=('sprinkle', .02)),
    L(lambda g, R, b: shuriken(g, R, b), 46, [8, 31], 7, hard=(5, .4, 'depth'), door='keys', ent_door=True, exp=('scatter', 12), dia=('sprinkle', .02)),
    L(lambda g, R, b: bamboo(g, R, b, 6), 46, [], 0, hard=(5, .42, 'clumps'), door='vault', mul=('row', 3), dia=('pockets', .03)),
    L(lambda g, R, b: (maze(g, R, b, 2, 4, 5)), 48, [], 0, boss=True, hard=(5, .45, 'guard'), door='vault', keys=2, mul=('row', 4), exp=('chains', 5), dia=('sprinkle', .02)),
]

WORLDS = {
    1: dict(name="Banka kasası", paddle=30, speed=(9.0, 10.5), bricks=(0, 9999), hits=(99999, 99999), levels=W1),
    2: dict(name="Korsan sandığı", paddle=29, speed=(9.3, 10.8), bricks=(1300, 1750), hits=(1750, 1950), levels=W2),
    3: dict(name="Firavun mezarı", paddle=28, speed=(9.6, 11.1), bricks=(1350, 1800), hits=(1850, 2050), levels=W3),
    4: dict(name="Ejderha ini", paddle=27, speed=(9.9, 11.4), bricks=(1350, 1850), hits=(1950, 2150), levels=W4),
    5: dict(name="Ninja dojosu", paddle=26, speed=(10.2, 11.7), bricks=(1400, 1900), hits=(2050, 2250), levels=W5),
}


def build_once(spec, seed, b, cap):
    R = random.Random(seed)
    g = G()
    g.frame_b = b
    spec['fn'](g, R, b)
    g.frame_b = None
    if spec['ent']: frame(g, b, spec['ent'], spec['tlen'], 'd' if spec['ent_door'] else '.')
    fix_unreachable(g)
    if spec['door']: keys_doors(g, R, spec['door'], b, spec['keys'])
    fix_unreachable(g)
    if spec['hard']: harden(g, R, *spec['hard'])
    if spec['exp']: explosives(g, R, *spec['exp'])
    if spec['dia']: diamonds(g, R, *spec['dia'])
    if spec['mul']: multipliers(g, R, spec['mul'][0], spec['mul'][1], b)
    left = fix_unreachable(g)
    cap_hits(g, R, cap)
    return g, left


def build(spec, seed, lo, hi, cap):
    b = spec['b']
    for _ in range(6):
        g, left = build_once(spec, seed, b, cap)
        n = g.count(BREAKABLE)
        if n < lo and b < 48: b += 1; continue
        if n > hi and b > 37: b -= 1; continue
        break
    return g, left, b


def main(out_root):
    report = []
    for wn, W in WORLDS.items():
        if wn == 1: continue
        out = os.path.join(out_root, f"World{wn:02d}"); os.makedirs(out, exist_ok=True)
        meta = []
        lo, hi = W['speed']
        for i, spec in enumerate(W['levels'], 1):
            blo, bhi = W['bricks']
            cap = int(W['hits'][0] + (W['hits'][1] - W['hits'][0]) * (i - 1) / 29) + (150 if spec['boss'] else 0)
            g, left, used_b = build(spec, wn * 1000 + i, blo, bhi, cap)
            img = Image.new('RGBA', (COLS, ROWS), (0, 0, 0, 0)); px = img.load()
            for r in range(ROWS):
                for c in range(COLS):
                    if g.a[r][c] in PAL: px[c, r] = PAL[g.a[r][c]]
            fname = f"Bolum_{wn:02d}_{i:02d}.png"; img.save(os.path.join(out, fname))
            bricks = g.count(BREAKABLE); hits = sum(HITS[x] for row in g.a for x in row if x in HITS)
            d = (i - 1) / 29
            ratio = 0.3 * (1.3 if spec['mul'] else 1.0)
            two = max(5, int(round(bricks / 3 * ratio / 5)) * 5)
            meta.append({"file": fname, "startBalls": spec['start'], "twoStarBalls": two,
                         "speed": round(lo + (hi - lo) * d + (0.3 if spec['boss'] else 0), 2), "boss": spec['boss']})
            report.append((wn, i, bricks, hits, g.count('g'), g.count('2345'), g.count('e'), g.count('m'),
                           g.count('k'), g.count('d'), g.count('j'), left, spec['boss']))
        json.dump({"name": W['name'], "paddle": W['paddle'], "levels": meta},
                  open(os.path.join(out, "levels.json"), "w"), ensure_ascii=False, indent=1)
    print("dünya bölüm tuğla vuruş altın sert patla çoğal anahtar kapı elmas ulaşılamayan")
    for r in report:
        print(f"{r[0]}-{r[1]:02d}  {r[2]:5d} {r[3]:5d} {r[4]:4d} {r[5]:4d} {r[6]:4d} {r[7]:3d} {r[8]:3d} {r[9]:3d} {r[10]:4d}  {r[11]}{'  PATRON' if r[12] else ''}")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "out_levels"))
