# Ball Heist: Google Play yayın dosyası

Play Console'a girilecek her şey burada. Görseller bu klasörde: `icon-512.png`, `feature-1024x500.png`, `play-en/` ve `play-tr/` (her birinde 5 ekran görüntüsü, 1080×1920).

## 1. Paket

| Alan | Değer |
| --- | --- |
| Paket adı | `com.kadir.ballheist` (bir kez yüklenince değişmez) |
| Sürüm | 1.0.0 (sürüm kodu 1) |
| Hedef API | 36 (Android 16); Google Play 31 Ağustos 2026'dan beri yeni uygulamalarda bunu istiyor |
| En düşük Android | 8.0 (API 26) |
| Mimariler | ARM64 + ARMv7 (AAB, cihaza göre bölünür) |
| Üretim | Unity → **Ball Heist → Google Play paketi (AAB) üret** → `Builds/BallHeist-1.0.0-1.aab` |

İmza: pencerede ilk kez "Anahtar oluştur" ile `Keys/ballheist-upload.keystore` oluşur. Bu bir **yükleme anahtarı**; Play Console'da "Play Uygulama İmzalama" açık kalır (varsayılan), asıl imzayı Google tutar. `Keys` klasörünü ve şifreyi parola yöneticisine ya da şifreli bir yedeğe koy. Kaybolursa Play Console'dan yükleme anahtarı sıfırlaması istenir (birkaç gün sürer).

Her yeni yüklemede sürüm kodunu bir artır (2, 3, ...).

## 2. Mağaza kaydı

Varsayılan dil **İngilizce (en-US)**, ek dil **Türkçe (tr-TR)**. Diğer 15 dil için mağaza metni sonra eklenebilir; oyunun kendisi zaten 17 dilde.

### İngilizce

**Uygulama adı (en çok 30):** Ball Heist: Brick Breaker

**Kısa açıklama (en çok 80):**
Launch one ball, multiply it into thousands and crack the golden vault!

**Tam açıklama:**

```
One ball goes in. Thousands come out.

Ball Heist is a brick breaker where every brick you hit turns into another ball. Aim your first shot, keep the balls alive with your paddle and watch the screen fill up with hundreds, then thousands of balls as they tear through the walls of the vault. Reach the gold in the middle and the vault bursts open.

• 150 hand-made levels across 5 worlds: the bank vault, the pirate chest, the pharaoh's tomb, the dragon's lair and the ninja dojo
• Up to thousands of balls on screen at once, smooth even on modest phones
• Special bricks: hard bricks, explosive bricks, multipliers, keys and locked doors, diamonds and ice
• Earn up to 3 stars per level: open the vault, open it with lots of balls, break every brick
• Power capsules: wide paddle, fireball, slow time and shield
• Boosters before each level, daily tasks, achievements, a daily reward and the Daily Vault
• Unlock new paddles, ball trails and break effects
• No account needed and you can play offline
• Available in 17 languages

Ball Heist is free to play and supported by ads. Rewarded ads are always your choice.

New worlds are on the way.
```

### Türkçe

**Uygulama adı:** Ball Heist: Kasayı Kır

**Kısa açıklama:**
Tek topla başla, binlerce topa böl, altın kasayı kır!

**Tam açıklama:**

```
Bir top girer, binlercesi çıkar.

Ball Heist'te vurduğun her tuğla yeni bir topa dönüşür. İlk atışı nişanla, raketinle topları ayakta tut ve ekranın yüzlerce, sonra binlerce topla dolmasını izle. Toplar kasanın duvarlarını delip ortadaki altına ulaşınca kasa patlayarak açılır.

• 5 dünyada 150 elle hazırlanmış bölüm: banka kasası, korsan sandığı, firavun mezarı, ejderha ini ve ninja dojosu
• Ekranda aynı anda binlerce top, sıradan telefonlarda bile akıcı
• Özel tuğlalar: sert tuğla, patlayan tuğla, çoğaltan, anahtar ve kilitli kapı, elmas ve buz
• Her bölümde 3 yıldız: kasayı aç, çok topla aç, bütün tuğlaları kır
• Güç kapsülleri: geniş raket, ateş topu, yavaş zaman ve kalkan
• Bölüm öncesi hazırlık güçleri, günlük görevler, başarımlar, günlük ödül ve Günün Kasası
• Yeni raketler, top izleri ve kırılma efektleri
• Hesap gerekmez, internetsiz de oynanır
• 17 dilde

Ball Heist ücretsizdir ve reklamlarla desteklenir. Ödüllü reklamları yalnız sen istersen izlersin.

Yeni dünyalar yolda.
```

### Diğer alanlar

| Alan | Değer |
| --- | --- |
| Uygulama mı oyun mu | Oyun |
| Kategori | Arcade (Atari) |
| Etiketler | Brick breaker, Casual, Arcade, Offline |
| E-posta | kadirbabaoglu@outlook.com |
| Web sitesi | boş bırakılabilir (app-ads.txt için gerekirse aşağıya bak) |
| Gizlilik politikası | https://kadirbabaoglu.github.io/Privacy-policy/ballheist/ |
| Uygulama simgesi | `icon-512.png` |
| Öne çıkan görsel | `feature-1024x500.png` |
| Telefon ekran görüntüleri | İngilizce kayıt: `play-en/01–05.png`, Türkçe kayıt: `play-tr/01–05.png` |

Not: Ekran görüntülerinin içindeki oyun yazıları İngilizce; Türkçe kayıttaki görsellerde yalnız başlıklar Türkçe. İstersen oyunu Türkçeye alıp aynı görüntüleri yeniden çekeriz (Unity: **Ball Heist → Mağaza görüntüleri**).

## 3. Uygulama içeriği (App content) cevapları

**Gizlilik politikası:** yukarıdaki adres.

**Reklamlar:** Evet, uygulamada reklam var.

**Uygulama erişimi:** Bütün işlevler özel erişim olmadan kullanılabilir (giriş yok).

**Hedef kitle ve içerik:** 13–15, 16–17 ve 18+. **13 yaş altını seçme.** 13 yaş altı seçilirse uygulama "Aileler" politikasına girer; bu durumda yalnız Google'ın aileler için onayladığı reklam ağları kullanılabilir ve LevelPlay ayarlarının değişmesi gerekir. Gizlilik metni de oyunun 13 yaş altına yönelik olmadığını söylüyor. "Uygulama çocukların ilgisini çekebilir mi" sorusuna dürüst cevap ver (çizgi film tarzı görseller yok, ama renkli bir oyun); Google gerekirse ek inceleme ister.

**İçerik derecelendirmesi (IARC anketi):** Kategori "Oyun". Şiddet, kan, korku, cinsellik, küfür, uyuşturucu, kumar: hayır. Kullanıcılar arası iletişim ya da içerik paylaşımı: hayır. Konum paylaşımı: hayır. Dijital ürün satın alma: hayır. Beklenen sonuç: PEGI 3 / ESRB Everyone. (Reklam olduğu kayıtta ayrıca gösterilir.)

**Haber uygulaması / sağlık / finans / devlet / COVID:** hayır.

**Veri güvenliği (Data safety):**

| Soru | Cevap |
| --- | --- |
| Uygulama gerekli veri türlerinden birini topluyor ya da paylaşıyor mu? | Evet |
| Toplanan bütün veriler aktarım sırasında şifreleniyor mu? | Evet |
| Kullanıcılar verilerinin silinmesini isteyebilir mi? | Evet (e-postayla; reklam kimliği telefon ayarlarından sıfırlanabilir) |

| Veri türü | Toplanıyor | Paylaşılıyor | Zorunlu mu | Amaç |
| --- | --- | --- | --- | --- |
| Konum → Yaklaşık konum (IP'den) | Evet | Evet | Zorunlu | Analiz; Dolandırıcılığı önleme, güvenlik ve uyumluluk; Reklam veya pazarlama |
| Uygulama etkinliği → Diğer işlemler (reklamlarla etkileşim) | Evet | Evet | Zorunlu | Analiz; Dolandırıcılığı önleme, güvenlik ve uyumluluk; Reklam veya pazarlama |
| Uygulama etkinliği → Uygulama etkileşimleri (bölüm istatistikleri) | Evet | Hayır | İsteğe bağlı (izin penceresi) | Analiz |
| Uygulama bilgisi ve performans → Tanılama | Evet | Hayır | Zorunlu | Analiz; Dolandırıcılığı önleme, güvenlik ve uyumluluk |
| Cihaz veya diğer kimlikler | Evet | Evet | Zorunlu | Analiz; Dolandırıcılığı önleme, güvenlik ve uyumluluk; Reklam veya pazarlama |

Kişisel bilgi (ad, e-posta, telefon), finans, sağlık, mesaj, fotoğraf, dosya, takvim, kişiler, web geçmişi: hayır. Satırlar LevelPlay'in Google için yayımladığı tablo ile oyunun kendi Unity Analytics olaylarından geliyor. LevelPlay'e bağlı ek reklam ağı açarsan (AdMob, Meta vb.) onun tablosunu da eklemek gerekir.

**Reklam kimliği beyanı:** Evet, uygulama reklam kimliğini kullanıyor; amaç Reklam veya pazarlama ve Analiz. (LevelPlay paketi `AD_ID` iznini kendisi ekler.)

## 4. app-ads.txt

LevelPlay, reklam gelirinin tam açılması için geliştirici web sitesinin kökünde bir `app-ads.txt` ister. İçeriği LevelPlay panelinde (Setup → app-ads.txt) hazır verilir. GitHub'da `kadirbabaoglu.github.io` adlı bir depo açıp dosyayı köküne koyarsan adres `https://kadirbabaoglu.github.io/app-ads.txt` olur; Play Console'da "Web sitesi" alanına `https://kadirbabaoglu.github.io` yaz. İlk yayın için zorunlu değil, ama birkaç hafta içinde yapılmalı.

## 5. Yayın sırası

1. Play Console hesabı (25 $ bir kerelik, kimlik doğrulaması birkaç gün sürebilir).
2. **Uygulama oluştur:** ad "Ball Heist: Brick Breaker", varsayılan dil İngilizce, Oyun, Ücretsiz.
3. Uygulama içeriği formlarını (3. bölüm) ve mağaza kaydını (2. bölüm) doldur.
4. Unity'de AAB üret, **Test → Dahili test**e yükle, kendi telefonuna Play'den kur ve bir tur dene (reklam, istatistik, dil, kayıt).
5. **Kapalı test**: en az 12 test kullanıcısının Gmail adresiyle bir liste oluştur, aynı AAB'yi kapalı teste yükle, katılım bağlantısını paylaş. 2023 sonrası açılan kişisel hesaplarda üretim izni için en az 12 kişinin son 14 gün kesintisiz katılmış olması gerekiyor. Herkes bağlantıdan katılıp Play'den kurmalı (APK dosyasıyla kurulan sayılmaz).
6. 14 gün sonra **Üretim erişimi için başvur** (test süreciyle ilgili birkaç soru sorulur), onaylanınca üretime yükle ve incelemeye gönder.

Kapalı test sırasında gelen istatistik ve geri bildirimle 9. adımın (bölüm dengeleme) son ayarları yapılabilir; her yeni sürümde sürüm kodunu artırıp kapalı teste yüklemek yeterli.
