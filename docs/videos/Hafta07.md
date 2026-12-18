# Hafta 07 — Video Kayıt Senaryosu ve Konuşma Metni

**Dosya:** `Hafta07_Damgio.mp4` · **Hedef Süre:** 5:00 – 6:00 dk  
**Lider / Sunan:** Zehra Vural

---

## 🎬 Video Öncesi Hazırlık

1. **Uygulamayı çalıştır:** `dotnet run --project src/Damgio.Web` (JWT anahtarı README §2b).
2. **Veri:** Raporlarda grafik dolu görünsün diye önce `/Desk`'te demo müşteriye birkaç damga bas (soğuma süresi için programın `StampCooldownSeconds` değerini geçici olarak düşürebilirsin).
3. **Tarayıcı sekmeleri:**
   - **Sekme 1:** `/Admin` — `admin@damgio.com` ile giriş yapılmış.
   - **Sekme 2 (gizli pencere):** `/Account/Login` — `musteri@damgio.com` girişine hazır.
   - **Sekme 3:** `/swagger`.
4. **Terminal:** `dotnet test` için hazır.

---

## 🎙️ Sahne Sahne Çekim ve Konuşma Rehberi

### [00:00 – 00:30] Giriş
* **Ekranda:** `/Admin` — yeni "Kullanıcı Yönetimi" ve "Dönem Özeti" kartları.
* **Konuşma:**
> *"Merhaba hocam, ben Zehra Vural. Damgio Portal'ın 7. hafta videosundayız. Bu hafta plan belgemizdeki yönetici panelini tamamladık ve rapor ekranlarına dönem karşılaştırmalı bir özet ekledik."*

### [00:30 – 01:50] Kullanıcı Listesi
* **Ne yapılacak:**
  1. Menüden **Kullanıcılar** → rol sayaçları ve kilitli hesap sayısı.
  2. "Kasiyer" sayacına tıkla → yalnızca kasiyerler.
  3. Arama kutusuna `musteri` yaz → demo müşteri; **Yönet**.
* **Konuşma:**
> *"Şimdiye kadar rol atamak için veritabanına ya da seed koduna gitmek gerekiyordu. Artık admin tüm kullanıcıları ad, e-posta veya telefonla arayıp rolüne göre filtreleyebiliyor. Her satırda kullanıcının kaç kartı olduğu ve kaç şubede personel olduğu da görünüyor."*

### [01:50 – 03:10] Rol Düzenleme ve Hesap Kilitleme
* **Ne yapılacak:**
  1. Demo müşteriye **Kasiyer** işaretle → **Rolleri Kaydet** → başarı mesajı.
  2. Kendi admin profilinde Admin kutusunu kaldırmayı dene → "Kendi Admin rolünüzü kaldıramazsınız."
  3. Demo müşteride Kasiyer'i geri kaldır → **Hesabı Kilitle**.
  4. Gizli pencerede `musteri@damgio.com` ile giriş dene → başarısız. Swagger'da `POST /api/v1/auth/token` → başarısız.
  5. **Kilidi Aç** → giriş tekrar çalışır.
* **Konuşma:**
> *"Rol değişikliklerinde iki güvenlik kuralımız var: admin kendi admin rolünü kaldıramıyor ve sistemdeki son admin'in rolü hiçbir şekilde kaldırılamıyor; böylece panel kilitlenip yönetimsiz kalmıyor. Rol değişince kullanıcının güvenlik damgası yenileniyor, açık oturum yeni rolleri alıyor. Kilitlenen hesap hem web'den hem de iOS uygulamasının kullandığı token uç noktasından giriş yapamıyor; veriler silinmiyor, kilit açılınca her şey kaldığı yerden devam ediyor."*

### [03:10 – 04:40] Dönem Özeti
* **Ne yapılacak:**
  1. Menüden **Özet** → üstteki 5 KPI kartı ve ▲ / ▼ değişim rozetleri.
  2. Dönemi **Son 7 gün** yap → karşılaştırma tarihleri başlıkta değişir.
  3. Program tablosu → "1 Damga Kalan" sütunu.
  4. Günlere göre damga ve ödüle yakınlık grafikleri; en sadık müşteriler → **Profil**.
  5. **Program Özeti CSV** indir, Excel'de aç.
* **Konuşma:**
> *"5. haftadaki rapor ekranı tek bir dönemi gösteriyordu. Özet ekranı seçilen dönemi bir önceki eşit uzunluktaki dönemle karşılaştırıyor; işletme sahibi damganın, ödüllerin ve aktif müşterinin arttığını mı azaldığını mı tek bakışta görüyor. Program tablosundaki 'ödüle bir damga kalan' sütunu kampanya için doğrudan hedef kitle veriyor. Gün dağılımı kasa personeli planlamasına, en sadık müşteri listesi de sadakat ödüllendirmesine yarıyor. CSV Türkçe karakterlerle Excel'de doğru açılıyor ve formül enjeksiyonuna karşı korumalı."*

### [04:40 – 05:30] Testler ve Kapanış
* **Ne yapılacak:** Terminalde `dotnet test`; `Week7Tests` sonuçları.
* **Konuşma:**
> *"Rol ve kilit kuralları ile özet hesaplamaları veritabanından bağımsız sınıflarda olduğu için birim testleriyle doğruladık. Aslınur bu hafta güvenlik incelemesini yürütüyor. 8. haftada mobil arayüz iyileştirmeleri ve iOS kasiyer ekranına geçiyoruz. Teşekkürler."*
