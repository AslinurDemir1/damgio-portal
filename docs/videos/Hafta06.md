# Hafta 06 — Video Kayıt Senaryosu ve Konuşma Metni

**Dosya:** `Hafta06_Damgio.mp4` · **Hedef Süre:** 5:00 – 6:00 dk  
**Lider / Sunan:** Zehra Vural *(W6–9 liderliğinin ilk haftası)*

---

## 🎬 Video Öncesi Hazırlık

1. **JWT anahtarı:** `cd src/Damgio.Web && dotnet user-secrets set "Jwt:SigningKey" "<en-az-32-karakter>"` (README §2b).
2. **Uygulamayı çalıştır:** `dotnet run --project src/Damgio.Web`.
3. **Tarayıcı sekmeleri:**
   - **Sekme 1:** `/swagger` (henüz Authorize yapılmamış).
   - **Sekme 2:** `/Desk` — `kasiyer@damgio.com` ile giriş yapılmış.
   - **Sekme 3 (gizli pencere):** `/s/kadikoy-damgio-cafe` — `musteri@damgio.com` ile giriş yapılmış.
4. **Terminal:** `dotnet test` için hazır.

---

## 🎙️ Sahne Sahne Çekim ve Konuşma Rehberi

### [00:00 – 00:40] Giriş
* **Ekranda:** Ana sayfa, `docs/tasks/Hafta06.md`.
* **Konuşma:**
> *"Merhaba hocam, ben Zehra Vural. Damgio Portal'ın 6. hafta videosundayız; bu haftadan itibaren proje liderliğini ben üstlendim. Plan belgemizdeki 6. hafta maddeleri olan damga olay geçmişi, kasiyer yetki kısıtları ve validasyon sertleştirmeyi; ayrıca 5. haftadan devralınan Web API JWT kimlik doğrulamasını tamamladık."*

### [00:40 – 02:10] JWT ile Web API
* **Ne yapılacak:**
  1. Swagger'da token olmadan `GET /api/v1/StampCards` → `401` ve JSON hata gövdesini göster.
  2. `POST /api/v1/auth/token` → `admin@damgio.com` / `Admin123*` → dönen `accessToken`, `expiresAt`, `roles`.
  3. **Authorize** düğmesine token'ı yapıştır → aynı istek `200`.
  4. Yanlış şifre ile `401`; birkaç yanlış denemeden sonra `429 RATE_LIMITED` (hesap kilidi).
* **Konuşma:**
> *"Karar D05 gereği web arayüzü çerez, Web API ise JWT Bearer kullanıyor. İstekte Bearer başlığı varsa JWT, yoksa web çerezi doğrulanıyor; böylece hem iOS uygulaması hem mobil tarayıcı aynı API'yi kullanabiliyor. İmza anahtarı Karar D10 gereği repoda değil, user-secrets içinde. İncelemede StampCards API'sinin hiç korunmadığını fark ettik; artık yalnızca Admin rolü erişebiliyor."*

### [02:10 – 03:40] Kasiyer Yetki Kısıtları
* **Ne yapılacak:**
  1. `/Desk`'te "Demo Müşteri" ara → **1 Damga Bas** → soğuma uyarısı ve pasif buton.
  2. Swagger'da kasiyer token'ı ile aynı karta `POST /api/v1/desk/shops/1/cards/{id}/stamp` → `429 COOLDOWN`.
  3. Kasiyerin üyesi olmadığı bir işletme ID'si ile → `403`.
* **Konuşma:**
> *"Kasiyer yalnızca atandığı şubede işlem yapabiliyor, kendi kartına damga basamıyor ve manuel damgada da Karar D07'deki soğuma süresi geçerli. Damga işlemleri kart satırını veritabanında kilitlediği için çift tıklama ya da iki kasanın aynı anda basması çift damgaya yol açmıyor. Bu kurallar hem web kasiyer ekranında hem de iOS için yazdığımız kasiyer API'sinde aynı servisten geliyor."*

### [03:40 – 04:50] StampEvents Geçmişi
* **Ne yapılacak:**
  1. Kasiyer kartında **İşlem Geçmişi** → tür filtresi, personel adı, NFC cihaz adı, sayfalama.
  2. Müşteri sekmesinde **Tüm geçmişi gör →** → `/s/kadikoy-damgio-cafe/history`.
  3. Swagger: `GET /api/v1/me/cards/{id}/events` (müşteri token'ı).
* **Konuşma:**
> *"Her damga, kazanılan ve kullanılan ödül StampEvents tablosunda tutuluyordu; bu hafta bunları görünür yaptık. Kasiyer kimin, hangi cihazla işlem yaptığını görüyor; müşteri ise yalnızca kendi kartının geçmişini görüyor. Başka bir müşterinin kartını isterse 404 alıyor."*

### [04:50 – 05:40] Validasyon, Testler ve Kapanış
* **Ne yapılacak:** Swagger'da eksik alanlı `auth/token` → `VALIDATION` + `details`; terminalde `dotnet test`.
* **Konuşma:**
> *"Bütün API'lerde doğrulama hataları artık aynı biçimde, alan bazlı Türkçe mesajlarla dönüyor. OpenAPI sözleşmesini de güncelledik; iOS tarafı bu dosyadan istemci üretiyor. 7. haftada yönetici panelinin tamamlanması ve rapor ekranlarına geçiyoruz. Teşekkürler."*
