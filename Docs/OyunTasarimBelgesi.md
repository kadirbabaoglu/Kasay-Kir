# Ball Heist: Oyun Tasarım Belgesi

Dec 3, 2026 · @kadir

## Özet ve kararlar

Ball Heist (Türkçe mağazada "Ball Heist: Kasayı Kır"), tuğlalardan yapılmış kasaları toplarla kırdığın, dikey ekranlı ve internetsiz bir 2D tuğla kırma oyunu. Her üçüncü kırılan tuğla yeni bir top doğurur, ekran saniyeler içinde yüzlerce topla dolar. Amaç kasanın altın tuğlalarını kırıp hazineye ulaşmak.

| Konu | Karar |
| --- | --- |
| Tür | 2D tuğla kırma, "top çoğalan" türü; bölüm başına 1–3 dakika |
| Platform | Önce Android, sonra iOS; dikey ekran |
| Motor | Unity 6.6 (6000.6.12f1), 2D, URP, C#; 6.7 LTS çıkınca ona geçilir |
| Oyuncu | Tek kişilik, internetsiz |
| Bölüm | 10 dünya × 30 bölüm = 300 bölüm (4 Aralık 2026'da 6.–10. dünyalar da ilk sürüme alındı) |
| Gelir | Reklam (LevelPlay): isteğe bağlı ödüllü reklam ve seyrek ara reklam |
| Akıcılık hedefi | En ucuz telefonda, ekranda 1.000 top varken bile sabit 60 kare/saniye |
| Boyut hedefi | APK en çok 50 MB; açılış en çok 3 saniye |
| Dil | Türkçe ve İngilizce |
| Yaş | Herkes (şiddet yok) |
| Ad | "Ball Heist". Mağaza başlığı Türkçede "Ball Heist: Kasayı Kır", İngilizcede "Ball Heist: Brick Breaker"; Android paketi `com.kadir.ballheist`. Proje klasörü ve koddaki ad `KasayiKir` olarak kalır. Yayın adımında Play Console'da son kontrol |

## Oyunun özü

Örnek video bir "izlemesi keyifli simülasyon": tek top, sarı tuğlalardan bir kasa, gri duvarlardan bir huni ve altta bir raket. Ekranda tek kural yazıyor: "her 3. tuğla = +1 top, ekrandan çıkan top gider". Üstte TOP 1, KAYIP 0, TUĞLA 2309 sayaçları duruyor.

Neden keyifli:

- **Zincirleme büyüme:** Tek topla başlıyorsun, birkaç saniyede yüzlerce top oluyor. Sayaç hızla büyüyor.
- **Ses ve görüntü tatmini:** Her kırılan tuğla küçük bir "tık" ve renk patlaması. Binlercesi peş peşe olunca ASMR gibi.
- **Gerilim:** Toplar aşağı kaçıp kayboluyor. "Kasayı açmaya yetecek mi?" sorusu oyuncuyu ekrana bağlıyor.
- **Görünür ilerleme:** Tuğla sayısı geriye sayıyor, kasa gözünün önünde eriyor.

Videoda oyuncu yok, her şey kendiliğinden oluyor. Bizim oyunda oyuncu raketi yönetiyor. Topları yakalayıp huniye ve kasaya yönlendiriyor, ne zaman ne kadar risk alacağına kendisi karar veriyor. İzleme keyfi aynı kalıyor, üstüne beceri ekleniyor.

**Oyun döngüsü:**

1. Haritadan bölümü seç; istersen hazırlık gücü al (+5 top, kalkan).
2. Nişan alıp ilk topu fırlat.
3. Tuğla kır, top çoğalt, toplar aşağı kaçmasın diye raketle karşıla.
4. Kasanın altın tuğlaları bitince kasa açılır; kalan her top altına dönüşür.
5. Yıldızları ve altınları al, mağazadan görünüm ya da güç al, sonraki bölüme geç.

## Oynanış kuralları ve kontroller

Ekranın üstünde tuğlalar ve duvarlar, en altta raket var; oyuncu yalnız raketi yönetir ve ilk atışın yönünü seçer.

| Kural | Ayrıntı |
| --- | --- |
| Kontrol | Parmak ekranın herhangi bir yerinde sağa sola kaydırılır; raket parmakla aynı miktarda kayar (zıplamaz) |
| İlk atış | Parmağı basılı tutup nişan çizgisiyle yön seçilir; bırakınca top raketten fırlar |
| Top hareketi | Sabit hızda düz gider, yerçekimi yok; duvardan ve tuğladan aynı açıyla seker |
| Raketten sekme | Topun raketin neresine çarptığına göre açı değişir: kenara yakın vuruş daha yatık gider |
| Toplar birbirine çarpmaz | Yüzlerce top üst üste geçebilir; hem kural sade kalır hem telefon zorlanmaz |
| +1 top | Her 3. kırılan tuğla, kırıldığı yerden yukarı doğru yeni bir top çıkarır |
| Kayıp | Raketin altından ekran dışına çıkan top kaybolur |
| Kazanma | Kasanın bütün altın tuğlaları kırılınca kasa açılır, bölüm kazanılır |
| Kaybetme | Ekranda top kalmazsa bölüm biter |
| Devam | Kaybedince bir kez reklam izleyip raketin üstünde 10 topla devam edilebilir |
| Kalan toplar | Kasa açılınca ekrandaki her top 1 altına dönüşüp sayaca uçar |
| Takılma önleyici | 10 saniye hiç tuğla kırılmazsa toplar yavaşça hızlanır ve duvar sekmeleri ±9° rastgele sapar; 20 saniyede sapma ±23° olur. Böylece top çelik yapılar arasında ya da raketle tavan arasında hep aynı yolu dönemez (simülatörde zaman aşımına düşen denemeler %2,2'den %0,3'e indi, zorluk değişmedi). Yatay sekip duran top da olmaz |
| Üst sınır | Ekranda en çok 1.500 top; sınırın üstündeki +1 toplar altın olarak sayılır |

Üst barda üç sayaç durur: **TOP** (ekrandaki), **KAYIP** ve **KALAN TUĞLA**. Altında kasanın kalan altın tuğlalarını gösteren bir ilerleme çubuğu vardır.

Top hızı bölüme göre saniyede 8–13 birimdir; raket genişliği ekranın %30'undan başlayıp ileriki dünyalarda %22'ye iner.

## Tuğla türleri, özel tuğlalar ve güçlendirmeler

Her dünya bir yeni tuğla türü getirir; ilk görüldüğünde kısa bir ipucu yazısı çıkar.

| Tuğla | Görünüş | Davranış | İlk dünya |
| --- | --- | --- | --- |
| Normal | Sarı kare | 1 vuruşta kırılır; her 3. kırılan +1 top | 1 |
| Altın kasa | Parlak altın, kenarı çizgili | 1 vuruş; hepsi kırılınca kasa açılır | 1 |
| Çelik duvar | Koyu gri | Kırılmaz; huni, kanal ve labirent kurar | 1 |
| Sert | Gri, üstünde sayı (2–5) | Sayı kadar vuruşta kırılır, her vuruşta sayı azalır | 2 |
| Patlayan | Kırmızı, fitilli | Kırılınca çevresindeki 3×3 alanı da kırar | 3 |
| Çoğaltan | Mor, "×2" yazan | İçinden geçen top ikiye bölünür (kendisi kırılmaz, 20 kullanımda söner) | 4 |
| Anahtar | Turkuaz, anahtar simgeli | Kırılınca aynı renkli kilitli kapı açılır, yeni kanal belirir | 5 |
| Buz | Açık mavi | İlk vuruşta çatlar, ikincide kırılır | 6 |
| Hareketli sıra | Turuncu, iki yana oklu | 1 vuruş. Satırındaki bütün hareketli tuğlalar yarım saniyede bir hücre birlikte kayar; önlerinden biri duvara, tuğlaya ya da kenara dayanınca yön değiştirir | 7 |
| Tampon | Yuvarlak, pembe | Kırılmaz; topu yansıtır ve ±25° rastgele saptırır (langirt gibi) | 8 |
| Elmas | Yeşil küçük taş | Kırılınca 5 altın verir | 2 |

**Bölüm içi güçler** bazı tuğlalardan kapsül olarak düşer, raketle yakalanınca açılır:

| Güç | Etki | Süre |
| --- | --- | --- |
| Geniş raket | Raket %50 büyür | 10 sn |
| Ateş topu | Toplar sert tuğlayı da tek vuruşta kırar | 6 sn |
| Çoklu atış | Raketten yelpaze halinde 20 top fırlar | Tek sefer |
| Kalkan çizgisi | Alt kenarda bir bariyer; düşen topları bir kez geri yollar | 8 sn |
| Yavaş zaman | Toplar yarı hızda gider, kontrol kolaylaşır | 6 sn |
| +3 top (mavi kapsül) | Raketten 3 yeni top çıkar | Tek sefer |
| ×3 top (yeşil kapsül) | Ekrandaki her top üçe bölünür; 1.500 sınırının üstü altın sayılır | Tek sefer |

**Bölüm öncesi güçler** mağazadan altınla alınır: başlangıçta +5 top, baştan kalkan çizgisi, baştan geniş raket. Mağazada her bölüm içi gücün süresi 5 seviye yükseltilir (her seviye +1 sn).

## Bölüm sistemi

Oyun 10 dünya × 30 bölüm = 300 bölümle çıkar. Her dünyanın kendi kasası, renkleri, müziği ve yeni bir tuğla türü vardır.

**Tuğla sayısı:** Izgara 40 × 60 = 2.400 hücredir; duvar, kanal ve topların dolaşacağı boşluk için bir bölümde en çok 1.900 tuğla hücresi olur. İleri dünyalarda zorluk hücre sayısıyla değil, sert tuğlalarla (2–5 vuruş) artar. Aşağıdaki tabloda tuğla hücresi ve toplam vuruş ayrı yazılıdır.

| Dünya | Tema | Yenilik | Tuğla hücresi (toplam vuruş) |
| --- | --- | --- | --- |
| 1 | Banka kasası | Raket, +1 top, çelik duvar, +3 / ×3 kapsülü | 1.300–1.700 |
| 2 | Korsan sandığı | Sert tuğla, elmas | 1.300–1.750 |
| 3 | Firavun mezarı | Patlayan tuğla | 1.350–1.800 |
| 4 | Ejderha ini | Çoğaltan tuğla | 1.350–1.850 |
| 5 | Ninja dojosu | Anahtar ve kilitli kapı | 1.400–1.900 |
| 6 | Buz kalesi | Buz tuğla | 1.200–1.900 (en çok 2.200 vuruş) |
| 7 | Şeker fabrikası | Hareketli sıralar | 1.200–1.900 (en çok 2.400 vuruş) |
| 8 | Langirt salonu | Tampon | 1.200–1.900 (en çok 2.600 vuruş) |
| 9 | Robot laboratuvarı | Hepsi karışık, dar huniler | 1.300–1.900 (en çok 2.800 vuruş) |
| 10 | Altın şehir | Büyük final kasaları | 1.400–1.900 (en çok 3.000 vuruş) |

**Bölümler nasıl yapılır:** Her bölüm 40 × 60 piksellik küçük bir resimdir. Her renk bir tuğla türüdür: sarı normal, altın kasa, koyu gri duvar, kırmızı patlayan gibi. Bölümü oyun bu resimden kurar. Yüzlerce bölüm, herhangi bir piksel çizim programıyla ya da kodla hızlıca üretilir. Unity'nin içinde basit bir bölüm düzenleyici de yapılır.

**Renk tablosu** (şeffaf piksel boş hücredir; renk ±24 tolerans ile okunur):

| Tuğla | Renk |
| --- | --- |
| Normal | #FFDF5E |
| Altın kasa | #FFB000 |
| Çelik duvar | #505B7C |
| Sert 2 / 3 / 4 / 5 vuruş | #A0A8BC / #8C95AB / #78829A / #646F89 |
| Patlayan | #FF4D4D |
| Çoğaltan | #A855F7 |
| Anahtar | #2DD4BF |
| Kilitli kapı | #0F766E |
| Buz | #BDE7FF |
| Tampon | #FF7AD9 |
| Elmas | #34D399 |

Her dünyanın klasöründe (`Assets/_Project/Levels/WorldNN`) PNG'lerin yanında bir `levels.json` durur: başlangıç top sayısı, 2. yıldız hedefi, top hızı ve patron bilgisi. Unity menüsündeki **Ball Heist → Dünyaları PNG'lerden kur** bunlardan dünya dosyalarını kurar (levels.json değişince kendiliğinden de kurulur). levels.json'da dünyanın adı ve raket genişliği de durur. 1. dünyanın 30 bölümü `Tools/gen_world01.py`, 2.–5. dünyaların 120 bölümü `Tools/gen_worlds.py` (şablonlar `Tools/levelgen.py`) ile üretilir; her bölümde bütün tuğlalara ulaşılabildiği (anahtar kapılar kapalıyken, diğerleri kapılar açıkken) kontrol edilir ve toplam vuruş dünyanın sınırında tutulur.

**Zorluk nasıl artar** (bölüm ilerledikçe; sayılar ve yöntem için "Zorluk ve ilerleme modeli"):

- Tuğla sayısı ve kasanın ne kadar derinde olduğu artar.
- Huniler daralır, duvarlar labirente döner.
- Sert tuğla oranı yükselir.
- Top hızı dünya içinde yükselir (1. dünyada 8,8 → 10,0; 5. dünyada 10,2 → 11,4; 10. dünyada 11,1 → 12,3; patronlarda +0,3).
- Raket dünyadan dünyaya küçülür: ekranın %30 / 28 / 27 / 24 / 24 / 24 / 23 / 23 / 22 / 22'si.
- Bazı bölümler 3 topla başlar ama kasası çok derindedir.

**Ritim:** Her 10. bölüm bir "patron kasası"dır: dünyasının en büyük ve en karışık kasası (her dünyanın en karmaşık yapısı; 10. dünyada 3.000 vuruşa kadar).

**Bölüm tarzı:** Tuğla kütlesi ekranın üstünden yaklaşık dörtte üçüne kadar iner, altta toplar için boş alan kalır. Çoğu bölümde kütlenin altı boydan boya çelik bir duvarla kapalıdır ve içeri bir ya da birkaç dar tünelden girilir. Zorluğu tuğla kütlesinin içine çizilen çelik yapılar verir: T tüneller, spiraller, labirentler, zikzak koridorlar, odalar, taraklar, çapraz saptırıcılar ve temaya uygun şekiller (banka binası, asma kilit, sikkeler). Altın kasa bu yapıların en derin yerinde durur. Zor bir bölümün ardından kolay bir "ödül bölümü" gelir (her dünyada 11. ve 21. bölüm): duvarı az, içinde 3×3'lük yığınlar halinde 150 elmas vardır ve normal bir bölümün yaklaşık 3 katı altın verir (hesap: Ekonomi bölümü).

**Yıldızlar:**

- 1 yıldız: kasayı aç.
- 2 yıldız: kasayı ekranda en az belli sayıda topla aç (her bölüme özel hedef).
- 3 yıldız: bütün tuğlaları kır.

Bir sonraki dünya, önceki dünyanın 90 yıldızından 45'i toplanınca açılır. Bölümler 60–150 saniye sürer.

**Uyarlanan zorluk:** Aynı bölüm 3 kez kaybedilirse sonraki denemede +3 top ve bütün bölüm boyu geniş raket hediye edilir. Ölçümde hediyeli denemenin kazanma olasılığı ortalama 0,95 (6.–10. dünyalarda 0,88); en zor bölümde bile beklenen deneme sayısı 2,8'i geçmez.

## Zorluk ve ilerleme modeli

Zorluk göz kararı değil, ölçülerek ayarlandı. Ölçüm aracı `Tools/sim`: oyunun top ve tuğla kurallarını (top hareketi, +1 top, sert/buz/patlayan/çoğaltan tuğla, kapsüller, kalkan) birebir taklit eden ekransız bir simülatör ve raketi süren bir bot. Bir bölüm saniyenin altında oynanır; her bölüm her bot için 64 farklı rastgele tohumla oynatılıp kazanma olasılığı ölçülür.

**Bot oyuncular** (aynı haritada üç beceri):

| Bot | Raket hızı | Karar aralığı | Nişan hatası | Kapsül ilgisi | Kimi temsil eder |
| --- | --- | --- | --- | --- | --- |
| Zayıf | 9 | 0,26 sn | 0,40 | yok | İlk kez oynayan, dikkati dağınık |
| Orta | 14 | 0,16 sn | 0,22 | orta | Hedef oyuncu; eğri buna göre ayarlanır |
| İyi | 22 | 0,09 sn | 0,10 | yüksek | Tür oyunlarında deneyimli |

**Hedef eğrisi.** Orta oyuncunun bir bölümü ilk denemede kazanma olasılığı p için hedef:

- Dünya başı ve sonu: a = 0,92 / 0,88 / 0,85 / 0,82 / 0,79; z = 0,62 / 0,58 / 0,55 / 0,52 / 0,50.
- Dünya içinde doğrusal iniş: p = a − (a − z) × (i − 1) / 29 (i = bölüm sırası).
- Testere dişi: tek numaralı bölüm +0,04, çift numaralı −0,04 (zor–kolay nefes ritmi).
- Ödül bölümleri (11, 21) 0,95; ardındaki iki bölüm +0,05 (ödülden sonra sert düşüş olmasın).
- Patron (10, 20, 30): eğrinin 0,12 altı.
- Bütün hedefler 0,35–0,97 arasında tutulur.

Böylece her dünya kolay başlar, zorlaşır; bir sonraki dünya bir öncekinin sonundan biraz daha kolay açılır (testere dişi büyük ölçekte de tekrarlanır).

**Ayar düğmeleri** (etkisi büyükten küçüğe):

1. Harita: her bölüm için şablondan 6–12 farklı yapı üretilir (duvar aralıkları, tünel sayısı, sert tuğla oranı, kasanın derinliği); hedefe en yakın olanı seçilir (`tune2.py`).
2. Top hızı: dünyanın hız rampası ±1,2 içinde, ikili aramayla hedefe çekilir; sonra rampanın en çok 1,0 üstüne kırpılır.
3. Raket genişliği: dünya başına tek değer. 4. dünyada çoğaltan tuğlalar top sayısını patlattığı için %27'lik raketle orta p 0,80 çıktı (hedef 0,69); raket tarandı: %25 → 0,73, %24 → 0,70, %23 → 0,67. Seçilen: %30 / 28 / 27 / 24 / 24.
4. Başlangıç top sayısı (1 ya da 3).

**Sonuç** (150 bölüm, orta bot, 64 tohum):

| Dünya | Hedef p | Orta p | Zayıf p | İyi p | Hız | Raket | Beklenen deneme | Süre | Beklenen yıldız | P(45 yıldız) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 0,78 | 0,83 | 0,31 | 0,95 | 8,0–11,3 | %30 | 37 | 47 dk | 49,3 | 0,95 |
| 2 | 0,74 | 0,73 | 0,19 | 0,95 | 8,7–11,3 | %28 | 43 | 65 dk | 48,7 | 0,93 |
| 3 | 0,71 | 0,69 | 0,17 | 0,94 | 8,4–12,1 | %27 | 45 | 58 dk | 51,5 | 0,99 |
| 4 | 0,69 | 0,70 | 0,24 | 0,97 | 8,9–12,4 | %24 | 45 | 38 dk | 49,1 | 0,95 |
| 5 | 0,66 | 0,63 | 0,11 | 0,95 | 9,1–12,7 | %24 | 48 | 54 dk | 50,9 | 0,98 |

- Hedeften sapma: ortalama mutlak 0,095, RMS 0,125. 150 bölümün 89'u ±0,10, 122'si ±0,15 içinde.
- Patronlar ortalamada tam yerinde (ölçülen 0,55, hedef 0,54) ama tek tek dağınık.
- Bir orta oyuncu 5 dünyayı ≈218 denemede, ≈4 saat 20 dakikada bitirir; kazanılan bir bölüm ortalama 74 saniye sürer.
- "Beklenen deneme", 3 kayıptan sonraki hediyeli deneme hesaba katılarak bulunur.
- Yıldız sayıları bölüm başına 1 / 2 / 3 yıldız olasılıklarından tam dağılımla hesaplandı. Bir sonraki dünyanın kilidi (45 yıldız), orta oyuncu için her dünyada %93–99 olasılıkla, tekrar oynamadan açılır. Zayıf oyuncu tekrar oynayarak ve hediyeli denemelerle ilerler.

**2. yıldız eşiği:** Orta botun kazandığı denemelerde kasa açılırken ekranda kalan top sayısının %40'lık dilimi, 5'e yuvarlanır. Yani orta oyuncu kazandığı denemelerin ≈%60'ında 2. yıldızı alır. 3. yıldız (bütün tuğlalar) bilerek zor bırakıldı.

**Hâlâ hedefin dışında kalanlar** (|sapma| > 0,15):

- Kolay kalanlar (16): 1-22, 1-24, 2-18, 2-24, 3-9, 3-24, 3-30, 4-4, 4-13, 4-14, 4-18, 4-23, 4-24, 4-30, 5-22, 5-29.
- Zor kalanlar (12): 2-6, 2-20, 2-30, 3-10, 3-21, 3-29, 4-6, 4-7, 4-8, 4-15, 4-25, 5-7.
- En büyük iki sapma patronlarda: 4-30 çok kolay (0,75, hedef 0,40), 2-30 çok zor (0,30, hedef 0,46).

Bunlar ya şablonun bütün varyantlarında hedefe inmeyen yapılar, ya da hız sınırına (rampa +1,0) dayanan bölümler. Gerçek oyuncu verisi gelince ilk düzeltilecekler bunlar.

**6.–10. dünyalar** (150 bölüm, 4 Aralık 2026; araçlar `Tools/sim/tune_new.py` ve devamı, sıra `Tools/sim/README.md`'de):

- Hedef eğrisi aynı kuralla, daha aşağıdan: a = 0,77 / 0,75 / 0,73 / 0,71 / 0,69; z = 0,48 / 0,47 / 0,46 / 0,45 / 0,44; alt sınır 0,33.
- Raket %24 / 23 / 23 / 22 / 22. Hız rampası 6. dünyada 10,3 → 11,5, 10. dünyada 11,1 → 12,3 (patron +0,3). Ayar, hızı rampanın 2,6 altına kadar indirebilir; tavan 13.
- Simülatöre hareketli sıra (0,5 saniyede bir kayar, engele gelince döner) ve tampon (kırılmaz, topu ±0,45 radyan saptırır) oyundaki kurallarla eklendi.
- Ayar dört geçişte yapıldı. İlk geçişte 44 bölüm hedeften 0,15'ten çok saptı; 9. ve 10. dünya çok zordu (orta p 0,54 ve 0,44, hedef 0,60 ve 0,59). Sonraki geçişler sapan bölümlerde daha çok harita varyantı, daha çok başlangıç topu ve daha düşük hız denedi. Çok uzun süren bölümlerde (400 saniyeyi aşan denemeler) başlangıç topu artınca bölüm hem kısaldı hem kolaylaştı. 10-1 ve 10-13'te şablon hiçbir varyantta hedefe inmedi; 10-1 beş kuleli gökdelene, 10-13 sikke yığınına çevrildi.

| Dünya | Hedef p | Orta p | Zayıf p | İyi p | Hız | Raket | Beklenen deneme | Süre | Beklenen yıldız | P(45 yıldız) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 6 | 0,64 | 0,66 | 0,14 | 0,91 | 8,5–13,0 | %24 | 47 | 67 dk | 48,8 | 0,94 |
| 7 | 0,63 | 0,66 | 0,17 | 0,88 | 8,4–13,0 | %23 | 47 | 69 dk | 49,1 | 0,95 |
| 8 | 0,61 | 0,63 | 0,14 | 0,96 | 9,0–13,0 | %23 | 49 | 44 dk | 49,3 | 0,96 |
| 9 | 0,60 | 0,60 | 0,11 | 0,89 | 9,4–13,0 | %22 | 51 | 69 dk | 49,5 | 0,96 |
| 10 | 0,59 | 0,58 | 0,11 | 0,92 | 9,1–13,0 | %22 | 53 | 57 dk | 49,0 | 0,95 |

- Hedeften sapma: ortalama mutlak 0,062, RMS 0,078. 150 bölümün 124'ü ±0,10, 144'ü ±0,15 içinde (1.–5. dünyalardan daha iyi).
- Patronlar: ölçülen 0,45, hedef 0,43.
- Hedeften çok zor kalan bölüm yok. Kolay kalanlar (6): 6-27, 7-16, 7-28, 8-12, 8-17, 9-29; hepsi hız tavanına (13) dayanıyor.
- Hediyeli denemenin kazanma olasılığı ortalama 0,88 (en düşük 0,62); en zor bölümde beklenen deneme 2,7.
- 122 bölüm 1 topla başlar. 4 bölüm (7-14, 10-15, 10-22, 10-26) 8–10 topla başlar ama kasası çok derindedir.
- Orta oyuncu 6.–10. dünyaları ≈246 denemede, ≈5 saat 7 dakikada bitirir; kazanılan bölüm ortalama 75 saniye. Bütün oyun (300 bölüm) ≈464 deneme, ≈9,5 saat.

**Hazırlık güçleri.** Her güç 50 bölümde × 40 tohumla, güçlü ve güçsüz oynatıldı:

| Güç | Etki | Δp ortalama | Δp zor bölümde (p < 0,6) | Kazandırdığı deneme (zor) | Fiyat |
| --- | --- | --- | --- | --- | --- |
| +5 top | Bölüme 5 top fazla başla | +0,06 | +0,14 | 0,44 | 130 |
| Kalkan | İlk 15 saniye | +0,10 | +0,14 | 0,41 | 120 |
| Geniş raket | İlk 25 saniye | +0,09 | +0,19 | 0,52 | 150 |

- İlk tasarımda geniş raket bütün bölüm boyu sürüyordu: Δp +0,24, tek başına bir dünyanın zorluğunu siliyordu. 25 saniyeye indirildi; artık üç güç birbirine yakın.
- Kalkan 8 saniyeyken Δp yalnız +0,05'ti; 15 saniyeye çıkarıldı.
- Fiyat kuralı: zor bölümde kazandırdığı denemenin altın değerinin ≈%70'i. Bir deneme ortalama 427 altın getiriyor (toplam gelir / toplam deneme). Zor bölümde iyi alım, kolay bölümde kötü alım olur; oyuncu gücü kendiliğinden gereken yerde kullanır.
- Her denemede bir güç alan oyuncu gelirinin ≈%30'unu güce harcar ve görünümleri çok daha geç alır. Zorluk satın alınabilir ama bedava değil.

**Güç yükseltmeleri.** Bölüm içi dört gücün süresine 5 seviyede +1'er saniye. Ölçüm: dördüne birden +5 saniye, orta oyuncunun kazanma olasılığını değiştirmiyor (0,652 → 0,651; 40 bölüm × 48 tohum). Bu güçlerin kapsülleri seyrek düşer, etkileri kısa sürer. Sonuçları:

- Yükseltmeler "his" alımıdır: güç daha uzun sürer, oyun daha eğlenceli hissettirir ama zorluk eğrisi yükseltmeden bağımsızdır. Hiç yükseltme almayan oyuncu da aynı eğriyi yaşar.
- Ucuz tutuldu: seviye fiyatları 300, 550, 850, 1.150, 1.500 (bir güç 4.350, dördü 17.400).
- İlerleme aşaması: N. dünyaya ulaşan oyuncu her gücü en çok N. seviyeye çıkarabilir (2. dünyada 2, 5. dünyada 5). Böylece yükseltmeler tek seferde bitmez, her yeni dünya bir alışveriş turu açar.

**Gerçek oyuncuyla düzeltme planı (8. adımdaki istatistikle).** Bot, gerçek oyuncunun kendisi değil; zayıf ile iyi arasındaki fark (0,1–0,3 ile 0,95) gerçek oyuncuların dağılımının ne kadar geniş olabileceğini gösteriyor. Yayından sonra her bölüm için toplanacaklar: deneme sayısı, kazanma, kasa açılırken top sayısı, süre, kullanılan güç. Her bölümde gerçek p'nin orta bota göre sapması bulunur. Önce bütün dünyaya ortak bir kayma (raket ya da hız), sonra tek tek bölümlerde hız düzeltmesi yapılır. 2. yıldız eşikleri gerçek top dağılımının %40'lık diliminden yeniden hesaplanır.

Tek para birimi altındır; gelir reklamdan gelir ve reklamlar az tutulur (Kadir'in "çok reklam olmasın" kuralı).

**Altın nereden gelir:**

- Kasa açılınca ekranda kalan her top 1 altın. Bu, topları hayatta tutmayı ödüllendirir.
- Yıldız başına 10 altın.
- Elmas tuğlalar (5'er altın).
- Günün Kasası: o bölümün altını 2 katı.
- Günlük ödül, günlük görevler ve başarımlar.

**Bölüm başına altın (ölçüldü, orta bot):** Kasa açılırken ekranda kalan toplar beklenenden çok: 4. dünyada çoğaltanlar yüzünden 400–500 top sık görülüyor. Kazanılan bölüm başına altın dağılımı çarpık: 2.–5. dünyada medyan 562, ortalama 928. Fiyatlarda birim olarak medyan kullanılır (`Economy.LevelIncome` = 560). Ödül bölümleri (11, 21) normal bölümün ≈1,9 katı verir (medyan 1.035 / 545). Bir orta oyuncu 150 bölümü ilk kez geçerken ≈93.000 altın toplar (dünya sonlarında 17.600 / 33.700 / 53.900 / 74.900 / 93.200).

**Yan gelir** (günde 20 dakika oynayan oyuncu varsayımıyla, 5 dünya ≈14 gün):

- Günlük ödül: haftada 2.200.
- Görevler: günde ≈660 ve üçü bitince bir hazırlık gücü.
- Başarımlar: toplam 11.700.
- 5. dünya sonuna kadar yan gelir ≈24.500 eder; toplam gelirin ≈%21'i.

**Mağaza.** Fiyatlar gelir modelinden hesaplandı (`Tools/sim/econ.py`, kod: `Economy.cs`):

| Ürün | Fiyat (altın) |
| --- | --- |
| +5 top (tek bölüm) | 130 |
| Kalkan, ilk 15 saniye (tek bölüm) | 120 |
| Geniş raket, ilk 25 saniye (tek bölüm) | 150 |
| Güç süresi yükseltmesi (5 seviye, N. dünyada en çok N. seviye) | 300, 550, 850, 1.150, 1.500 |
| Raket rengi (5 renk) | 2.200, 3.400, 5.000, 6.800, 9.500 |
| Top ve iz rengi (5 renk) | 1.800, 2.800, 4.000, 5.500, 7.500 |
| Kırılma efekti (konfeti, cam, piksel, alev) | 4.500, 6.500, 9.500, 13.500 |

**Harcama zaman çizelgesi** (model: hiç hazırlık gücü almayan orta oyuncu önce izin verilen yükseltmeleri, sonra en ucuz görünümü alır):

| Dünya sonu | Oyun süresi | Toplam gelir | Yükseltme seviyesi | Görünüm | Cepte kalan |
| --- | --- | --- | --- | --- | --- |
| 1 | 47 dk | 21.400 | — | 6 / 14 | 2.700 |
| 2 | 112 dk | 41.700 | 2 | 9 / 14 | 2.600 |
| 3 | 170 dk | 66.500 | 3 | 12 / 14 | 200 |
| 4 | 208 dk | 92.400 | 4 | 13 / 14 | 12.000 |
| 5 | 263 dk | 117.700 | 5 | 14 / 14 | 17.800 |

- İlk görünüm 1-2'de alınır; sonra 1. dünyada her 5–6 bölümde, ileride her ≈10 bölümde bir yeni şey alınır. Sonuncusu (en pahalı efekt) 5-11'de alınır.
- 5. dünyanın sonunda artan ≈18.000 altın hazırlık güçlerine ya da 6. dünyayla gelecek yeni görünümlere kalır.
- Her denemede güç alan oyuncu aynı görünümlere çok daha geç ulaşır; seçim oyuncunun.

**Ödüllü reklam** (yalnız oyuncu isterse):

| Nerede | Kazanç | Sınır |
| --- | --- | --- |
| Kaybedince | Raketin üstünde 10 topla devam | Bölüm başına 1 |
| Kazanınca | Bölüm altını 2 katı | Bölüm başına 1 |
| Günlük ödülde | Ödül 2 katı | Günde 1 |
| Mağazada | 150 altın (bölüm gelirinin ≈%27'si) | Günde 3 |

**Ara reklam:**

- İlk 10 bölümde hiç yok.
- Sonra en az 8 bölüm sonunda bir (kazanma ya da kaybetme) ve en az 4 dakika arayla.
- Sırası gelen reklam hemen kayda "borç" olarak yazılır ve yalnız reklam kapanınca silinir. Oyuncu sonuç ekranında oyunu kapatıp açsa, reklam açıkken uygulamayı kapatsa ya da internetini kesse de borç kalır; reklam bir sonraki fırsatta (sonuç ekranından çıkış ya da bölümün BAŞLA'sı) gösterilir. Reklam hazır değilse oyun bekletilmez.
- Yalnız bölüm sonunda çıkar, oyun ortasında asla.
- Ödüllü reklam izlendiyse sonraki 2 bölüm sonunda yok.
- Banner reklam yok.

Kurallar kodda `AdService.cs` içinde; sayaçlar kayıt dosyasında tutulur, oyun kapanıp açılsa da sıfırlanmaz. Reklam hazır değilse ya da internet yoksa oyun reklamsız devam eder; ödüllü düğmeye basılınca "Reklam henüz hazır değil" yazar.

**Reklamların ekonomiye etkisi:** Kazanınca 2 kat altın, kullanan oyuncunun bölüm gelirini ikiye katlar. Ödüllü reklamlarda oyuncuların genelde %20–40'ı izler (sektör ortalaması, bizim ölçümümüz değil); kazanmaların %30'unda izlenirse gelir ≈%30 artar ve harcama çizelgesi ≈%20 öne kayar: son görünüm 5-11 yerine 4. dünyanın sonlarında alınır. Gerçek izlenme oranı 8. adımdaki istatistikle ölçülüp fiyatlar gerekirse buna göre ayarlanır.

**İzin:** İlk açılışta "Reklamlar ve gizlilik" penceresi kişisel reklam iznini sorar; "İzin ver" ve "İzin verme" aynı büyüklüktedir. Cevap `LevelPlayPrivacySettings.SetGDPRConsent` ile SDK başlamadan önce verilir ve Ayarlar → Kişisel reklamlar'dan değiştirilebilir. Gizlilik politikası oyunun içinde (Ayarlar → Gizlilik politikası) ve `Docs/GizlilikPolitikasi.md` dosyasındadır; Google Play için herkese açık bir adreste de yayımlanması gerekir.

Reklamlar LevelPlay (Ads Mediation paketi 9.7.1, ağlar: ironSource Ads ve Unity Ads) üzerinden gelir. Ball Heist'in LevelPlay'de kendi uygulaması ve reklam birimleri var (Android: uygulama `297f441fd`, ödüllü `pj39v17054zv5el8`, geçiş `jgrulo669cgrzfft`; iOS: uygulama `297f6814d`, ödüllü `8yyl4rpo6e2b3thm`, geçiş `liykzkk1hrgdr7ts`). Android bağımlılıkları `Assets/Plugins/Android/mainTemplate.gradle` içine kendiliğinden yazılır. Geliştirme sürümünde Ayarlar'daki REKLAM TESTİ düğmesi LevelPlay Test Suite'i açar; yayın sürümünde görünmez.

## İstatistik

Zorluğu gerçek oyuncu verisiyle düzeltmek için (bkz. "Gerçek oyuncuyla düzeltme planı") Unity Analytics kullanılır. Unity Cloud'daki proje: `KasayiKir` (kuruluş `kbabaoglu42`). Veri yalnız ilk açılıştaki izin verildiyse gönderilir; Ayarlar → Kişisel reklamlar kapatılınca toplama durur. Unity 6'nın izin çerçevesi (`EndUserConsent`, analitik izni) kullanılır.

Unity Analytics yalnız panelde tanımlı olayları kabul eder. Unity Cloud → Analytics → Event Manager'da önce parametreler, sonra olaylar açılır:

| Olay | Ne zaman | Parametreler |
| --- | --- | --- |
| `levelStart` | Denemenin ilk atışında | `worldNumber` (int), `levelNumber` (int), `attemptNumber` (int), `boosterMask` (int: 1 = +5 top, 2 = kalkan, 4 = geniş raket), `giftRun` (bool), `dailyVault` (bool) |
| `levelEnd` | Deneme bitince (kazanma, kaybedip çıkma ya da yarıda bırakma) | `worldNumber`, `levelNumber`, `attemptNumber`, `levelResult` (string: win / lose / quit), `starCount` (int), `ballsAtOpen` (int), `durationSeconds` (int), `bricksBroken` (int), `goldEarned` (int), `continuedAfterLoss` (bool) |
| `adWatched` | Ödüllü reklam sonuna kadar izlenince ya da geçiş reklamı kapanınca | `adFormat` (string: rewarded / interstitial), `adPlacement` (string: continue / doubleGold / daily / shop / levelEnd) |

Bu verilerle bölüm başına gerçek kazanma olasılığı (`win` sayısı / `levelEnd` sayısı), deneme sayısı dağılımı, 2. yıldız eşiği (kazanmalarda `ballsAtOpen`'ın %40'lık dilimi), hazırlık gücü ve reklam kullanım oranları hesaplanır.

## Görsel ve ses tarzı

Görünüm canlı ve sade: koyu lacivert zemin üzerinde parlak renkli küçük kare tuğlalar, beyaz toplar. Referans videodaki gibi okunaklı, ama her dünyanın kendi renk paleti var.

**Görünüm kuralları:**

- Tuğlalar köşesi hafif yuvarlak kareler, içinde ince bir parlaklık çizgisi. Hepsi aynı boyda bir ızgaraya oturur.
- Zemin koyu ve hafif desenli (küçük kareler), tuğlalar öne çıksın diye.
- Her dünya 4–5 renkten oluşan bir palet kullanır. Banka: lacivert, altın, beyaz. Buz kalesi: koyu mavi, buz mavisi, beyaz. Ejderha ini: bordo, turuncu, altın.
- Yazı tipi yuvarlak ve kalın (örnek: Nunito ya da Baloo); sayılar büyük ve okunaklı.

**His (oyunun "sulu" olması):**

- Kırılan tuğla, kendi renginde 4–6 küçük kareye dağılır.
- +1 top çıktığında küçük bir "+1" yazısı yukarı süzülür.
- Topların arkasında kısa ve soluk bir iz kalır.
- Patlamada ekran hafifçe sarsılır.
- Son altın tuğla kırılırken oyun yarım saniye ağır çekime geçer. Kasa kapıları açılır, altın paralar fışkırır: oyunun en tatmin edici anı.
- Kalan toplar tek tek altına dönüşüp sayaç üstüne uçar.

**Titreşim** (Ayarlar'dan kapatılabilir):

- Her 10 tuğlada bir hafif "tık". Her tuğlada titreşmek yorucu olur.
- Patlamada orta şiddet.
- Kasa açılınca güçlü ve uzun.

**Ses:**

- Her vuruşta kısa, net bir "tık". Arka arkaya gelen vuruşlarda perde yavaşça yükselir.
- Aynı anda en çok 20 ses çalar; yüzlerce top varken ses gürültüye dönmez, "yağmur" gibi duyulur.
- Kasa açılışı ve kazanma için özel sesler.
- Dünya başına sakin bir müzik döngüsü. Müzik ve efekt sesi ayrı ayrı açılıp kapanır.

Görseller ve sesler için yalnız ücretsiz ve ticari kullanıma izin veren paketler kullanılır. Tuğla, top ve raket zaten basit şekiller; bunların çoğu kodla çizilir.

## Arayüz ve ekranlar

Arayüz az yazılı, büyük düğmeli ve tek elle kullanılır: düğmeler en az 48 dp, önemli düğmeler ekranın alt yarısında, çentik ve kamera bölgesi boş bırakılır.

| Ekran | İçinde ne var |
| --- | --- |
| Açılış | Logo, en çok 2 saniye |
| Ana menü | OYNA (sıradaki bölüm), Dünyalar, Mağaza, Görevler, Günlük ödül, Günün Kasası, Ayarlar; altın sayacı; alınacak ödül varsa düğmede kırmızı rozet |
| Dünya haritası | 30 bölüm düğümü, yıldızlar, kilitler, patron kasası simgesi; dünyalar arasında kaydırma. Üstteki kart sonraki dünyanın kilidine kalan yıldızı (x / 45), son dünyada ise dünyanın bütün yıldızlarını (x / 90) gösterir |
| Bölüm öncesi | 3 yıldız hedefi, hazırlık gücü seçimi (+5 top, kalkan, geniş raket), BAŞLA |
| Oyun içi | Üstte TOP, KAYIP, KALAN TUĞLA ve duraklat; altında kasa ilerleme çubuğu; altta raket |
| Duraklatma | Devam, Yeniden başla, Ayarlar, Ana menü |
| Kazanma | Kasa açılışı, yıldızlar, topların altına dönüşmesi, "Reklam izle: 2× altın", Sonraki bölüm |
| Kaybetme | "Toplar bitti", kasanın yüzde kaçı açıldı; en üstte ve en büyük "Reklam izle: +10 top", Tekrar dene, Ana menü |
| Mağaza | Sekmeler: Güçler (yükseltme), Hazırlık (tek bölümlük güçler), Görünüm (raket, top, kırılma efekti); reklamla ücretsiz altın 8. adımda |
| Görevler | 3 günlük görev, üçü bitince hazırlık gücü, Başarımlar düğmesi |
| Günün Kasası | Ana menüde ayrı düğme; bölüm öncesi penceresinde "2 kat altın" yazar |
| Günlük ödül | 7 günlük seri kartları |
| Ayarlar | Ses, müzik, titreşim, dil, grafik kalitesi (otomatik), gizlilik politikası, emek verenler, sürüm |

"Yeniden başla" ve "Ana menü" bölümü bitirdiği için iki dokunuş ister: ilk dokunuşta düğme "Emin misin?" yazar. Telefonun geri tuşu açık pencereyi kapatır, oyun sırasında duraklatır. Uygulama arka plana geçince oyun durur ve kaydeder.

## Geri dönüş sebepleri ve kayıt

Oyuncu her gün kısa süre için geri gelsin diye dört sistem var; hepsi internetsiz çalışır.

- **Günlük ödül:** 7 günlük seri: 100, 150, 200, 250, 300, 400 altın; 7. gün 800 altın ve bir hazırlık gücü (haftada 2.200 ≈ 3,9 bölüm geliri). Bir gün kaçarsa seri başa döner. Oyun açılınca ödül hazırsa pencere kendiliğinden çıkar.
- **Günlük görevler:** Her gün 10 türden 3 görev seçilir (tarihten, herkes için aynı). Görevler: 2.000 tuğla kır, 3 kasa aç, bir kasayı 300 topla aç, 6 kapsül yakala, 2 bölümü 2 yıldızla bitir, Günün Kasası'nı aç; 2. dünyadan sonra 40 elmas ve 150 sert tuğla, 3. dünyadan sonra 25 patlayan tuğla, 4. dünyadan sonra çoğaltanlardan 60 top. Görev başına 200–250 altın; üçü bitince bir hazırlık gücü.
- **Başarımlar:** 15 kalıcı rozet, toplam 11.700 altın. Kasa sayısı (1 / 25 / 100), 3 yıldız (1 / 10 bölüm), patron (5 / 15), tuğla (10.000 / 100.000), tek bölümde 1.000 top, 500 elmas, dünya bitirme (1 / 3 / 5), 7 günlük seri. Altın kazanınca kendiliğinden verilir.
- **Günün Kasası:** Her gün, oyuncunun geçtiği bölümlerden biri tarihe göre seçilir ve 2 kat altınla oynanır. Günde bir kez geçerlidir. 5 bölüm geçince açılır.

**Bildirim:** İzin verilirse günde en çok bir yerel bildirim: "Günlük ödülün hazır". Sunucu gerekmez.

**Kayıt:** Tüm ilerleme telefonda tek bir kayıt dosyasında tutulur. Dosya önce geçici dosyaya yazılır, bir yedek kopya saklanır; kayıtta sürüm numarası vardır. Saklananlar:

- Açık dünya ve bölümler, yıldızlar
- Altın, güç seviyeleri, alınan görünümler
- Günlük seri, görevler, başarımlar
- Ayarlar ve reklam sayacı

Bulut kaydı (Google Play Games) açık karar olarak duruyor.

## Unity teknik yapı ve performans

Akıcılığın sırrı topların Unity'nin genel fizik motoruyla değil, oyuna özel basit bir hesapla hareket etmesi. Böylece 1.000 top bile telefonda bir kare içinde birkaç milisaniyede hesaplanır.

| Parça | Nasıl yapılır |
| --- | --- |
| Proje | Unity 6.6 (6.7 LTS'ye geçilecek), Universal 2D, URP; IL2CPP ve ARM64; Android 8.0 ve üstü, hedef API 36 |
| Oyun akışı | Tek bir yönetici; durumlar: menü, bölüm öncesi, nişan, oyun, kazanma, kaybetme |
| Tuğla ızgarası | 40 sütun × 60 satır bir dizi; her hücrede tuğla türü ve kalan vuruş |
| Tuğla çizimi | Bütün tuğlalar tek bir çizim komutuyla (tek parça mesh ya da Tilemap); kırılan hücre yalnız kendi yerinde güncellenir |
| Top hareketi | Konum ve hız dizileri; her kare 2–4 küçük adımda ilerler, top tuğlanın içinden kaçmaz |
| Çarpışma | Top, girdiği ızgara hücresine bakar: duvar ya da tuğlaysa seker; raketle basit kutu testi |
| Çok top | Hesap Unity'nin Burst ve Jobs araçlarıyla birden çok çekirdekte; çizim tek komutta (instancing) |
| Efektler | Parçacık, "+1" yazısı ve sesler havuzdan alınır; oyun sırasında yeni nesne oluşturulmaz |
| Bölüm verisi | Her bölüm 40×60 piksellik PNG; dünya ayarları ScriptableObject dosyasında |
| Kayıt | JSON dosyası, geçici dosya + yedek |
| Dil | Türkçe ve İngilizce metin tablosu; telefonun diline göre açılır |
| Reklam | LevelPlay Unity eklentisi; izin penceresi (Avrupa için onay, iOS için takip izni) |
| İstatistik | Unity Analytics 6.3 (`Telemetry.cs`); bölüm başlama/bitiş ve reklam olayları, yalnız izin verildiyse |

**Performans hedefleri** (Redmi Note 11 sınıfı telefonda):

| Ölçü | Hedef |
| --- | --- |
| Kare hızı | 1.000 topla sabit 60 kare/sn |
| Top hesabı | Kare başına en çok 4 ms |
| Çizim | Kare başına en çok 6 ms |
| Bellek | En çok 300 MB |
| APK boyutu | En çok 50 MB |
| Açılış | En çok 3 saniye |

**Otomatik test:** `Tools/sim` içindeki ekransız simülatörde üç beceride bot, her bölümü 64 tohumla oynar. Her bölümün bitirilebildiği, ne kadar sürdüğü ve kaç topla bittiği ölçülür; 2 yıldız hedefleri bu ölçümden belirlenir (ayrıntı: "Zorluk ve ilerleme modeli"). Oyunun içinde, editörde ve geliştirme sürümünde iki düğme vardır: HIZ TESTİ (+1.000 top; telefonda kaç kare döndüğü ekranda okunur) ve TEST KAZAN (sonuç ekranını, görevleri ve ekonomiyi denemek için kasayı hemen açar). Yayın sürümünde ikisi de görünmez.

## Yol haritası

İlk iş, hızı telefonda kanıtlamak: 2. adım telefonda akıcı değilse sonraki adımlara geçilmez. Her adımın sonunda Kadir telefonda dener.

1. **Kurulum.**
   - &#91;Kadir\] Unity 6 LTS ve Android modülünü kur, yeni 2D proje aç.
   - &#91;Claude\] Proje düzeni, Unity bağlantısı, git deposu.
2. **Çekirdek ve hız kanıtı.** Raket, nişan, top, tuğla ızgarası, +1 top kuralı, kayıp, sayaçlar. Bitti sayılır: telefonda 1.000 topla sabit 60 kare.
3. **Bölüm sistemi.** PNG'den bölüm kurma, kazanma ve kaybetme, yıldızlar, 1. dünyanın 30 bölümü.
4. **His.** Parçacıklar, sesler, titreşim, ağır çekim ve kasa açılışı. Bitti sayılır: Kadir "izlemesi keyifli" diyor.
5. **Arayüz ve kayıt.** Ana menü, dünya haritası, bölüm öncesi, sonuç ekranları, ayarlar, dil, kayıt.
6. **Özel tuğlalar ve güçler.** 2.–5. dünyalar ve yenilikleri.
7. **Ekonomi.** Mağaza, günlük ödül, görevler, başarımlar, Günün Kasası.
8. **Reklam ve istatistik.**
   - &#91;Kadir\] LevelPlay'de yeni uygulama ve reklam birimleri.
   - &#91;Claude\] Eklenti, kurallar, izin pencereleri, gizlilik sayfası.
9. **300 bölüm.** 10 dünyanın tamamı, bot testi, dengeleme.
10. **Yayın.**
    - &#91;Claude\] İkon, ekran görüntüleri, kısa video, mağaza metinleri.
    - &#91;Kadir\] Google Play hesabı, imza anahtarı, kapalı test (12 kişi, 14 gün), yayın.

Daha sonra iOS sürümü ve her ay yeni bir dünya.

## Kararlar ve riskler

Aşağıdaki kararlar 3 Aralık 2026'da verildi.

| Konu | Karar | Neden |
| --- | --- | --- |
| Oyunun adı | "Ball Heist" (Türkçe alt başlık "Kasayı Kır") | Hem topları hem kasa soygununu söylüyor, bütün dünyalara uyuyor, iki dilde de okunuyor. İlk ad "Kasayı Kır"ın İngilizcesi "Break the Vault", kasa kırma oyunları (VaultBreaker, Vault Crackers, Vault Blast) arasında kayboluyordu. Elenenler: Ballion (Raw Fury'nin Ballionaire oyununa çok yakın), Vault Rush (Google Play'de var), Goldfall (aynı adlı bir MMORPG var), Açık Kasa ve Top Patlat (aynı adlı oyunlar var). Aramada "Ball Heist" adlı oyun çıkmadı; son kontrol ve marka araştırması yayın adımında yapılır |
| Satın alma | İlk sürümde yok. Yayından bir ay sonra istatistiğe göre tek seferlik "Reklamları kaldır" eklenebilir | Ödeme profili, vergi formu ve satın alma testi ilk yayını geciktirir; reklam zaten az |
| Kontrol | Raket ve ilk atışta nişan | Editörde oynandı, çalışıyor |
| İlk sürümdeki bölüm sayısı | 300 (10 dünya); ilk karar 150'ydi, 4 Aralık'ta Kadir'in isteğiyle hepsi ilk sürüme alındı | Oyuncu ilk günden bütün içeriği görür; yeni dünyalar sonra eklenebilir |
| Bulut kaydı | İlk sürümde yok. Kayıt dosyası sürüm numaralı tutulur, sonra Google Play Games kaydı eklenir | Giriş, ağ ve veri güvenliği formu ilk sürüme iş ekler |
| Izgara | 40 × 60 kalır; bölüm başına en çok 1.900 tuğla hücresi, zorluk sert tuğlalarla | Telefonda tuğla ~9 nokta genişlikte; daha sık ızgarada okunmaz |
| Unity sürümü | 6.6 ile başlandı, 6.7 LTS çıkınca geçilir | 6.6 kuruluydu; 6.7 LTS'ye en kısa geçiş 6.6'dan |

**Riskler:**

- **Benzer oyun çok.** Tuğla kırma türünde yüzlerce oyun var. Farkımız: kasa teması, top çoğalma şovu, kısa bölümler ve her dünyada yeni bir oyun kuralı.
- **Tekdüzelik.** Uzun süre aynı kurallar sıkıcı olabilir. Her dünyaya yeni tuğla, her 10. bölüme patron kasası koyarak çözülür.
- **Performans.** Çok topta yavaşlama riski var; 2. adımda telefonda ölçülür, tutmazsa üst sınır düşürülür.
- **Telif.** Referans videodaki kasa çizimi ve adı birebir kopyalanmaz; bütün bölümler bize ait çizimlerdir.
- **Reklam dengesi.** Az reklam az gelir demek. İstatistiklere bakılıp yayından sonra ayarlanır, oyuncuyu kaçıracak kadar artırılmaz.
