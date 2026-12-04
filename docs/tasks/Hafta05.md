# Hafta 05 — Görevler (16–22 Kasım 2026)

**Lider:** Aslınur Demir *(1–5. Hafta liderliğinin son haftası; 6. haftadan itibaren liderlik Zehra Vural'a devredilir)*  
**Video:** `Hafta05_Damgio.mp4` → Drive

---

## 5. Hafta Hedefi
Admin yönetim panelinin canlı metrikler, işletme bazlı raporlama, CSV dışa aktarma ve NFC sayaç cihaz ("tokmak") yönetimiyle tamamlanması; Kasiyer Paneli (`/Desk`) şube yetki güvenliğinin ve arama deneyiminin güçlendirilmesi; Web API için JWT kimlik doğrulamanın (`POST /api/v1/auth/token`) tamamlanıp 6. hafta liderlik devrinin yapılması.

---

## Aslınur — Admin Metrik/Raporlama, NFC Cihaz Yönetimi ve Kasa Güvenliği

Branch: `aslinur` → PR → Zehra review eder (D11: merge commit).

- [x] **NFC Sayaç Cihazı ("Tokmak") Yönetimi (`Damgio.Web/Controllers/DevicesController.cs` & `Views/Devices/`):**
  - `GET /Devices`: Tüm NFC cihazlarını işletme, program, SHA-256 özet önizlemesi, okutma sayısı, aktiflik ve anahtar yenileme (`RotatedAt`) bilgisiyle listeleme.
  - `GET/POST /Devices/Create`: İşletme ve program seçerek yeni NFC cihazı oluşturma; kriptografik rastgele anahtar üretimi (`DeviceKeyHelper.GenerateRandomKey`) veya özel anahtar girişi.
  - Karar D09: Veritabanına yalnızca SHA-256 özeti (`KeyHash`) kaydedilir; düz anahtar ve tam NTAG URL'si (`/s/{slug}/tap?k=...`) oluşturma/yenileme sonrasında tek seferlik kopyalanabilir kartta gösterilir.
  - `POST /Devices/RotateKey`: Mevcut cihaz anahtarını yenileme (`RotatedAt` güncellemesi) ve eski NFC etiketini geçersiz kılma.
  - `POST /Devices/ToggleStatus` & `POST /Devices/Delete`: Cihazı aktif/pasif yapma ve güvenli silme (geçmiş `StampEvent` kayıtları `SetNull` ile korunur).
  - `Shops/Details` sayfasına işletmeye ait NFC cihazları kartı ve hızlı ekleme bağlantısı entegre edildi.
- [x] **Admin Canlı Dashboard ve Raporlama (`Damgio.Web/Controllers/AdminController.cs` & `Services/AdminMetricsCalculator.cs`):**
  - `/Admin`: Canlı sistem KPI kartları (Aktif/Toplam İşletme, Program, Müşteri Kartı, Toplam Damga, NFC vs Kasa Manuel dağılımı, Kazanılan/Kullanılan/Bekleyen Ödül, Aktif Cihaz sayısı) ve son 8 işlem kaydı.
  - `/Admin/Reports`: İşletme ve zaman aralığı (`7 / 30 / 90 / Tüm Zamanlar`) filtreli detaylı raporlama; NFC vs Manuel oran çubuğu, İşletme Bazlı Performans Tablosu, Günlük Aktivite Özeti ve Son İşlem Kayıtları.
  - `/Admin/ExportReportsCsv`: UTF-8 BOM uyumlu, formül enjeksiyonu korumalı Excel uyumlu CSV rapor dışa aktarma.
- [x] **Kasiyer Paneli (`/Desk`) Yetki Güvenliği ve Arama İyileştirmeleri (`DeskController.cs` & `Views/Desk/Index.cshtml`):**
  - `AddStamp` ve `RedeemReward` aksiyonlarına şube üyeliği (`ShopMembers`) / `Admin` yetki kontrolü eklendi (`CanAccessShopAsync` -> yetkisiz erişimde `403 Forbid`).
  - Damga basma ve ödül kullandırma işlemleri işlem bütünlüğü için veritabanı transaction'ı içine alındı (Karar D07) ve pasif işletme/program koruması eklendi.
  - Müşteri aramasına **Ad Soyad (`FullName`)** araması eklendi; kasiyerin tek şubesi varsa şube seçimi otomatikleştirildi.
- [x] **Navigasyon ve Ana Sayfa Güncellemeleri (`_Layout.cshtml`, `Home/Index.cshtml`):**
  - Üst Admin menüsüne `NFC Cihazlar` ve `Raporlar` bağlantıları eklendi; ana sayfaya 5. hafta özet kartı eklendi.
- [x] **Birim Testleri (`tests/Damgio.Tests/DeviceKeyHelperTests.cs` & `Week5AdminAndDeskTests.cs`):**
  - Rastgele anahtar üretimi, `DeviceCreateInputModel` validasyonu, yüzde ve dönüşüm hesaplamaları, CSV kaçış/BOM üretimi ve negatif olmayan bekleyen ödül kuralları test edildi.
- [x] **Dokümantasyon ve Video Senaryosu:**
  - `docs/tasks/Hafta05.md`, `docs/videos/Hafta05.md` ve `docs/ENGINEERING.md` güncellendi.

---

## Zehra — JWT API Kimlik Doğrulama, PR İncelemesi ve 6. Hafta Liderlik Devri

Branch: `zehra` (veya `feat/jwt-auth`) → PR → Aslınur review eder.

- [x] **Web API JWT Kimlik Doğrulama ve `POST /api/v1/auth/token` (Karar D05 & §5 API v1):** *(6. hafta dalında: `zehra/week6`)*
  - `Damgio.Web` projesine `Microsoft.AspNetCore.Authentication.JwtBearer` paketini ekleme.
  - `Program.cs` içinde MVC için Cookie, API (`/api/v1/...`) için JWT Bearer (ve Swagger Bearer kilidi) yapılandırmasını kurma; JWT signing key bilgisini `user-secrets` / ortam değişkeninden okuma (Karar D10 — koda şifre/gizli anahtar yazılmaz).
  - `AuthController` (`POST /api/v1/auth/token`) oluşturma: e-posta + şifre doğrulaması ile kullanıcı rolleri (`Admin`, `Cashier`, `Customer`) içeren JWT üretip dönme.
  - `CustomerController` (`/api/v1/me/cards`, `/api/v1/tap`) ve `StampCardsController` (`/api/v1/stampcards`) uç noktalarında JWT Bearer yetkilerini (`[Authorize(AuthenticationSchemes = ...)]` ve `Admin` rol koruması) doğrulama.
  - `contracts/openapi-v1.json` dosyasını `/api/v1/auth/token` ve JWT şeması ile güncelleme; `damgio-ios` projesinde giriş akışını bağlama *(sözleşme güncellendi; iOS bağlantısı Hafta 6 listesinde)*.
- [ ] **5. Hafta Kod İncelemesi ve Merge (Karar D11):**
  - Aslınur'un `aslinur` dalından açtığı 5. hafta PR'ını GitHub üzerinden inceleme.
  - Yerelde `/Devices`, `/Admin`, `/Admin/Reports`, CSV indirme ve `/Desk` yetki/arama akışlarını test etme.
  - `dotnet test` sonuçlarını doğrulayıp **merge commit** (squash yok) ile `main` dalına birleştirme.
- [x] **6. Hafta Liderlik Devri (Hafta 6–9):** *(`docs/tasks/Hafta06.md`)*
  - `README.md` ve `docs/ENGINEERING.md` takvimine göre 6. haftadan itibaren proje liderliğini devralma ve `docs/tasks/Hafta06.md` planını hazırlama.

---

## Hafta Sonu Kabul Kriterleri

1. Tüm birim testleri (`dotnet test`) hatasız geçer.
2. Admin hesabı ile `/Admin` açıldığında canlı KPI kartları (işletme, kart, damga, NFC/Manuel dağılımı, ödül sayıları) ve son hareketler gerçek veritabanı verileriyle görünür.
3. `/Devices/Create` üzerinden yeni NFC cihazı eklendiğinde yalnızca SHA-256 özeti DB'ye yazılır, tam NTAG URL'si tek seferlik kopyalanabilir olarak gösterilir; `Anahtar Yenile` tıklandığında `RotatedAt` güncellenir ve eski anahtar geçersizleşir.
4. `/Admin/Reports` ekranında işletme ve tarih filtreleri çalışır; `CSV Rapor İndir` Türkçe karakterler bozulmadan Excel'de açılabilen `.csv` dosyası indirir.
5. `/Desk` üzerinde kasiyer yalnızca yetkili olduğu şubede müşteri (ad soyad, telefon, e-posta, kart ID) arayıp manuel damga basabilir ve ödül kullandırabilir; yetkisiz şube POST isteği `403 Forbid` döner.
6. Swagger ve iOS istemcisi için `POST /api/v1/auth/token` ile JWT token alınabilir ve `/api/v1/me/cards` isteği Bearer token ile çalışır.
