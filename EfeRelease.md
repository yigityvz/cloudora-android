# EfeRelease — Efe çalışma kopyası değişiklik kaydı

Efe'nin ayrı çalışma kopyasında (dal `efe-ses`, taban `main@072606c`) yapılan her işlemin kaydı. En yeni kayıt en üstte. Asıl `ClaudoraRelease.md` bu kopyada değiştirilmez.

---

## 2026-12-02 03:35 +03 — Son test, push, birleştirme isteği, APK ve masaüstü paketi
- **Kullanıcı:** "unity testlerini yap (ses gelmesin); projeden kovulduk, kalan kararları ekip verecek; sadece mekanikler çalışıyor mu, anlaşılabilir mi test et; çalışıyorsa cloudora-efe'ye merge isteği gönder; bütün dosyaları ve APK'yı masaüstüne 'efe test' adıyla koy ve ziple".
- **Testler (batch, ses yok):** tam EditMode 265 / 263 / 0 / 2. Oynanış kaydı 34/34 çözüldü, exception yok; 31 bölgenin hepsinde açılış cümlesi ve adım adım anlatım var (`Logs/SandboxPlaytest/oynanis.txt`).
- **Push:** `efe-sandbox` → `origin` `efe-test-alani` (kullanıcının açık isteğiyle; 91 LFS nesnesi yüklendi). `cloudora-efe` = `072606c`, yani dal çakışmasız ileri birleşir.
- **Birleştirme isteği:** PR #3 `efe-test-alani` → `cloudora-efe` (GitHub API, Git Credential Manager kimliğiyle).
- **APK:** `BuildDeviceQaApk` + `CLOUDORA_DEV_APP_ID=com.yigityvz.cloudora.efetest`, `CLOUDORA_DEV_PRODUCT_NAME="Cloudora Efe Test"` → `Builds/Android/Cloudora-Efe-Test.apk` (73.168.281 bayt, 0 hata, 5 uyarı). Derleme `ProjectSettings.asset`'te yalnızca satır sonu boşluğu değiştirdi; geri alındı. Kurulup oynanmadı.
- **Masaüstü:** `Cloudora_Efe_Test_2026-12-02` (Proje kopyası, git geçmişi dahil; Library/Logs/Temp/UserSettings/Builds hariç; `Assets` 498/498 dosya; APK hash eşit; OKUBENI.txt) ve aynı adla zip.
- **Belgeler:** GUNCEL_DURUM ve PROJE_HAFIZASI'ndaki "push edilmedi" ifadeleri düzeltildi; açık kararlar artık ekibin.

## 2026-12-02 02:45 +03 — Test Alanı Parti 4: bölge 29-31 (dal efe-sandbox; commit yerel, push yok)
- **Kullanıcı:** "unity çalıştır testleri yap sonra part 4 e geç"; ardından "tamamını bitir, loglamaları ve karşı tarafın Claude'unun okuyacağı dosyayı da eksiksiz tamamla".
- **Ön kontrol:** tam EditMode 256 / 254 / 0 / 2; batch Unity ayar dosyalarını değiştirmedi.
- **Mekanikler:** 29 Köylü Siparişleri, 30 Canlı Hava, 31 Ortak Gök. Test Alanı tamamlandı: 31 bölge, 155 bölüm (+ Canlı Hava'nın 20 hava varyantı).
- **Efe'nin kararları (soruldu, 2026-11-29):** sipariş = sıralı tek sipariş ([Yağmur, Yağmur, Güneş] önce 2 yağmur sonra 1 güneş; tamamlanınca bloklar tahtadan çıkar, sonraki sipariş gelir). Canlı Hava = aynı tahtayı dönüştür: Güneşli → güneşler buhar olur; Yağmurlu → içinde yağmur olan tüpler çisenti; Karlı → içinde kar olan tüpler kırağı; Rüzgârlı → üreticinin seçtiği 1-2 bağ. 20 varyantın her birinde hava çözümü değiştirmeli. Ortak Gök = birlikte kazanılır, sonuçta kim kaç tüp tamamladı gösterilir, kazanan seçilmez.
- **Efe'nin kararı (2026-12-02):** zor sipariş bölümleri 5 renk + 3 siparişte (10 tüp) çözücü 1 saatte bölüm bulamadı; "oynayan mantığını anlasın yeter, final product çıkarmıyoruz" → sipariş bölgesi en çok 4 renk, zorluk sipariş sayısından gelir.
- **Verdiğim kararlar:** sepet en sağdaki tüp, kaynak olamaz; bir siparişte en çok 3 hava (bilgi panelindeki 3 çipe sığsın); döküm siparişte sıradaki havalar kadar yapılır (kısmi döküm). Bağlı rüzgâr sepete ek hava göndermez. Canlı Hava'da hava, bölüm düğmesine basınca açılan seçim kartında seçilir; Sonraki Bölüm ve Yeniden Dene aynı havayla sürer. Canlı Hava en çok 4 renk (Karlı'da kırağı sayaçları durum sayısını büyütüyor). Ortak Gök'te oyuncu sayısı (2-4) aynı şekilde seçim kartında; sıra = (döküm hamlesi / 3) mod oyuncu, Geri Al sırayı da geri alır; bölümler en az 10 hamle (4 oyuncunun her birine sıra gelsin). `IWeatherSource` + `ManualWeatherSource`: ağ, konum, yeni paket yok.
- **Kural modeli:** yeni alanlar `Basket`, `Orders`, `Players`; yeni durum `OrderIndex`, `Scores`; durum anahtarında sipariş ilerlemesi, tur sırası (`Moves % (3 * oyuncu)`) ve oyuncu sayaçları. `SandboxRules.TurnMoves`, `CurrentPlayer`, `TurnMovesLeft`, `CurrentOrder`.
- **Üretici:** `GenerateOrders`, `GenerateCoop`, `GenerateLive` + `WithWeather`; "mekanik çözümü değiştiriyor mu" kontrolü `ChangesSolution` olarak ayrıldı (Canlı Hava'da mekaniksiz tahta = havasız temel tahta). Varyantlar `SandboxLevelDataExtra.Generated.cs` içinde `GeneratedLiveWeather[hava][bölüm]`.
- **Bölümler (en kısa çözüm, hamle):** Köylü Siparişleri 10, 10, 14, 13, 15 · Canlı Hava temel 8, 9, 10, 12, 12; Güneşli 7, 7, 9, 10, 10 · Yağmurlu 10, 11, 12, 13, 13 · Karlı 8, 9, 10, 12, 12 · Rüzgârlı 5, 8, 10, 10, 9 · Ortak Gök 11, 11, 11, 14, 15.
- **Görsel:** sepet rozeti (sepet simgesi); bilgi panelinde SİPARİŞ k/n + sıradaki havalar; sipariş tamamlanınca sepet bir an dolu görünüp parlar ve boşalır. Ortak Gök panelinde "n. OYUNCU" + oyuncu renginde kalan hamle çipleri, kural satırı "Sıra n. oyuncuda: k hamlen var" oyuncu renginde, sıra geçince tüpler o renkte parlar. Oyuncu renkleri turuncu, mavi, yeşil, pembe. Hava ve oyuncu seçim kartları büyük düğmeli (simge + kısa yazı), "Vazgeç" ile listeye döner.
- **Anlatım:** sipariş (yanlış renk reddi, kısmi teslim, sepetin boşalması), her hava için ayrı anlatım (Güneşli buhar, Yağmurlu çisenti, Karlı kırağı, Rüzgârlı bağ), Ortak Gök (3 hamle sonra sıra 2. oyuncuya geçer).
- **Hatalar ve düzeltmeler:** sepet bloğunda yerel değişken adı çakışması (CS0136) ve testte `Is.AnyOf` (bu NUnit'te yok) derleme hatası verdi, düzeltildi. Bir test tahtasını yanlış yazmıştım (`ab//b` 3 tüp), `ab///b` olarak düzeltildi; kural doğruydu. Üretim 2026-11-29'da bilgisayar kapatılacağı için durduruldu, 2026-12-02'de yeniden başlatıldı. Yeni ekran testinde liste yeniden kurulduktan sonra bir kare beklenmediği için eski düğmeler de bulunuyordu (Destroy kare sonunda); teste bir kare bekleme eklendi. Önizlemede görülen ve düzeltilen: "SİPARİŞ TAMAM" iki satıra bölünüyordu (etiket artık taşabilir); hava kartında simge yazıya değiyordu (yazı sağa kaydı); alt alta duran iki tüp arasındaki kavisli çizgi üstteki tüpün içinden geçiyordu, artık yandan dolaşıyor (bu, bölge 16 Sağanak'ın alt alta tüplerini de düzeltti; yalnızca çizim).
- **Testler:** `SandboxRulesBatch4Tests` 7 test; `SandboxLevelTests` (31 bölge, her havanın anlatımı, `LiveWeatherVariantsAreSolvableAndEachWeatherMatters`, Ortak Gök en az 10 hamle); `SandboxScreenTests.LiveWeatherAndCoopAskBeforeTheLevelStarts` (seçim kartı, karlı varyant, 3 oyuncu, Geri Al sırayı geri alır).
- **Doğrulama:** tam EditMode 265 / 263 / 0 / 2. Oynanış kaydı 34/34 oynanış çözüldü, exception yok (son üç küçük çizim düzeltmesinden önce alındı; onlar önizlemeyle kontrol edildi) (Canlı Hava dört havada ayrı oynandı). Önizlemeler `Logs/SandboxPreview/` ve `Logs/SandboxPlaytest/` incelendi.
- **Denenmeyen:** Play Mode'da elle oynama, APK, cihaz (telefonu ters çevirme ve aynı telefonda çok oyunculu kullanım gerçek cihazda denenmedi).

## 2026-11-29 17:12 +03 — Test Alanı Parti 3: bölge 25-28 (dal efe-sandbox; commit yerel, push yok)
- **Kullanıcı:** "unity çalıştır, testleri yap, problem varsa düzelt, yoksa part 3'e geç".
- **Ön kontrol:** tam EditMode 249 / 247 / 0 / 2; oynanış kaydı 24/24 çözüldü, logda exception yok. Düzeltilecek sorun çıkmadı.
- **Mekanikler:** 25 Jet Akımı, 26 Eğ, 27 Gün Dönümü, 28 Mevsim Takvimi.
- **Efe'nin kararları (soruldu):** Jet Akımı'nda yerler ve rozetler sabit, yalnızca içerik bir sağa kayar (her şey birlikte dönseydi bulmaca hiç değişmezdi). Mevsim Takvimi'nde önce "bekleyen dolu tüp hemen tamamlansın" seçildi; bu tanımla mekanik hiçbir çözümü değiştiremediği için bölüm üretilemedi, tekrar soruldu: sırası gelmemiş renk bir tüpü dolduramaz, son hava konmaz (tüp 3'te bekler).
- **Verdiğim kararlar:** Eğ ayrı hamle türü (from = -2), döküm sayacına girmez, Geri Al'a girer; tamamlanmış tüpler dönmez. Telefonu ters çevirmek: ivmeölçer y > 0,7 en az 0,3 sn (yeni Input System `Accelerometer`); ikinci eğme için önce düz tutulmalı (y < 0,3). Gün Dönümü: evre = (hamle / 5) mod 2; gece arka plan koyulaşır. Jet Akımı bölümlerinde sabit bir kuyu yeri, zorlarda ek bir kara bulut yeri var.
- **Kural modeli:** yeni alanlar `JetEvery`, `Tilts`, `DayEvery`, `Seasons`; yeni durum `TiltsLeft`, `SeasonIndex`, `SeasonDone`; durum anahtarında akım ve gün zamanlaması (`Moves % N`), kalan hak, mevsim sırası. Tamamlanma mevsim bölgesinde yalnızca kilitlenen tüp için geçerli.
- **Üretici:** artık yalnızca yeni bölgeleri üretir, eskileri olduğu gibi korur (hepsi için `-sandboxRegenerateAll`). "Mekanik devrede mi" kontrolü genişledi (senin "çözüm değişiyor ya da bozuluyor" tanımın): aynı çözüm mekaniksiz de geçiyorsa, mekaniksiz en kısa çözüm daha kısa olmalı ya da mekaniksiz en iyi çözüm mekanikli kurallarda geçmemeli.
- **Bölümler (en kısa çözüm, hamle):** Jet 7, 10, 12, 12, 17 · Eğ 8, 9, 11, 11, 12 · Gün Dönümü 12, 13, 11, 11, 14 (kolaylar ortadan uzun; sıralama zorluk seviyesine göre) · Mevsim 9, 9, 12, 15, 16.
- **Görsel:** bilgi paneli tüplerin altında: AKIM n; GÜNDÜZ/GECE n + güneş/ay; MEVSİM + sıradaki renkler. Eğ düğmesi kalan hakla ("Eğ (2)"). Jet kaymasında her tüpten yanındakine renkli damla. Mevsimi gelen tüp parlar.
- **Hatalar ve düzeltmeler:** oynanış test aracı Eğ hamlesini tüpe dokunma gibi gönderip `IndexOutOfRangeException` verdi; araç düğmeye basacak şekilde düzeltildi, `OnTubeClicked`'e tüp sınırı koruması eklendi. Genel bölüm testindeki "özel tüpe çözümde dokunulmalı" kontrolü yalnızca ilk 16 bölgeye uygulanır (HTML üreticisinin kuralı); 17+ bölgeleri "mekanik kapatılınca çözüm değişmeli" testi doğrular.
- **Testler:** `SandboxRulesBatch3Tests` 7 test (her anlatım adımı, jet'te yer sabitliği, eğme hakkı ve tamamlanmış tüp, gece güneş engeli, mevsim sırası ve kısmi döküm, anahtar ve kopya).
- **Doğrulama:** tam EditMode 256 / 254 / 0 / 2 (atlanan: elle ölçüm, elle çalıştırılan oynanış kaydı). Oynanış kaydı 28/28 çözüldü; 25-28 anlatım ve oyun görselleri incelendi (`Logs/SandboxPlaytest/b3-intro.png`, `b3-play.png`).
- **Denenmeyen:** elle oynama, APK, cihaz (telefonu ters çevirme gerçek cihazda denenmedi).

## 2026-11-28 18:04 +03 — Test Alanı Parti 2: bölge 21-24 (dal efe-sandbox; commit yerel, push yok)
- **Mekanikler:** 21 Termometre Bulutu, 22 Gökkuşağı Doğumu, 23 Şimşek Zinciri, 24 Nefes Alan Bulut.
- **Efe'nin kararları (soruldu):** gökkuşağı dökerken de joker (her rengin üstüne konur, her renk onun üstüne konur); şimşek komşu tüpteki kırağıyı tamamen kaldırır (mühür ve kara bulut gibi); nefes alan tüpe her renk konabilir (aynı renk ya da boş: +1, en çok 6; farklı renk: -1, en az 2; yükseklik altına inecekse hamle reddedilir).
- **Verdiğim kararlar:** Nefes Alan Bulut'ta kapasite önce değişir, sonra dökülür (yoksa aynı renk her konduğunda tüp büyüyeceği için hiç tamamlanamazdı). "En yüksek tamamlanmamış tüp" = en çok havası olan boş olmayan tüp, eşitlikte soldaki. Gökkuşağı çifti doğduğunda tamamlanmamış tüp yoksa çift yine harcanır. Tamamlanma tanımı genelleşti: tüp kapasitesi kadar dolu ve tek renk (gökkuşağı her rengin yerine geçer); ince bulut yine hiç tamamlanmaz.
- **Durum anahtarı ve Geri Al:** tüp kapasiteleri, şimşekle kalkan kırağı/kara bulut, doğmuş gökkuşağı çiftleri anahtarda ve `Clone`'da. Termometre durum taşımaz (yalnızca tüp içeriğine bakar).
- **Üretici:** rastgele tahta + mekanik + çözücü; mekanik kapatılınca aynı çözüm bozulmalı. Termometrede bazı yağmurlar kar olarak başlar; gökkuşağında bir renkten bir hava eksik, yerine tek başına yabancı bir hava; şimşekte her bölümde en az bir engel (mühür, kara bulut ya da kırağı); nefeste boş tüplerden biri (zorlarda ikisi) küçük kapasiteyle başlar.
- **Kendi kararım ve sorun:** Nefes Alan Bulut'ta 5 renkli tahtada çözücü bitmedi (her renk konabildiği için durum sayısı patlıyor; 30 dakikada tek bölüm çıkmadı). Bu bölgede en çok 4 renk var; zor bölümlerin zorluğu 2 nefes alan tüpten geliyor. Bu yüzden zor bölümler hamle olarak kısa: 9, 10, 11, 8, 9.
- **Bölümler (en kısa çözüm, hamle):** Termometre 9, 10, 9, 15, 18 · Gökkuşağı 8, 10, 10, 15, 16 · Şimşek 8, 9, 13, 16, 16 · Nefes 9, 10, 11, 8, 9. Bölge 17-20'nin bölümleri aynı tohumlarla aynı çıktı.
- **Görsel:** yeni simgeler termometre (sıcaklık +/-) ve nefes (kapasite); nefes alan tüpün camı kapasitesine göre yeniden çizilir; termometre, şimşek, gökkuşağı ve nefes olaylarında tüp parlar. Termometre ve Gökkuşağı kural cümleleri 3 satıra taştığı için kısaltıldı.
- **Testler:** `SandboxRulesBatch2Tests` 11 test (her anlatım adımı, soğuk termometre, gökkuşağı jokeri ve çift başına bir kez, şimşeğin kırağı/kara bulut kaldırması, nefesin daralması ve sınırları, anahtar ve kopya).
- **Doğrulama:** tam EditMode 249 / 247 / 0 / 2 (atlanan: elle ölçüm, elle çalıştırılan oynanış kaydı). Oynanış kaydı (`Logs/SandboxPlaytest/`): 24 bölgenin 24'ü çözüldü; 21-24 anlatım ve 1. bölüm görselleri incelendi.
- **Not:** `RunBatchExtra` her seferinde 17. bölgeden itibaren hepsini yeniden üretiyor; Nefes yüzünden şu an ~25 dakika sürüyor.
- **Denenmeyen:** elle oynama, APK, cihaz.

## 2026-11-28 12:56 +03 — Test Alanı oynanış denetimi: bölge 1-20 (commit yerel, push yok)
- **Kullanıcı:** Parti 2'den önce bütün mekaniklerde mantık hatası var mı, son kullanıcı gibi Unity'de test et; buhar anlaşılmıyor ve hep üstte başlıyor; anlatım ve uygulama 5 yaşındaki çocuktan 75 yaşındakine kadar anlaşılır olsun (zorluk bunun dışında).
- **Yöntem:** `Tests/Editor/SandboxPlaytestCapture.cs` (Explicit, elle çalıştırılır): Play Mode'da her bölgenin anlatımını izler, 1. bölümü tüplere dokunarak gerçek animasyonlarla çözer, her adımda görüntü alır (`Logs/SandboxPlaytest/`). 20 bölgenin 20'si çözüldü; görüntüler tek tek incelendi.
- **Bulunan hata:** tamamlanmış tüpe dokununca ana oyunun tüp görünümü seçimi göstermiyordu, ama Test Alanı tüpü seçili sayıyordu; sonraki dokunuşta tamamlanmış tüp habersizce boşalıyordu (uçuş animasyonu da yoktu).
- **Anlaşılırlık sorunları:** buhar baştan üstte, kum baştan altta; "yukarı çıkar/dibe çöker" hiç görünmüyordu. Başlangıçta tüpün ortasındaki prizma renklere değdiği halde değişmiyordu ("ilk değdiği" kuralıyla çelişki). Rozetler yazıydı (okuma bilmeyen anlamaz). Bağ/sağanak çizgileri aradaki tüplerin üstünden geçiyordu; sağanakta yön yoktu. Bağlı rüzgâr, sağanak ve yankı aktarımı anında oluyordu. Karma anlatımı yalnızca yazıydı.
- **Efe'nin kararları:** tamamlanmış tüp ana oyundaki gibi kilitli; buhar/kum görsel olarak yerine gider (kural değişmez); prizma hep en üstte başlar.
- **Kural:** tamamlanmış tüpten oyuncu, bağlı rüzgâr, sağanak, yankı ve boru hava alamaz. Prizma üreticide yalnızca tüp tepesine konur.
- **Yeniden üretim:** 100 bölüm yeni kurallarla yeniden üretildi; 8 bölüm değişti (Kum 5, Prizma 1-5, Birleşik Kaplar 2 ve 5), 92 bölüm aynı.
- **Görsel ve anlatım:** rozetlerde yazı yerine çizgi simge + sayı (`SandboxIcon`: kilit, kar tanesi, buz, şimşek, sağanak, kara bulut, hortum, damla, kuyu, ince, ayna, değirmen, zincir, boru, yankı); bağ ve sağanak çizgileri kavisli, sağanakta ok; bağlı rüzgâr/sağanak/yankı aktarımı havanın renginde kavis üstünden giden damla; bölüm başında buhar dipten yükselir, kum tepeden çöker; kum dökülünce kayarak iner; anlatımda dokunulacak tüpte halka; anlatım temposu yavaşladı (başlangıç 2,8 sn, adım 3,2 sn); Karma anlatımında 1. bölümün tahtası rozetleriyle görünür.
- **Testler:** `SandboxAuditTests` (kilit: oyuncu, boru, bağ, sağanak; prizma tepede). Kilide uyması için yankı zinciri testinin tahtası değişti (amaç aynı); anlatım testi Karma'da tahta bekliyor; ekran testleri açılış animasyonunu bekliyor (`IsBusy`).
- **Doğrulama:** tam EditMode 240 / 238 / 0 / 2 (atlanan: elle ölçüm, elle çalıştırılan oynanış kaydı). Oynanış kaydı yeniden: 20/20 çözüldü.
- **Denenmeyen:** elle oynama, APK, cihaz.

## 2026-11-28 10:58 +03 — Test Alanı Parti 1: bölge 17-20 (dal efe-sandbox; commit yerel, push yok)
- **Kullanıcı:** bölge 17-31 için 15 yeni mekanik, 4 partide; her parti sonunda dur ve onay al. Parti 1: Birleşik Kaplar, Erime Tepkimesi, Hava Durumu Bülteni, Yankı.
- **Efe'nin kararları (soruldu):** Bülten yerleştirmesi yalnızca uyumlu (boş ya da üstü aynı renk), dolu olmayan tüplere; yerleştirme 3 hamle sayacına girmez. Yankı yeni yankı doğurmaz. Erime için istisna: kar güneşin, yağmur ayın üstüne konabilir.
- **Kural (`SandboxRules`):** yeni alanlar `Pipes`, `Reaction`, `Queue`/`QueueEvery`, `Echo`/`EchoDelay`; yeni durum `QueueIndex`, `Pending`, `Echoes`. Yeni hamle türü: bülten yerleştirmesi (`from = -1`), `CanApply`/`Apply`. Çözücü yerleştirmeyi dallandırır. İlk 16 bölgenin davranışı aynı (eski 17 kural testi geçti, ilk 80 bölümün veri dosyası değişmedi).
- **Durum anahtarı:** Fırtına'da hamle sayısının anahtarda olmaması bilinçli ve doğru: BFS bir duruma hep en az hamleyle ilk ulaşır, Fırtına yalnızca üst sınırdır. Yeni mekaniklerde bu kısayol yok: bülten sırası, bekleyen hava, `Moves % QueueEvery` ve bekleyen yankılar (kalan hamleyle) anahtarda. Geri Al bütün ek durumu `Clone` ile geri alır (test edildi).
- **Verdiğim kararlar:** Birleşik Kaplar akışı denge olana kadar sürer, borular listedeki sırayla işlenir; borular komşu dolu tüplere konur; başlangıç dengede. Yankının tekrarı sade bir dökümdür: boru ve tepkime işler, sayaç ilerlemez; zamanı gelen birden çok yankı sırayla yapılır. Bültende uygun tüp yoksa "Hamle kalmadı".
- **Üretici (`SandboxLevelGeneratorExtra.cs`, çıktı `SandboxLevelDataExtra.Generated.cs`):** her bölüm çözücüyle doğrulanır; mekanik olayı en az bir kez olmalı ve mekanik kapatılınca aynı çözüm bozulmalı. Erime Tepkimesi senin talimatındaki gibi çözülmüş tahtadan geriye doğru üretilir (ters tepkime dahil). İlk denemem rastgele üretimdi; 20 dakikada bölüm çıkmadı, durdurup geriye üretime geçtim.
- **Bölümler (en kısa çözüm, hamle):** Birleşik Kaplar 8, 9, 12, 11, 13 · Erime Tepkimesi 7, 9, 9, 11, 11 · Bülten 9, 10, 12, 16, 17 (yerleştirmeler dahil) · Yankı 8, 8, 10, 12, 13.
- **Görsel:** boru tüplerin dibinde, akışta havanın renginde damla; bekleyen yankı soluk ok; bülten paneli (sıradaki 3 hava, sayaç) oyun ekranında tüplerin altında, anlatımda üstte; seçilebilir tüpler parlar; rozetler BORU, YANKI. Kural yazısı 3 satıra taştığı için Birleşik Kaplar ve Yankı cümleleri kısaltıldı.
- **Testler:** `SandboxRulesBatch1Tests` 11 test (her anlatım adımı, boru iki yön ve kapasite, tepkime yalnız iki çiftte, bülten bekleme ve kazanma koşulu, yankı sönme ve zincirsizlik, anahtar ve kopya). `SandboxLevelTests.NewMechanicsMatterInEveryLevel`. `SandboxScreenTests` düğme sayısı beklentisi sabit 80'den `bölge x 5`'e çevrildi (bölge eklendi).
- **Doğrulama:** tam EditMode 237 / 236 / 0 / 1 (atlanan: elle ölçüm). Önizleme: `Logs/SandboxPreview/play-{pipes,reaction,bulletin,echo}-{1,5}.png`, `intro-*.png`, birleşik `b1-play.png`, `b1-intro.png`.
- **Denenmeyen:** Play Mode'da elle oynama, APK, cihaz.

## 2026-11-27 03:04 +03 — Test Alanı: 16 bölge x 5 bölüm (dal efe-sandbox; commit yerel, push yok)
- **Kullanıcı:** Cloudora_v4.5.0_Sunum.html'deki özellikler; uygulama iki dalda (prod ve sandbox); sandbox'ta ana oyunun algoritmasına ve ilk 100 bölüme dokunmadan ana ekranda "Test Alanı" düğmesi, 16 mekanik için 5'er bölüm; kural dosyalarına tam uyum; gamedev-skills/awesome-gamedev-agent-skills reposunu kullan.
- **Dallar:** ses işi `50ada11` olarak commit'lendi; `efe-ses` → `efe-prod`; `efe-sandbox` aynı noktadan açıldı. Git kimliği yer tutucu (`Adın Soyadın`); push öncesi Efe'ye sorulacak, commit değiştirilmedi.
- **Kararlar (Efe):** prod = v4.1 + ses/müzik; görünüm ana oyunun tüpleri; her bölgede animasyonlu anlatım.
- **Gamedev reposu:** yerel kopya (23 Kasım) GitHub `c6ca6c4` ile aynı (yalnızca satır sonu farkı). Uygulanan: `puzzle` (saf veri model, her bölüm çözücüyle doğrulanır, önce öğret sonra sına), `level-design` (zorluk sırası), `unity-csharp-scripting` (.meta, batch test).
- **Kural modeli:** `Scripts/Sandbox/SandboxRules.cs`, HTML modelinin birebir aktarımı (Hortum karışımı HTML'deki sayısal kodlarla). 17 test: HTML'deki 15 anlatımın her adımı, çözücü, kopya bağımsızlığı. İlk koşuda 17/17.
- **Bölümler:** `Editor/Sandbox/SandboxLevelGenerator.cs` (HTML üreticisinin aktarımı; renk havuzu 0-5: Buz rengi oyunda yok, Gökkuşağı ana oyunda joker) → `SandboxLevelData.Generated.cs` (elle düzenlenmez). Zorluk sırası 0,0,1,2,2; tohum bölge*1000+1'den. En kısa çözümler: buhar 7-14, kara 6-15, kırağı 8-17, hortum 8-16, bağlı 8-15, karma 7-13, kum 6-13, prizma 8-14, çisenti 8-16, kuyu 8-16, mühür 7-13, ince 9-17, ayna 8-17, değirmen 7-15, fırtına 8-16, sağanak 7-13.
- **Görsel türler (ortak kod):** `WeatherType` +Steam, Sand, Prism; renk, sembol (buhar dalgası, kum saati, elmas), uçuş stili, tamamlama efekti (Prizma = Gökkuşağı efekti). Kum ve Prizma ana çözücünün 3 bitine sığmaz; ana 100 bölümde yoklar.
- **Ekran:** ana menüde mor "Test Alanı" düğmesi; 16 bölgelik liste; ana oyunun cam tüpleri ve uçuş animasyonu; rozetler (KİLİT + mühür rengi, KIRAĞI n, DONDU, FIRTINA n, SAĞANAK n, KARA, HORTUM, ÇİSENTİ, KUYU, İNCE, AYNA, DEĞİRMEN, BAĞLI), bağ ve damla çizgileri, Geri Al, Yeniden Dene (bedava), Nasıl Oynanır?, kazanma/kaybetme paneli (fırtına ve hamle kalmadı). İlerleme `PlayerPrefs cloudora.sandbox.*`; kayıt şeması 2, coin, can, reklam, analitik değişmedi.
- **Anlatım:** HTML'deki adımlar ve cümleler, kendi kendine oynar; yapılamayan hamle sallanır; döngü; "Anladım, Oynayalım!". Karma yalnızca yazı (HTML'deki gibi).
- **Doğrulama:** tam EditMode 225 / 224 / 0 / 1 (atlanan: elle ölçüm). Sonrasında yalnızca anlatım kartı boyu ve "Baştan" düğmesi kapsayıcısı değişti; Test Alanı + menü + ses testleri yeniden 29/29. Ekran önizlemesi `Editor/Sandbox/SandboxPreview.cs` → `Logs/SandboxPreview/` (13 görsel) incelendi.
- **Metin değişikliği:** Prizma anlatımı "Yıldızlı bloklar prizma." → "Elmas desenli bloklar prizma." (sembol elmas çizildi). Onay bekliyor.
- **Bildirilen tutarsızlıklar:** Karma metni "dördü birden" diyor, üretici en çok 3 mekanik seçiyor (kod esas alındı). Kum bölgesinde 3. bölüm 13 hamle, 4-5. bölümler 10 hamle (tüp çok, çözüm kısa).
- **Denenmeyen:** Play Mode'da elle oynama, APK, Android cihaz.

## 2026-11-27 01:35 +03 — Son hal masaüstüne klasör olarak kopyalandı
- **Kullanıcı:** "oyunun son halini masaüstüne klasörle".
- **Hedef:** masaüstünde `Cloudora_v4.1_ses-muzik_2026-11-27` (68 MB). Kopyalanan: proje dosyaları ve `.git` (dal `efe-ses`). Kopyalanmayan: `Library`, `Logs`, `Temp`, `UserSettings` (Unity bunları yeniden üretir).
- **Doğrulama:** `Assets` 454/454 dosya; 6 ses dosyasının hash'i eşit; `git status` kaynakla aynı; `verify_reference_snapshot.py` sonucu kaynakla aynı (3 CHANGED; LFS pointer veya eksik dosya yok).
- Kod, commit ve push yok.

## 2026-11-25 18:26 +03 — Adım 2: döngülü müzik ve Ayarlar'da ayrı ses bölümü (commit yok, push yok)
- **Kullanıcı:** "müzik ve ses efekti için ayarlara ayrı bölüm ekle ayrıca döngü halindeki şarkıyı da ekle".
- **Müzik:** `Resources/Audio/music_main.wav` ← arşivdeki `muzik_ana_dongu.wav` ("Gentle Drift", 105,43 sn, 48 kHz / 16 bit / stereo; hash eşit). İçe aktarma: Vorbis, kalite 0,7, akışla yükleme. Açılıştan itibaren menüde ve oyunda sürekli döner. Seviye 0,49; arşivdeki `onizleme_muzikle_birlikte.wav` içinde ölçülen müzik kazancı 0,486.
- **Ayarlar:** "Ses" satırı kalktı; yerine "SES" başlıklı bölümde iki anahtar geldi: "Müzik" (Arka plan müziği) ve "Ses Efektleri" (Oyun içi sesler). Titreşim ve Azaltılmış Hareket aynı, yalnızca aşağı kaydı. Kart yüksekliği 358 → 455.
- **Davranış:** müzik kapatılınca durur, açılınca baştan başlar. "Ses Efektleri" eski `soundEnabled` ayarını kullanır; kapalıysa kapalı kalır.
- **Kayıt:** şema 2 değişmedi. Müzik tercihi `PlayerPrefs` `cloudora.music` (varsayılan açık).
- **Kod:** `GameFeedbackService.cs`, `MainMenuController.cs`, `PuzzleController.cs` (yalnızca iki isteğe bağlı parametrenin bağlanması). Yeni test: `Tests/Editor/AudioSettingsTests.cs`.
- **Doğrulama:** EditMode (grafikli) 199 toplam / 198 geçti / 0 kaldı / 1 atlandı (elle ölçüm; `Logs/editmode2.xml`). Yeni 2 test: anahtarlar birbirinden bağımsız; müzik çalıyor, kapanıp açılıyor ve döngü sonundan başa dönüyor. Ayarlar ekranı 375x667 önizlemede görüldü, sığıyor.
- **Denenmeyen:** kulakla dinleme (müzik La bemol majör, efektler Do majör; arşiv notundaki olası ton çatışması), APK boyutu, Android cihaz.
- **Kendi hatam:** `DesignPreview.RunBatch` çağrısı `Resources/Design` altında 78 görselin `.meta` dosyasını yeniden yazdı; tamamı `git checkout` ile geri alındı, fark sıfır.
- **Oyuncu kaydı:** değişmedi; 18:08'de yedeklendi (Bölüm 12, 875 coin, 4 can).
## 2026-11-25 17:57 +03 — Adım 1: ilk 5 ses efekti eklendi (commit yok, push yok)
- **Kullanıcı:** "şimdi başka hiç bir şeyi değiştirmeden ses dosyalarını projeye ekle adım adım yap".
- **Kaynak:** Efe'nin ses arşivi, "Ses Deneme 2" efektleri (30 Ekim 2026, 48 kHz / 16 bit / stereo), her birinin 1 numaralı varyasyonu; dosyalar bayt bayt aynı, yalnızca adları değişti.
- **Eklenen (`Assets/_Cloudora/Resources/Audio/`):**
  - `sfx_select.wav` ← `arayuz_secim_1` (0,200 sn): hazne seçme
  - `sfx_move.wav` ← `arayuz_karistir_1` (0,365 sn): hamle bitişi ve Karıştır
  - `sfx_invalid.wav` ← `arayuz_gecersiz_1` (0,070 sn): geçersiz hamle
  - `sfx_solved.wav` ← `arayuz_bulut_tamam_1` (0,337 sn): hazne tamamlandı
  - `sfx_complete.wav` ← `arayuz_bolum_bitti_1` (1,085 sn): bölüm bitti
  - `.meta` dosyaları Unity üretimi; tek fark `preloadAudioData: 1` (ilk çalışta gecikme olmasın).
- **Kod:** yalnızca `GameFeedbackService.Awake` içine 5 `Resources.Load<AudioClip>` satırı. Sesleri çağıran yerler ve Ses ayarı zaten vardı; değişmedi.
- **Varsayım:** arşivde ayrı "hamle" sesi yok; çalkalanan su sesi (`karistir`) seçildi. Efe onayı bekliyor.
- **Eklenmeyen:** hava sesleri, müzik, buton dokunuşu, donma çözülmesi. Kodda yuvaları yok; ayrı adım ister.
- **Doğrulama:**
  - EditMode (grafikli): 197 toplam / 196 geçti / 0 kaldı / 1 atlandı (elle ölçüm). `Logs/editmode.xml`. Sonrasında yalnızca ses `.meta` ön yükleme değeri değişti.
  - Geçici kopyada Play Mode denetimi: 5 sesin 5'i yüklendi, sessiz değil ve çalıyor; 1/1 geçti. Test dosyası projeye eklenmedi.
  - `verify_reference_snapshot.py`: ekleme öncesi MATCH 482/482; sonrası CHANGED 1 (`GameFeedbackService.cs`), ADDED 11 (`Resources/Audio` ve `.meta`). Beklenen fark; `REFERANS_TABAN.json` değiştirilmedi.
  - Kulakla dinleme, APK ve Android cihaz denenmedi.
- **Kendi hatam:** geçici testin ilk koşusu kaldı; Türkçe kültürde `char.ToUpper('i')` = `İ` olduğu için metot bulunamadı. Ürün kodu değildi; `ToUpperInvariant` ile düzeldi.
- **Unity artığı:** içe aktarma `UniversalRenderPipelineGlobalSettings.asset` içindeki `rid` listesini boşalttı; geri alındı.
- **Oyuncu kaydı:** sıfırlanmadı; 17:27'de ve Play öncesinde yedeklendi (Bölüm 12, 875 coin, 4 can). Test aracı kayıt klasöründeki `TestResults.xml` dosyasının üzerine yazdı (oyun verisi değil).
