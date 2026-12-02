# Test Alanı — uygulama planı (dal `efe-sandbox`)

Kaynak: Efe'nin `Cloudora_v4.5.0_Sunum.html` dosyası (kural modeli, bölüm üretici ve 15 mekanik anlatımı).
İstek (2026-11-27, Efe): ana oyunun algoritmasına ve ilk 100 bölümüne dokunmadan, ana ekrana "Test Alanı" düğmesi; 16 bölge × 5 bölüm.

## Dallar

| Dal | İçerik |
|---|---|
| `efe-prod` | v4.1 + ses efektleri + döngülü müzik + Ayarlar'da SES bölümü. Final ürün. |
| `efe-sandbox` | `efe-prod` + Test Alanı. Mekanikler burada denenir; beğenilenler sonra tek tek `efe-prod`'a taşınır. |

## Kararlar (Efe, 2026-11-27)

- Prod tabanı: v4.1 + ses/müzik.
- Görünüm: ana oyunun cam tüpleri, sıvısı ve uçuş animasyonları. Bu yüzden `WeatherType` listesine Buhar, Kum, Prizma eklenir (yalnızca bu dalda).
- Her bölgenin başında animasyonlu anlatım.

## 16 bölge

HTML'deki 16 bölge: 15 mekanik + Karma.

1. Sıcak Buhar · 2. Kara Bulut · 3. Kırağı · 4. Hortum · 5. Çift Yönlü Rüzgâr · 6. Karma
7. Kum Fırtınası · 8. Prizma Damla · 9. Çisenti Bulutu · 10. Yağmur Kuyusu · 11. Mühürlü Bulut
12. İnce Bulut · 13. Ayna Bulut · 14. Değirmen Bulutu · 15. Fırtına Sayacı · 16. Sağanak

Her bölge 5 bölüm, sıra Kolay → Çok Zor. Toplam 80 bölüm.

## Ana oyunla sınır

- `PuzzleController`, `PuzzleSolver`, `V41LevelBuilder`, `V3LevelData.Generated.cs`, ekonomi, can, kayıt şeması 2: değişmez.
- Test Alanı kendi kural modelini (`Scripts/Sandbox/SandboxRules.cs`) ve kendi çözücüsünü kullanır. Kurallar HTML'deki modelin birebir aktarımıdır.
- Test Alanı ilerlemesi ayrı tutulur (`PlayerPrefs`, `cloudora.sandbox.*`). Coin, can, reklam ve analitik yok. "Yeniden Dene" bedava.
- Ana oyunun ortak görünüm kodu yalnızca yeni türleri çizecek kadar genişletilir: `WeatherType`, `CloudContainerView.GetColor`, `WeatherGlyph`, `WeatherMotionLibrary`, `VesselCompletionFlourish`.
- Kum (8) ve Prizma (9), ana çözücünün 3 bitlik tür kodlamasına sığmaz. Ana 100 bölümde bu türler yoktur; ana çözücüye hiç verilmez.

## Fazlar

1. **Kural modeli ve çözücü** — `SandboxRules` (saf C#). Testler önce: HTML'deki 15 anlatımın her adımı birebir aynı sonucu vermeli (yapılamayan hamle reddedilir, yapılan hamle anlatılan durumu üretir).
2. **Bölümler** — HTML üreticisinin aktarımı; Editor batch ile sabit tohumlardan 80 bölüm üretilip veri dosyasına yazılır. Testler: her bölüm çözülebilir, mekanik çözümde gerçekten devrede, başlangıçta tamamlanmış tüp yok.
3. **Görsel türler** — Buhar, Kum, Prizma için renk, sembol, uçuş ve tamamlama efekti.
4. **Test Alanı ekranı** — ana menü düğmesi, 16 bölgelik liste, oyun ekranı (ana oyunun tüpleri), rozetler ve bağ çizgileri, Geri Al, Yeniden Dene, kazanma/kaybetme paneli, sonraki bölüm.
5. **Animasyonlu anlatım** — HTML'deki adımlar ve cümleler; "Anladım, Oynayalım!" ile kapanır; duraklat menüsünden tekrar izlenir.
6. **Doğrulama** — tam EditMode testleri, ekran önizlemeleri, `EfeRelease.md` kaydı, yerel commit (push Efe'nin onayıyla).

## Durum (2026-12-02 02:45 +03)

31 bölge × 5 bölüm tamam (bölge 1-16 HTML, 17-31 Efe'nin listesi; Canlı Hava'da ayrıca 4 hava × 5 varyant). EditMode 265 / 263 / 0 / 2. Play Mode'da elle oynama, APK ve cihaz testi Efe'de; yapılmadı.

İlk 16 bölge (2026-11-27 03:04 +03): Faz 1–5 tamam, Faz 6 doğrulama EditMode 225 / 224 / 0 / 1.

## Bölge 17–31 (Efe, 2026-11-28)

15 yeni mekanik, her biri 5 bölüm, 4 partide. Her parti: kural testleri → kural ve çözücü → üretici ve 5 bölüm → katalog ve anlatım → rozet ve görsel → önizleme → kayıt → yerel commit → Efe'nin onayı.

- Ek durum taşıyan her mekanik bu durumu çözücünün durum anahtarına ekler; Geri Al bütün ek durumu geri alır.
- Bölümler `SandboxLevelDataExtra.Generated.cs` dosyasına yazılır (`SandboxLevelGenerator.RunBatchExtra`); ilk 16 bölgenin verisi değişmez.
- Mekanik kapatılınca aynı çözüm bozulmalı (`MechanicMatters`); bozulmuyorsa bölüm alınmaz.
- Ağ, konum izni ve yeni paket yok.

| Parti | Bölgeler | Durum |
|---|---|---|
| 1 | 17 Birleşik Kaplar, 18 Erime Tepkimesi, 19 Hava Durumu Bülteni, 20 Yankı | tamam (2026-11-28 10:58 +03); EditMode 237 / 236 / 0 / 1 |
| 2 | 21 Termometre Bulutu, 22 Gökkuşağı Doğumu, 23 Şimşek Zinciri, 24 Nefes Alan Bulut | tamam (2026-11-28 18:04 +03); EditMode 249 / 247 / 0 / 2 |
| 3 | 25 Jet Akımı, 26 Eğ, 27 Gün Dönümü, 28 Mevsim Takvimi | tamam (2026-11-29 17:12 +03); EditMode 256 / 254 / 0 / 2 |
| 4 | 29 Köylü Siparişleri, 30 Canlı Hava, 31 Ortak Gök | tamam (2026-12-02 02:45 +03); EditMode 265 / 263 / 0 / 2 |

Parti 1 kararları (Efe): bülten yalnızca uyumlu tüplere, yerleştirme sayaca girmez; yankı yeni yankı doğurmaz; erime için kar güneşin, yağmur ayın üstüne konabilir.

Parti 2 kararları (Efe): gökkuşağı dökerken de joker; şimşek komşudaki kırağıyı tamamen kaldırır; nefes alan tüpe her renk konabilir (aynı +1 en çok 6, farklı -1 en az 2). Nefes Alan Bulut'ta kapasite önce değişir; bu bölgede en çok 4 renk.

Parti 3 kararları (Efe): Jet Akımı'nda yerler/rozetler sabit, içerik kayar; Mevsim Takvimi'nde sırası gelmemiş renk tüpü dolduramaz (son hava konmaz). Üretici yalnızca yeni bölgeleri üretir (`-sandboxRegenerateAll` ile hepsi).

Parti 4 kararları (Efe): sipariş sıralı tek dizi, tamamlanınca bloklar tahtadan çıkar; sipariş bölgesi en çok 4 renk (2026-12-02). Canlı Hava aynı tahtayı dönüştürür (Güneşli buhar, Yağmurlu çisenti, Karlı kırağı, Rüzgârlı bağ), 20 varyantın her birinde hava çözümü değiştirir; hava `IWeatherSource` ile elle seçilir. Ortak Gök birlikte kazanılır, 2-4 oyuncu, 3'er hamle, sıra Geri Al ile döner.

Oynanış denetimi (2026-11-28 12:56 +03, bölge 1-20, Efe'nin kararları): tamamlanmış tüp kilitli (oyuncu, bağ, sağanak, yankı, boru); buhar/kum bölüm başında görsel olarak yerine gider; prizma hep tüp tepesinde başlar. Rozetlerde yazı yerine simge + sayı. Denetim aracı: `Tests/Editor/SandboxPlaytestCapture.cs` (Explicit). EditMode 240 / 238 / 0 / 2.

## HTML'de görülen tutarsızlıklar

- Karma metni "159–160 dördü birden" diyor; üretici kodu en fazla 3 mekanik seçiyor. Kod esas alınır.
- HTML'deki Kırağı anlatım tahtasında 6 tüpün dördü tek elemanlı; kapasite 4 ile uyumlu, sorun yok.
