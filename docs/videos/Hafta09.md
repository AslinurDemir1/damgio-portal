# Hafta 09 — Video Kayıt Senaryosu ve Konuşma Metni

**Dosya:** `Hafta09_Damgio.mp4` · **Hedef süre:** 5 dk · **Sunan:** Zehra Vural

## Hazırlık
1. `docker compose up -d`, sonra `dotnet run --project src/Damgio.Web`.
2. Normal pencere: `/swagger`. Gizli pencere: `admin@damgio.com` ile `/Users`.
3. İkinci terminalde `DAMGIO_E2E_CONNECTION` tanımlı (README §5).

## [00:00 – 00:35] Giriş — ekranda GitHub reposu
> Merhaba hocam, ben Zehra Vural. Damgio Portal'ın dokuzuncu hafta videosundayız. Damgio, kafelerdeki kâğıt damga kartının dijital hâli: müşteri masadaki NFC'ye dokunuyor ya da QR kodu okutuyor, kartı tarayıcıda açılıyor, damgaları dolunca ödül kazanıyor. Bu hafta yeni ekran eklemek yerine yazdığımız sistemi güvenlik açısından inceledik. Üç sorun bulduk. Şimdi bunları ve nasıl çözdüğümüzü göstereceğim.

## [00:35 – 02:20] Kilitlenen hesabın token'ı — ekranda Swagger ve `/Users`
> İlk sorun API tarafındaydı. iOS uygulaması giriş yapınca sunucudan bir JWT, yani erişim anahtarı alıyor. Bu anahtar iki saat geçerli. Yönetici bir kullanıcıyı kilitlediğinde yeni giriş engelleniyordu, ama kullanıcının elindeki eski anahtar iki saat daha çalışıyordu.

*(`POST /api/v1/auth/token` → `musteri@damgio.com` / `Musteri123*` → token'ı Authorize'a yapıştır → `GET /api/v1/me/cards`)*
> Müşteri olarak giriş yapıp anahtarı alıyorum. Kartlarımı istiyorum ve 200 dönüyor.

*(Gizli pencere: Demo Müşteri → Hesabı Kilitle. Swagger'da aynı isteği tekrar gönder.)*
> Şimdi yönetici olarak bu hesabı kilitliyorum. Aynı anahtarla aynı isteği tekrar gönderiyorum. Bu kez 401 geldi ve "Oturumunuz artık geçerli değil" mesajını görüyoruz. Beklemeye gerek kalmadı.

*(`JwtTokenService.cs` → `IsStampCurrent`)*
> Bunu şöyle yaptık: Identity her kullanıcı için bir güvenlik damgası tutuyor. Hesap kilitlenince ya da rol değişince bu damga yenileniyor. Biz de damganın SHA-256 özetini anahtarın içine koyduk. Her istekte veritabanındaki güncel damgayla karşılaştırıyoruz, uyuşmuyorsa reddediyoruz. Bunun bedeli her istekte bir kullanıcı sorgusu, bizim ölçeğimizde kabul edilebilir.

*(Demo Müşteri'nin kilidini aç.)*

## [02:20 – 03:20] Aynı anda iki dokunuş — ekranda `CustomerCardController.Tap`
> İkinci sorun NFC dokunuşundaydı. Damga kuralı kasada ve API'de ortak bir sınıftaydı, ama web'deki dokunma sayfası aynı kuralı kendi içinde tekrar yazıyordu. Müşteri iki kez hızlıca dokunursa istekler çakışıyor ve biri sunucu hatası alabiliyordu.
>
> Şimdi web de aynı StampRules sınıfını kullanıyor. İşlem bir transaction içinde yapılıyor ve kart satırı FOR UPDATE ile kilitleniyor. İlk istek damgayı basıyor, ikincisi sırasını bekliyor ve soğuma süresi uyarısı alıyor. Kart henüz yoksa ON CONFLICT DO NOTHING sayesinde yalnızca bir kart açılıyor.

## [03:20 – 04:00] Yetki taraması — ekranda `Week9Tests.cs`
> Üçüncü konu sayfa yetkileri. Tek tek kontrol ettik, açık kalan bir yönetim sayfası yoktu. Ama ileride biri yeni bir sayfa ekleyip yetki kontrolünü unutabilir. Bu test projedeki bütün controller'ları tarıyor. Giriş istemeyen bir işlem bulursa ve o işlem bizim herkese açık listemizde değilse test başarısız oluyor. Yani bu hata artık ana dala girmeden yakalanır.

## [04:00 – 04:40] Testler — ekranda terminal
*(`dotnet test --filter "FullyQualifiedName~Week9|FullyQualifiedName~SecurityEndToEnd"`)*
> Bu haftanın testlerini çalıştırıyorum. Bunlar gerçek PostgreSQL üzerinde, geçici bir veritabanında çalışıyor. Kilitlenen hesabı, kasiyerlik rolü alınan kullanıcıyı ve aynı anda gelen beş dokunuşu deniyor. Beş dokunuştan yalnızca biri damga yazıyor, hiçbiri hata vermiyor. Gördüğünüz gibi hepsi geçti.

## [04:40 – 05:00] Kapanış
> Özetle bu hafta anahtar iptalini, eşzamanlı dokunuşları ve yetki kontrolünü tamamladık. Son videomuzda projenin tamamını baştan sona, müşteri, kasiyer ve yönetici gözünden göstereceğiz. Dinlediğiniz için teşekkürler.
