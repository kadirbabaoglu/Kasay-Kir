# Kasayı Kır: Oyun Tasarım Belgesi

Dec 3, 2026 · @kadir

## Özet ve kararlar

Kasayı Kır, tuğlalardan yapılmış kasaları toplarla kırdığın, dikey ekranlı ve internetsiz bir 2D tuğla kırma oyunu. Her üçüncü kırılan tuğla yeni bir top doğurur, ekran saniyeler içinde yüzlerce topla dolar. Amaç kasanın altın tuğlalarını kırıp hazineye ulaşmak.

| Konu | Karar |
| --- | --- |
| Tür | 2D tuğla kırma, "top çoğalan" türü; bölüm başına 1–3 dakika |
| Platform | Önce Android, sonra iOS; dikey ekran |
| Motor | Unity 6.6 (6000.6.12f1), 2D, URP, C#; 6.7 LTS çıkınca ona geçilir |
| Oyuncu | Tek kişilik, internetsiz |
| Bölüm | İlk sürümde 5 dünya × 30 bölüm = 150 bölüm; 6.–10. dünyalar her ay bir güncellemeyle gelir |
| Gelir | Reklam (LevelPlay): isteğe bağlı ödüllü reklam ve seyrek ara reklam |
| Akıcılık hedefi | En ucuz telefonda, ekranda 1.000 top varken bile sabit 60 kare/saniye |
| Boyut hedefi | APK en çok 50 MB; açılış en çok 3 saniye |
| Dil | Türkçe ve İngilizce |
| Yaş | Herkes (şiddet yok) |
| Ad | "Kasayı Kır" (İngilizce "Break the Vault"); yayın adımında Play Console'da son kontrol |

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
| Takılma önleyici | 10 saniye hiç tuğla kırılmazsa toplar yavaşça hızlanır, yatay sekip duran top olmaz |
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
| Hareketli sıra | Normal tuğla, kenarı okşu | Sıra halinde sağa sola kayar | 7 |
| Tampon | Yuvarlak, parlak | Topu hızlandırarak geri iter (langirt gibi), kırılmaz | 8 |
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

Oyun 5 dünya × 30 bölüm = 150 bölümle çıkar; 6.–10. dünyalar aylık güncellemelerle gelir. Her dünyanın kendi kasası, renkleri ve yeni bir tuğla türü vardır.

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

Her dünyanın klasöründe (`Assets/_Project/Levels/WorldNN`) PNG'lerin yanında bir `levels.json` durur: başlangıç top sayısı, 2. yıldız hedefi, top hızı ve patron bilgisi. Unity menüsündeki **Kasayı Kır → Dünyaları PNG'lerden kur** bunlardan dünya dosyalarını kurar (levels.json değişince kendiliğinden de kurulur). levels.json'da dünyanın adı ve raket genişliği de durur. 1. dünyanın 30 bölümü `Tools/gen_world01.py`, 2.–5. dünyaların 120 bölümü `Tools/gen_worlds.py` (şablonlar `Tools/levelgen.py`) ile üretilir; her bölümde bütün tuğlalara ulaşılabildiği (anahtar kapılar kapalıyken, diğerleri kapılar açıkken) kontrol edilir ve toplam vuruş dünyanın sınırında tutulur.

**Zorluk nasıl artar** (bölüm ilerledikçe):

- Tuğla sayısı ve kasanın ne kadar derinde olduğu artar.
- Huniler daralır, duvarlar labirente döner.
- Sert tuğla oranı yükselir.
- Top hızı artar, raket küçülür.
- Bazı bölümler 3 topla başlar ama kasası çok derindedir.

**Ritim:** Her 10. bölüm bir "patron kasası"dır: dünyasının en büyük ve en karışık kasası (her dünyanın en karmaşık yapısı; 10. dünyada 3.000 vuruşa kadar).

**Bölüm tarzı:** Tuğla kütlesi ekranın üstünden yaklaşık dörtte üçüne kadar iner, altta toplar için boş alan kalır. Çoğu bölümde kütlenin altı boydan boya çelik bir duvarla kapalıdır ve içeri bir ya da birkaç dar tünelden girilir. Zorluğu tuğla kütlesinin içine çizilen çelik yapılar verir: T tüneller, spiraller, labirentler, zikzak koridorlar, odalar, taraklar, çapraz saptırıcılar ve temaya uygun şekiller (banka binası, asma kilit, sikkeler). Altın kasa bu yapıların en derin yerinde durur. Zor bir bölümün ardından kolay bir "ödül bölümü" gelir (her dünyada 11. ve 21. bölüm): duvarı az, içinde 3×3'lük yığınlar halinde 150 elmas vardır ve normal bir bölümün yaklaşık 3 katı altın verir (hesap: Ekonomi bölümü).

**Yıldızlar:**

- 1 yıldız: kasayı aç.
- 2 yıldız: kasayı ekranda en az belli sayıda topla aç (her bölüme özel hedef).
- 3 yıldız: bütün tuğlaları kır.

Bir sonraki dünya, önceki dünyanın 90 yıldızından 45'i toplanınca açılır. Bölümler 60–150 saniye sürer.

**Uyarlanan zorluk:** Aynı bölüm 3 kez kaybedilirse sonraki denemede +3 top ve geniş raket hediye edilir.

## Ekonomi, mağaza ve reklam

Tek para birimi altındır; gelir reklamdan gelir ve reklamlar az tutulur (Kadir'in "çok reklam olmasın" kuralı).

**Altın nereden gelir:**

- Kasa açılınca ekranda kalan her top 1 altın. Bu, topları hayatta tutmayı ödüllendirir.
- Yıldız başına 10 altın.
- Elmas tuğlalar (5'er altın).
- Günlük ödül, günlük görevler ve başarımlar.

**Bölüm başına altın (hesap, 2.–5. dünya ortalaması):** Kasa açılırken ekranda ortalama 2. yıldız hedefi kadar top (≈160) kaldığı, tuğlaların ≈%75'inin kırıldığı ve 2 yıldız alındığı varsayılır. Normal bölüm: 160 top + 20 yıldız altını + 21 elmas × 0,75 × 5 ≈ 78 → **≈260 altın**. Ödül bölümü 150 elmasla: 150 top + 25 + 150 × 0,75 × 5 ≈ 560 → **≈740 altın (≈2,8 kat)**. İlk taslakta ödül bölümünde ≈900 elmas vardı: ≈3.550 altın, normalin ≈14 katı; 8 ödül bölümü 2.–5. dünyaların bütün bölüm altınının %46'sını veriyor ve tek bölümle bir gücün bütün yükseltmeleri (3.650) neredeyse alınabiliyordu. Bu yüzden 150'ye indirildi: ödül bölümü bir orta yükseltme (600–1.000) kadar kazandırır.

**Mağaza** (öneri fiyatlar, oynayarak dengelenecek):

| Ürün | Fiyat (altın) |
| --- | --- |
| Başlangıçta +5 top (tek bölüm) | 60 |
| Baştan kalkan çizgisi (tek bölüm) | 80 |
| Baştan geniş raket (tek bölüm) | 50 |
| Güç süresi yükseltmesi (5 seviye) | 150, 300, 600, 1.000, 1.600 |
| Raket görünümü (renk ve şekil) | 300–1.500 |
| Top görünümü ve izi | 300–1.200 |
| Kırılma efekti (konfeti, cam, piksel, alev) | 500–2.000 |

**Ödüllü reklam** (yalnız oyuncu isterse):

| Nerede | Kazanç | Sınır |
| --- | --- | --- |
| Kaybedince | Raketin üstünde 10 topla devam | Bölüm başına 1 |
| Kazanınca | Bölüm altını 2 katı | Bölüm başına 1 |
| Günlük ödülde | Ödül 2 katı | Günde 1 |
| Mağazada | 50 altın | Günde 3 |

**Ara reklam:**

- İlk 10 bölümde hiç yok.
- Sonra en az 3 bölümde bir ve en az 4 dakika arayla.
- Yalnız bölüm sonunda çıkar, oyun ortasında asla.
- Ödüllü reklam izlendiyse sonraki 2 bölümde yok.
- Banner reklam yok.

Reklamlar LevelPlay üzerinden gelir. Yeni oyun için LevelPlay panelinde yeni uygulama ve yeni reklam birimleri açılır; RunTheForest'ın kodları kullanılmaz.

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
| Ana menü | OYNA (sıradaki bölüm), Dünyalar, Mağaza, Görevler, Günlük ödül, Ayarlar; altın sayacı |
| Dünya haritası | 30 bölüm düğümü, yıldızlar, kilitler, patron kasası simgesi; dünyalar arasında kaydırma |
| Bölüm öncesi | 3 yıldız hedefi, hazırlık gücü seçimi (+5 top, kalkan, geniş raket), BAŞLA |
| Oyun içi | Üstte TOP, KAYIP, KALAN TUĞLA ve duraklat; altında kasa ilerleme çubuğu; altta raket |
| Duraklatma | Devam, Yeniden başla, Ayarlar, Ana menü |
| Kazanma | Kasa açılışı, yıldızlar, topların altına dönüşmesi, "Reklam izle: 2× altın", Sonraki bölüm |
| Kaybetme | "Toplar bitti", kasanın yüzde kaçı açıldı; en üstte ve en büyük "Reklam izle: +10 top", Tekrar dene, Ana menü |
| Mağaza | Sekmeler: Güçler, Raketler, Toplar, Efektler; reklamla ücretsiz altın |
| Görevler | 3 günlük görev, başarımlar |
| Günlük ödül | 7 günlük seri kartları |
| Ayarlar | Ses, müzik, titreşim, dil, grafik kalitesi (otomatik), gizlilik politikası, emek verenler, sürüm |

"Yeniden başla" ve "Ana menü" bölümü bitirdiği için iki dokunuş ister: ilk dokunuşta düğme "Emin misin?" yazar. Telefonun geri tuşu açık pencereyi kapatır, oyun sırasında duraklatır. Uygulama arka plana geçince oyun durur ve kaydeder.

## Geri dönüş sebepleri ve kayıt

Oyuncu her gün kısa süre için geri gelsin diye dört sistem var; hepsi internetsiz çalışır.

- **Günlük ödül:** 7 günlük seri: 20, 30, 40, 50, 60, 80 altın; 7. gün 150 altın ve bir hazırlık gücü. Bir gün kaçarsa seri başa döner.
- **Günlük görevler:** Her gün 10 türden 3 görev seçilir. Örnek: 1.000 tuğla kır, 3 kasa aç, bir bölümü 200 topla bitir, 5 patlayan tuğla kır. Görev başına 30–70 altın; üçü bitince bir hazırlık gücü.
- **Başarımlar:** 30 kalıcı rozet, her biri bir kez 20–300 altın. Örnek: toplam 1 milyon tuğla, tek bölümde 1.000 top, bütün patron kasaları.
- **Günün Kasası:** Her gün herkes için aynı, tarihten üretilen özel bir bölüm. 10. bölümden sonra açılır; günde bir kez büyük altın ödülü verir.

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
| İstatistik | Bölüm başlama, kazanma, kaybetme, reklam olayları (Unity Analytics ya da Firebase) |

**Performans hedefleri** (Redmi Note 11 sınıfı telefonda):

| Ölçü | Hedef |
| --- | --- |
| Kare hızı | 1.000 topla sabit 60 kare/sn |
| Top hesabı | Kare başına en çok 4 ms |
| Çizim | Kare başına en çok 6 ms |
| Bellek | En çok 300 MB |
| APK boyutu | En çok 50 MB |
| Açılış | En çok 3 saniye |

**Otomatik test:** Bir "bot" oyuncu, raketi topların düşeceği yere götürerek her bölümü oynar. Her bölümün bitirilebildiği, ne kadar sürdüğü ve kaç topla bittiği ölçülür; 2 yıldız hedefleri bu ölçümden belirlenir. Ayrıca oyunun içinde, RunTheForest'taki gibi bir hız testi olur: telefonda kaç kare döndüğü ekranda okunur.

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
9. **150 bölüm.** 1.–5. dünyaların tamamı, bot testi, dengeleme. 6.–10. dünyalar yayından sonra aylık güncellemelerle.
10. **Yayın.**
    - &#91;Claude\] İkon, ekran görüntüleri, kısa video, mağaza metinleri.
    - &#91;Kadir\] Google Play hesabı, imza anahtarı, kapalı test (12 kişi, 14 gün), yayın.

Daha sonra iOS sürümü ve her ay yeni bir dünya.

## Kararlar ve riskler

Aşağıdaki kararlar 3 Aralık 2026'da verildi.

| Konu | Karar | Neden |
| --- | --- | --- |
| Oyunun adı | "Kasayı Kır" / "Break the Vault" | Aramada aynı adlı oyun çıkmadı; "Vault" geçen başka oyunlar var. Son kontrol yayın adımında yapılır |
| Satın alma | İlk sürümde yok. Yayından bir ay sonra istatistiğe göre tek seferlik "Reklamları kaldır" eklenebilir | Ödeme profili, vergi formu ve satın alma testi ilk yayını geciktirir; reklam zaten az |
| Kontrol | Raket ve ilk atışta nişan | Editörde oynandı, çalışıyor |
| İlk sürümdeki bölüm sayısı | 150 (5 dünya); 6.–10. dünyalar ayda bir güncellemeyle | Yayın hızlanır, beş aylık güncelleme takvimi hazır olur |
| Bulut kaydı | İlk sürümde yok. Kayıt dosyası sürüm numaralı tutulur, sonra Google Play Games kaydı eklenir | Giriş, ağ ve veri güvenliği formu ilk sürüme iş ekler |
| Izgara | 40 × 60 kalır; bölüm başına en çok 1.900 tuğla hücresi, zorluk sert tuğlalarla | Telefonda tuğla ~9 nokta genişlikte; daha sık ızgarada okunmaz |
| Unity sürümü | 6.6 ile başlandı, 6.7 LTS çıkınca geçilir | 6.6 kuruluydu; 6.7 LTS'ye en kısa geçiş 6.6'dan |

**Riskler:**

- **Benzer oyun çok.** Tuğla kırma türünde yüzlerce oyun var. Farkımız: kasa teması, top çoğalma şovu, kısa bölümler ve her dünyada yeni bir oyun kuralı.
- **Tekdüzelik.** Uzun süre aynı kurallar sıkıcı olabilir. Her dünyaya yeni tuğla, her 10. bölüme patron kasası koyarak çözülür.
- **Performans.** Çok topta yavaşlama riski var; 2. adımda telefonda ölçülür, tutmazsa üst sınır düşürülür.
- **Telif.** Referans videodaki kasa çizimi ve adı birebir kopyalanmaz; bütün bölümler bize ait çizimlerdir.
- **Reklam dengesi.** Az reklam az gelir demek. İstatistiklere bakılıp yayından sonra ayarlanır, oyuncuyu kaçıracak kadar artırılmaz.
