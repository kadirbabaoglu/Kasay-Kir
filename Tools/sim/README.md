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

## 6.–10. dünyalar

Yeni dünyalar (buz, hareketli sıra, tampon) için ayrı bir ayar zinciri vardır. Sırayla:

```bash
python3 tune_new.py       # ilk geçiş: her bölüm yeri için aday harita + başlangıç topu + hız → out_new/stats_new.json
python3 refine_new.py     # hedeften 0,12'den çok sapanlar ve hediyeli denemesi zayıflar için geniş arama
python3 rescue_new.py     # hâlâ sapanlar: zorlar daha çok kolaylaştırılır, kolaylar zorlaştırılır
python3 rescue2_new.py    # zaman aşımına düşen uzun bölümler: daha çok başlangıç topu, daha düşük hız
python3 fix10_new.py      # 10-1 ve 10-13 şablon değişikliğinden sonra yeniden ayar
python3 summary_new.py    # belgedeki özet tablo (deneme, süre, yıldız, P(45 yıldız))
python3 -c "import tune_new as T, json; T.write_out(json.load(open('out_new/stats_new.json')), [6,7,8,9,10])"
```

Her adım yalnız daha iyi sonucu yazar (hedeften sapma + hediyeli denemenin 0,7 altı). `write_out` PNG'leri ve
`levels.json`'u `out_new/WorldNN/` içine yazar; bunlar `Assets/_Project/Levels/WorldNN/` içine kopyalanır.
