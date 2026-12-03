# Zorluk simülatörü

Oyunun top/tuğla kurallarını (BallStepJob + GameController) C'de birebir taklit eden, ekransız bir simülatör.
Bir "bot" raket sürer; üç beceri seviyesi vardır (`simlib.SKILLS`):

| bot   | raket hızı | karar aralığı | nişan hatası | ileri bakış | kapsül ilgisi |
|-------|-----------:|--------------:|-------------:|------------:|--------------:|
| zayif | 9          | 0,26 sn       | 0,40         | 0,8 sn      | yok           |
| orta  | 14         | 0,16 sn       | 0,22         | 1,0 sn      | orta          |
| iyi   | 22         | 0,09 sn       | 0,10         | 1,3 sn      | yüksek        |

Hedef eğrisi ve ayar düğmeleri için `Docs/OyunTasarimBelgesi.md` → "Zorluk ve ilerleme modeli".

## Kullanım

```bash
cd Tools/sim
gcc -O3 -march=native -ffast-math -shared -fPIC -o kksim.so kksim.c -lm
python3 measure.py        # mevcut bölümleri ölçer (her bölüm × bot × tohum)
python3 tune2.py          # üret-ve-test: her bölüm için hedef kazanma olasılığına en yakın varyantı seçer
python3 finalize.py       # seçilen bölümleri 64 tohumla üç bot + hediye denemesiyle yeniden ölçer → stats.json
python3 analyze.py        # 2. yıldız eşiği, beklenen deneme/süre/altın tabloları → rows.json
python3 boosters.py       # hazırlık güçlerinin etkisi (Δp) → fiyatlar
python3 upgrades.py       # güç süresi yükseltmelerinin etkisi
python3 startballs.py     # başlangıç topu ve raket genişliği duyarlılığı
python3 econ.py           # gelir + yan gelir ile harcama zaman çizelgesi
```

`tune2.py`, `../levelgen.py` ve `../gen_worlds.py` dosyalarını kullanır. Çıktılar bu klasöre yazılır;
bölüm PNG'leri ve `levels.json` dosyaları elle `Assets/_Project/Levels/WorldNN/` içine kopyalanır.
