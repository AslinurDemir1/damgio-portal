# Hafta 06 — Görevler (23–29 Kasım 2026)

**Lider:** Zehra Vural *(6–9. haftalar)*  
**Video:** `Hafta06_Damgio.mp4` → Drive

---

## 6. Hafta Hedefi
Plan belgesindeki 6. hafta maddeleri: **StampEvents geçmişi**, **kasiyer yetki kısıtları**, **QR/slug ile kart açma** ve **validasyon sertleştirme**. Ayrıca 5. haftadan devreden **Web API JWT kimlik doğrulaması** (`POST /api/v1/auth/token`, Karar D05) tamamlanır ve iOS istemcisinin kullanacağı sözleşme güncellenir.

| Plan maddesi | Sorumlu |
|---|---|
| StampEvents geçmişi, kasiyer yetki kısıtları | Zehra |
| QR/slug ile kart açma | Aslınur |
| Validasyon sertleştirme | Zehra (API + formlar), Aslınur (QR/slug akışı) |
| 5. haftadan devreden JWT | Zehra |

---

## Zehra — JWT, Kasiyer Yetki Kısıtları, StampEvents Geçmişi, Validasyon

Branch: `zehra/week6` → PR → Aslınur review eder (D11: merge commit). *PR #3 (`aslinur`) `main`'e merge edildikten sonra açılır.*

- [x] **Web API JWT Kimlik Doğrulama (D05, D10):**
  - `Microsoft.AspNetCore.Authentication.JwtBearer` eklendi; `DamgioApi` politika şeması: `Authorization: Bearer` varsa JWT, yoksa web çerezi (`Damgio.Web/Auth/`).
  - `POST /api/v1/auth/token` (e-posta + şifre, hatalı denemede Identity kilidi → `429 RATE_LIMITED`) ve `GET /api/v1/auth/me`.
  - İmza anahtarı `Jwt:SigningKey` → `dotnet user-secrets` / `Jwt__SigningKey` (README §2b). Development'ta anahtar yoksa geçici anahtar + uyarı.
  - `/api/...` için 401/403 artık giriş sayfasına yönlendirmiyor; `ApiErrorResponse` JSON dönüyor.
  - Swagger'a **Authorize** (Bearer) düğmesi eklendi.
  - **Güvenlik düzeltmesi:** `StampCardsController` hiç korunmuyordu → `[ApiAuthorize(Roles = Admin)]`.
- [x] **Kasiyer Yetki Kısıtları (`Services/DeskService.cs`, `/Desk` ve `/api/v1/desk/...` ortak):**
  - Kasiyer yalnızca `ShopMembers` kaydı olan şubede işlem yapar; Admin her yerde.
  - Personel **kendi kartına** damga basamaz / ödül kullandıramaz.
  - Manuel damgada da soğuma süresi uygulanır (D07); kasiyer ekranında kalan süre gösterilir, buton pasifleşir.
  - Damga ve ödül işlemleri kart satırını kilitler (`SELECT … FOR UPDATE`) → çift tıklama / iki kasa aynı anda çift damga basamaz.
  - Şubeye Owner olarak eklenen kullanıcı da `Cashier` rolünü alır (Kasa Paneline erişebilsin diye).
  - iOS kasiyer ekranı için API: `GET /api/v1/desk/shops`, `GET /api/v1/desk/shops/{shopId}/cards?query=`, `POST …/cards/{cardId}/stamp`, `POST …/cards/{cardId}/redeem`.
  - Damga kuralları tek yerde: `Damgio.Core/Rules/StampRules.cs` (soğuma, ödül döngüsü, ödül bakiyesi).
- [x] **StampEvents Geçmişi:**
  - `/Desk/History/{cardId}`: tür filtresi (Damga / Ödül Kazanıldı / Ödül Kullanıldı), sayfalama, işlemi yapan personel ve NFC cihaz adı.
  - `/s/{slug}/history`: müşterinin kendi kartının tam geçmişi (kart sayfasında “Tüm geçmişi gör →”).
  - `GET /api/v1/me/cards/{cardId}/events` (yalnızca kart sahibi; başkasının kartı 404) ve `GET /api/v1/desk/shops/{shopId}/cards/{cardId}/events`.
  - `StampEventDto`: `typeLabel`, `sourceLabel`, `deviceName` eklendi; `actorUserName` artık dolduruluyor (müşteriye personel bilgisi gösterilmez).
- [x] **Validasyon Sertleştirme:**
  - Tüm API'lerde doğrulama hatası aynı biçim: `{"code":"VALIDATION","message":"…","details":{"Alan":["Mesaj"]}}`.
  - Giriş/kayıt (uzunluk sınırları, telefon 10–20), personel ekleme (geçerli işletme, geçerli rol), program (işletme seçimi zorunlu), `tap` (slug biçimi, anahtar 8–200), kart oluşturma (UserId uzunluğu).
  - Kasiyer aramasında `%` ve `_` artık joker karakter gibi davranmıyor; metin 2–100 karakter (kart numarası hariç).
- [x] **Sözleşme:** `contracts/openapi-v1.json` — bozuk `$ref` anahtarları düzeltildi (iOS kod üretimi için şart), yeni uçlar ve Bearer şeması eklendi.
- [x] **Testler:** `tests/Damgio.Tests/Week6Tests.cs`.
- [ ] **Yerelde doğrulama:** `dotnet build` + `dotnet test` + aşağıdaki kabul kriterleri (Swagger ile).
- [x] **iOS (`damgio-ios`, dal `zehra/api-login`) giriş akışı:** `LoginView` → `POST /api/v1/auth/token`, token Keychain'de, açılışta `GET /api/v1/auth/me`; rol (`user.roles`) ile ekran seçimi; müşteri ekranı **Kartlarım** `GET /api/v1/me/cards`. *(Xcode'da derlenip denenmeli; Info → Allows Local Networking.)*
- [ ] **iOS kasiyer ekranı → `/api/v1/desk/...`** (7. hafta).
- [ ] **PR inceleme:** Aslınur'un PR #3'ünü merge commit ile `main`'e almak (D11), ardından bu dalın PR'ını açmak.

## Aslınur — QR/slug ile Kart Açma

Branch: `aslinur` → PR → Zehra review eder.

- [x] `/s/{slug}` ile kart açma ve slug doğrulaması (`TapRequest` slug biçimi).
- [x] Zehra'nın `zehra/week6` PR'ı incelendi ve merge edildi (PR #4).
- [x] **QR kod** üretimi: `Shops/Details` sayfasında QR önizleme, **PNG indir** ve **Masa kartını yazdır** (`/Shops/Qr/{id}`, `/Shops/QrCard/{id}`). QR, `/s/{slug}` adresini içerir; telefonla denemek için `Damgio:PublicBaseUrl` (README §2a). *(dal: `zehra/week6-qr`)*
- [x] **QR/slug akışı validasyon sertleştirme:** `SlugHelper.TryNormalizeRouteSlug` — `/s/{slug}`, `/s/{slug}/history` ve `/s/{slug}/tap` biçimi bozuk slug'ı (yalnızca `a-z`, `0-9`, tek tire; 2–100 karakter) veritabanına gitmeden 404 ile reddeder; büyük harfli/boşluklu adresler kanonik adrese 301 ile yönlendirilir; web `tap` anahtarı API ile aynı kurala (8–200 karakter) bağlandı. Testler: `tests/Damgio.Tests/Week6SlugQrTests.cs`.

---

## Hafta Sonu Kabul Kriterleri

1. `dotnet test` hatasız geçer.
2. Swagger'da `POST /api/v1/auth/token` ile `admin@damgio.com` / `Admin123*` token alınır; **Authorize** sonrası `GET /api/v1/stampcards` 200 döner.
3. Token olmadan `GET /api/v1/stampcards` → `401 UNAUTHENTICATED` (JSON); müşteri token'ı ile → `403 PERMISSION_DENIED`.
4. Yanlış şifre `401`; art arda 5 yanlış şifre `429 RATE_LIMITED`.
5. Müşteri token'ı ile `GET /api/v1/me/cards` ve `GET /api/v1/me/cards/{id}/events` çalışır; başka müşterinin kart ID'si `404` döner.
6. `kasiyer@damgio.com` ile `/Desk`'te damga basıldıktan sonra soğuma süresi boyunca buton pasif; API'den ikinci damga `429 COOLDOWN`.
7. Kasiyer üyesi olmadığı işletmede `POST /api/v1/desk/shops/{id}/cards/{cardId}/stamp` → `403`; kendi kartına → `400 PERMISSION_DENIED`.
8. `/Desk/History/{cardId}` ve `/s/{slug}/history` geçmişi filtre/sayfalama ile gösterir.
