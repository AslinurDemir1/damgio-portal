# Hafta 08 — Video Kayıt Senaryosu ve Konuşma Metni

**Dosya:** `Hafta08_Damgio.mp4` · **Hedef Süre:** 5:00 – 6:00 dk  
**Sunanlar:** Zehra Vural (test, hata mesajları) · Aslınur Demir (mobil uyum, performans, kod temizliği)

---

## 🎬 Video Öncesi Hazırlık

1. **PostgreSQL açık:** `docker compose up -d`.
2. **Terminal:** `DAMGIO_E2E_CONNECTION` tanımlı (README §5), `dotnet test` için hazır.
3. **Uygulama:** `dotnet run --project src/Damgio.Web`.
4. **Sekmeler:** `/olmayan-sayfa` · `/Account/Register` · `/swagger` · Aslınur için tarayıcının mobil cihaz modu.

---

## 🎙️ Sahne Sahne

### [00:00 – 00:30] Giriş — Zehra
> *"Merhaba hocam, ben Zehra Vural. Damgio Portal'ın 8. hafta videosundayız. Bu hafta 2. gösterimden önce uygulamanın her akışını uçtan uca test ettik, kullanıcıya görünen tüm hata mesajlarını Türkçe ve anlaşılır hâle getirdik; Aslınur da mobil uyum ve performans tarafını yaptı."*

### [00:30 – 02:00] Uçtan Uca Testler — Zehra
* **Ekranda:** `tests/Damgio.Tests/EndToEnd/ApiEndToEndTests.cs` → `FullLoyaltyCycle_TapStampRewardRedeem`, sonra terminalde `dotnet test`.
> *"Önceki haftalarda kuralları birim testleriyle sınıyorduk. Bu hafta uygulamanın tamamını, gerçek bir PostgreSQL veritabanıyla test eden uçtan uca testler yazdık. Her çalıştırmada geçici bir veritabanı açılıyor, migration'lar uygulanıyor, testler bitince siliniyor."*
> *"Bu test, iOS uygulamasının izleyeceği akışın aynısı: müşteri NFC'ye dokunuyor, kasiyer onu adıyla bulup damga basıyor, üçüncü damgada ödül kazanılıyor, kasiyer ödülü kullandırıyor; ikinci kez kullandırmaya çalışınca reddediliyor. En sonda müşteri kendi geçmişinde bütün bu olayları görüyor."*
> *"Ayrıca soğuma süresini ve yetkileri de uçtan uca sınadık: token olmadan, yanlış rolle, başka şubenin kasiyeriyle ya da başkasının kartıyla yapılan istekler reddediliyor. Web tarafında gerçek giriş formunu kullanıp admin, kasiyer ve müşterinin hangi sayfaları açabildiğini kontrol ediyoruz."*

### [02:00 – 03:15] Hata Mesajları — Zehra
* **Ne yapılacak:**
  1. `/olmayan-sayfa` → Türkçe 404 sayfası.
  2. `/s/olmayan-kafe` → "İşletme Bulunamadı".
  3. `/Account/Register` → `musteri@damgio.com` ile kayıt dene → Türkçe "zaten" mesajı.
  4. Swagger veya tarayıcı: `GET /api/v1/olmayan` → `NOT_FOUND` JSON.
> *"Önceden bilinmeyen bir sayfada boş bir ekran, sunucu hatasında ise İngilizce bir şablon çıkıyordu. Artık her durum için Türkçe, telefonda da düzgün görünen bir hata sayfası var. Kayıt formundaki şifre ve e-posta hataları da İngilizceydi, onları da Türkçeleştirdik."*
> *"API tarafında iOS uygulaması her hatada aynı biçimde JSON alıyor: bilinmeyen adres, yanlış yöntem, hatta sunucuda beklenmeyen bir hata olsa bile. Sunucu hatasında kullanıcıya teknik detay gösterilmiyor, sadece bir hata kodu veriliyor; o kodla logdaki kaydı bulabiliyoruz."*

### [03:15 – 05:15] Mobil Uyum, Performans, Kod Temizliği — Aslınur
*(Aslınur kendi bölümünü yaptığı işe göre dolduracak: mobil cihaz modunda kart sayfası ve kasa paneli, düzeltilen tablolar / düğmeler, performans iyileştirmeleri, temizlenen kod.)*

### [05:15 – 05:45] Kapanış — Zehra
> *"Bu hafta testleri ve hata mesajlarını tamamladık. 9. haftada 23 Aralık'taki 2. gösterime hazırlanıyoruz: README'nin son hâli, gizli bilgi temizliği ve final demo. Teşekkürler."*
