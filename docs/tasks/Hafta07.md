# Hafta 07 — Görevler (30 Kasım – 6 Aralık 2026)

**Lider:** Zehra Vural *(6–9. haftalar)*  
**Video:** `Hafta07_Damgio.mp4` → Drive

---

## 7. Hafta Hedefi
Plan belgesindeki 7. hafta maddeleri: **yönetici panelinin tamamlanması**, **rapor / özet ekranları** ve **güvenlik incelemesi**. Admin artık kullanıcıları ve rollerini panelden yönetebiliyor; raporlara dönem karşılaştırmalı bir özet ekranı eklendi.

| Plan maddesi | Sorumlu |
|---|---|
| Admin panel tamamlama (kullanıcı ve rol yönetimi) | Zehra |
| Rapor / özet ekranları | Zehra |
| Güvenlik incelemesi | Aslınur |

---

## Zehra — Kullanıcı Yönetimi ve Özet Rapor

Branch: `zehra/week7` → PR → Aslınur review eder (D11: merge commit).

- [x] **Kullanıcı Yönetimi (`/Users`, yalnızca Admin):**
  - Liste: ad / e-posta / telefon ile arama (LIKE joker karakterleri kaçışlı, 2–100 karakter), rol filtresi, 20'şerli sayfalama.
  - Üstte rol sayaçları (Admin / Kasiyer / Müşteri) ve kilitli hesap sayısı; sayaca tıklayınca o role filtreler.
  - Her satırda roller, kart sayısı, personel olduğu şube sayısı, kayıt tarihi ve durum.
- [x] **Kullanıcı Detayı (`/Users/Details/{id}`):**
  - Rolleri onay kutularıyla düzenleme (`UpdateRoles`). Kurallar `Services/UserAdminRules.cs`:
    - en az bir rol kalmalı,
    - Admin kendi Admin rolünü kaldıramaz,
    - sistemdeki **son Admin**'in rolü kaldırılamaz.
  - Rol değişince / hesap kilitlenince güvenlik damgası (`SecurityStamp`) yenilenir; çerez doğrulama aralığı 30 dk → **1 dk** (`Program.cs`), yani açık oturum en geç 1 dakikada yeni rolleri alır ya da kapanır.
  - Kasiyer rolü kaldırılan kullanıcı hâlâ bir şubede personelse uyarı gösterilir.
  - **Hesap kilitleme / kilit açma:** kilitli hesap web'e ve `POST /api/v1/auth/token`'a giriş yapamaz. Admin kendini ve son aktif Admin'i kilitleyemez.
  - Kullanıcının kartları (ilerleme çubuğu, toplam damga, bekleyen ödül, kasiyer geçmişine bağlantı), personel olduğu şubeler ve personel olarak son 10 işlemi.
- [x] **Dönem Özeti (`/Admin/Summary`):**
  - Son 7 / 30 / 90 gün, **bir önceki eşit dönemle** karşılaştırma: basılan damga, kazanılan ödül, kullanılan ödül, aktif müşteri, yeni kart (▲ / ▼ yüzde, önceki dönem 0 ise "yeni").
  - Program performansı tablosu: kart, dönemde aktif kart, damga, kazanılan / kullanılan ödül, kart başına ortalama damga, **ödüle 1 damga kalan** kart sayısı.
  - Günlere göre damga dağılımı (Pzt–Paz) ve kartların ödüle yakınlık dağılımı (%0–24 … %75–99).
  - En sadık 10 müşteri (profil sayfasına bağlantı).
  - İşletme filtresi + **Program Özeti CSV** (`/Admin/ExportSummaryCsv`, UTF-8 BOM, formül enjeksiyonu korumalı).
  - Hesaplamalar tek yerde: `Services/AdminSummaryCalculator.cs`.
- [x] **Navigasyon:** üst menüye "Özet" ve "Kullanıcılar"; Admin Paneli'ne iki yeni kart ve kısayol düğmeleri.
- [x] **Testler:** `tests/Damgio.Tests/Week7Tests.cs` (rol temizleme ve farkı, son Admin / kendini kilitleme kuralları, sayfalama, arama, dönem pencereleri, yüzde değişim, ilerleme dilimleri, gün indeksi, CSV).
- [ ] **Yerelde doğrulama:** `dotnet build` + `dotnet test` + aşağıdaki kabul kriterleri.
- [ ] **iOS kasiyer ekranı → `/api/v1/desk/...`** (6. haftadan devreden).

## Aslınur — Güvenlik İncelemesi

Branch: `aslinur` → PR → Zehra review eder.

- [ ] Yetki taraması: tüm MVC ve API controller'larında `[Authorize]` / `[ApiAuthorize]` kontrolü (yeni `/Users` dahil).
- [ ] Hesap kilidinin JWT ile verilmiş, süresi dolmamış token'lara etkisi (token ömrü / iptal ihtiyacı).
- [ ] Bulgular ve kararlar `docs/ENGINEERING.md`'ye.

---

## Hafta Sonu Kabul Kriterleri

1. `dotnet test` hatasız geçer.
2. `admin@damgio.com` ile `/Users` açılır; "musteri" araması demo müşteriyi bulur; "Kasiyer" sayacına tıklayınca yalnızca kasiyerler listelenir.
3. Demo müşteriye **Kasiyer** rolü verilir → kullanıcı `/Desk`'e erişebilir; rol geri alınınca erişemez.
4. Admin kendi Admin rolünü kaldırmaya çalışınca hata mesajı alır; tek Admin varken başka Admin'in rolü kaldırılamaz.
5. Demo müşteri kilitlenir → web girişi ve `POST /api/v1/auth/token` başarısız olur; kilit açılınca giriş çalışır.
6. Admin kendi hesabında "Hesabı Kilitle" düğmesini görmez.
7. `/Admin/Summary` seçili dönemi önceki dönemle karşılaştırır; işletme filtresi ve CSV indirme çalışır.
8. Program tablosunda "1 Damga Kalan" sütunu, kasiyer ekranında ödüle bir damgası kalan kart sayısıyla tutarlıdır.
