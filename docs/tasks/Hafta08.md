# Hafta 08 — Görevler (7 – 13 Aralık 2026)

**Lider:** Zehra Vural *(6–9. haftalar)*  
**Video:** `Hafta08_Damgio.mp4` → Drive

---

## 8. Hafta Hedefi
Plan belgesindeki 8. hafta maddeleri: **uçtan uca test**, **mobil tarayıcı uyumu**, **hata mesajları**, **performans ve kod temizliği**.
23 Aralık'taki 2. gösterimden önce uygulamanın her akışının gerçekten çalıştığını kanıtlamak ve kullanıcıya görünen her hatayı Türkçe ve anlaşılır yapmak.

| Plan maddesi | Sorumlu |
|---|---|
| Uçtan uca test | Zehra |
| Hata mesajları | Zehra |
| Mobil tarayıcı uyumu | Aslınur |
| Performans ve kod temizliği | Aslınur |

---

## Zehra — Uçtan Uca Test ve Hata Mesajları

Branch: `zehra/week8` → PR → Aslınur review eder (D11: merge commit).

- [x] **Uçtan uca test altyapısı** (`tests/Damgio.Tests/EndToEnd/`):
  - `WebApplicationFactory<Program>` ile uygulamanın tamamı (middleware, MVC, API, Identity, EF Core) gerçek PostgreSQL üzerinde çalışır.
  - Her çalıştırmada geçici `damgio_e2e_<guid>` veritabanı: migration + seed, sonda silinir. Testler kendi işletme / kullanıcılarını oluşturur, birbirini etkilemez.
  - Bağlantı: `DAMGIO_E2E_CONNECTION` ya da `ConnectionStrings__Default` (CI'da hazır). Yoksa testler *atlandı* görünür (README §5).
- [x] **API senaryoları** (`ApiEndToEndTests.cs`):
  - Tam sadakat döngüsü: NFC dokunuşu → kasiyer arama → damga → ödül (D08) → ödül kullanımı → ikinci kullanım reddi → müşteri kartı ve geçmişi.
  - Soğuma süresi (D07): ikinci dokunuş ve kasiyer damgası `COOLDOWN`, damga sayısı değişmez.
  - Yetki: token yok (401), müşteri kasiyer API'si (403), başka şubenin kasiyeri (403), başkasının kart geçmişi (404), yanlış NFC anahtarı.
  - Hata gövdeleri: yanlış şifre, eksik alan (alan detaylı `VALIDATION`), bozuk JSON, bilinmeyen adres, yanlış HTTP yöntemi.
- [x] **Web senaryoları** (`WebEndToEndTests.cs`):
  - Gerçek giriş formu (antiforgery token ile), korumalı sayfaların girişe yönlendirmesi.
  - Müşteri: kart sayfası, geçmiş, tokmak bağlantısı; admin / kasiyer sayfalarına erişemez.
  - Admin: tüm panel sayfaları ve iki CSV açılır. Kasiyer: kasa paneli ve arama açılır, admin paneli açılmaz.
  - Türkçe 404 sayfası, hata sayfası, giriş ve kayıt hataları.
- [x] **Hata mesajları:**
  - API: yakalanmamış hata artık HTML/boş değil, `INTERNAL` JSON + hata kodu (istisna detayı sızmaz). Bilinmeyen adres `NOT_FOUND`, yanlış yöntem `METHOD_NOT_ALLOWED`, yanlış içerik tipi `VALIDATION`. Yeni kodlar ENGINEERING §5'te.
  - Web: 404 / 400 / 405 … için Türkçe, mobil uyumlu hata sayfası (`/hata/{kod}`); 500 sayfası Türkçeleştirildi (eski İngilizce şablon kaldırıldı).
  - Identity hataları Türkçe (`TurkishIdentityErrorDescriber`): kayıtta "Passwords must have…" yerine "Şifre en az bir rakam içermelidir." vb.
  - Girişte kilitli hesap için ayrı mesaj (önceden "şifre hatalı" diyordu).
  - Hata düzeltme: olmayan işletme adresi (`/s/olmayan`) 200 dönüyordu → 404.
- [x] **Birim testleri:** `Week8Tests.cs` (hata sayfası metinleri, API hata eşlemesi, Türkçe Identity hataları).
- [x] **Yerelde doğrulama:** `dotnet build` + `DAMGIO_E2E_CONNECTION=… dotnet test` → tüm testler geçer, hiçbiri atlanmaz.
- [ ] **iOS kasiyer ekranı → `/api/v1/desk/...`** (damgio-ios, 6. haftadan devreden).

## Aslınur — Mobil Tarayıcı Uyumu, Performans ve Kod Temizliği

Branch: `aslinur` (ya da `aslinur/week8`) → PR → Zehra review eder.

**Mobil tarayıcı uyumu**
- [ ] *(375 px cihaz modunda doğrulandı; gerçek telefonda denenmedi)* iPhone Safari ve Android Chrome'da (ya da tarayıcının cihaz modu, 375 px genişlik) şu sayfaları gez: `/s/{slug}`, `/s/{slug}/history`, `/Account/Login`, `/Account/Register`, `/Desk`, `/Desk/History/{id}`, `/hata/404`.
- [x] Yatay kayma olmasın: geniş tablolar (`/Admin/Reports`, `/Admin/Summary`, `/Users`, `/Shops`, `/Desk/History`) `table-responsive` içinde.
- [x] Dokunma hedefleri en az ~44 px (kasa panelindeki Damga / Ödül düğmeleri, sayfalama).
- [x] Formlarda doğru klavye: telefon `type="tel"`, e-posta `type="email"`, `autocomplete` alanları.
- [x] Menü: `navbar-expand-sm` küçük tablette sıkışıyor mu kontrol et; menüdeki "Hafta 4" rozetini kaldır.
- [x] Bulgular `docs/ENGINEERING.md` iş günlüğüne.

**Performans**
- [x] Salt okunur sorgularda `AsNoTracking()` eksik olanları tamamla (özellikle `CustomerCardController`, `CustomerController`, `ProgramsController`).
- [x] Admin rapor / özet sayfalarında N+1 sorgu var mı bak (`dotnet run` logunda EF SQL sayısı).
- [x] Sık filtrelenen alanlar için indeks gerekip gerekmediğini değerlendir (`StampEvents.CreatedAt`, `StampEvents.Type`); gerekirse migration.
- [x] `AddResponseCompression` + statik dosyalar için önbellek başlıkları.

**Kod temizliği**
- [x] `CustomerController.Tap` (API) damga mantığını kendi içinde tekrar ediyor: `StampRules` + satır kilidi (`DeskService` gibi) kullanmıyor → ortak kurala taşı (D07/D08 tek yerde).
- [x] Kullanılmayan şablon kodu: `HomeController.Privacy` + `Views/Home/Privacy.cshtml`.
- [x] Derleme uyarılarını sıfırla, `dotnet format`.

---

## Hafta Sonu Kabul Kriterleri

1. `DAMGIO_E2E_CONNECTION` tanımlıyken `dotnet test` hatasız geçer, uçtan uca testler *atlanmaz*; CI yeşil.
2. `/olmayan-sayfa` → Türkçe "Sayfa bulunamadı" sayfası, HTTP 404.
3. `GET /api/v1/olmayan` → `{"code":"NOT_FOUND",…}` JSON; yanlış yöntemle istek (`GET /api/v1/auth/token`) de JSON hata döner.
4. Kayıt formunda var olan e-posta → Türkçe "zaten" mesajı.
5. Kilitli hesapla girişte "Hesabınız kilitli" mesajı.
6. `/s/olmayan-kafe` → "İşletme Bulunamadı", HTTP 404.
7. (Aslınur) Telefonda `/s/{slug}` ve `/Desk` yatay kaymadan kullanılabilir; tablolar kayar, sayfa kaymaz.
8. (Aslınur) `CustomerController.Tap` ve kasa damgası aynı kural sınıfını kullanır.
