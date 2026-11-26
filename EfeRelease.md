# EfeRelease — Efe çalışma kopyası değişiklik kaydı

Efe'nin ayrı çalışma kopyasında (dal `efe-ses`, taban `main@072606c`) yapılan her işlemin kaydı. En yeni kayıt en üstte. Asıl `ClaudoraRelease.md` bu kopyada değiştirilmez.

---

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
