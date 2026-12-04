# Hafta 04 — Video Kayıt Senaryosu ve Konuşma Metni

**Dosya:** `Hafta04_Damgio.mp4` · **Hedef Süre:** 5:30 – 6:00 dk (En az 5 dk kuralı)  
**Lider / Sunan:** Aslınur Demir · **Teslim:** 15 Kasım 2026 Pazar 23:59  

---

## 🎬 Video Öncesi Hazırlık (Masayı ve Ekranı Ayarlama)

1. **Uygulamayı Çalıştır:**  
   Terminalde `Damgio.Web` projesini çalıştırın:
   ```bash
   dotnet run --project src/Damgio.Web
   ```
   Uygulama `https://localhost:7180` adresinde hazır olsun.

2. **Tarayıcı Sekmelerini Hazırla:**
   - **Sekme 1:** `https://localhost:7180/` (Ana sayfa: 4. Hafta mobil kart tanıtımı ve hızlı erişim bağlantıları).
   - **Sekme 2:** `https://localhost:7180/s/kadikoy-damgio-cafe` (Gizli sekmede veya çıkış yapılmış: Ziyaretçi önizleme ve kayıt çağrısı).
   - **Sekme 3:** `https://localhost:7180/s/kadikoy-damgio-cafe` (Mobil mod - F12 iPhone görünümü: Müşteri ile giriş yapılmış `musteri@damgio.com` / `Musteri123*`).
   - **Sekme 4:** `https://localhost:7180/Desk` (Kasiyer veya Admin ile giriş yapılmış: Şube seçimi ve müşteri arama ekranı).
   - **Sekme 5:** `https://localhost:7180/swagger` (Swagger UI: `/api/v1/me/cards` ve `/api/v1/tap` müşteri API uç noktaları).
   - **Sekme 6:** GitHub PR / commits sayfası (`aslinur` dalı ve Zehra'nın `feat/cashier-desk` katkısı).

3. **VS Code Sekmelerini Sırasıyla Açık Bırak:**
   - **Tab 1:** `src/Damgio.Web/Controllers/CustomerCardController.cs` (Mobil Kart & Tap Controller)
   - **Tab 2:** `src/Damgio.Web/Views/CustomerCard/Index.cshtml` (Mobil Uyumlu Razor View)
   - **Tab 3:** `src/Damgio.Web/Controllers/DeskController.cs` (Kasiyer Paneli Controller)
   - **Tab 4:** `src/Damgio.Core/Common/DeviceKeyHelper.cs` (SHA-256 tek yönlü anahtar özeti)
   - **Tab 5:** `src/Damgio.Web/Controllers/Api/CustomerController.cs` (Mobil & iOS API uç noktaları)
   - **Tab 6:** `contracts/openapi-v1.json` (Güncellenen OpenAPI sözleşmesi)
   - **Tab 7:** `tests/Damgio.Tests/CustomerCardTests.cs` (Birim testleri)

4. **Terminal:**
   Açık ve temiz bir pencere olsun, `dotnet test` komutunu çalıştırmaya hazır beklesin.

---

## 🎙️ Sahne Sahne Çekim ve Konuşma Rehberi

---

### [00:00 – 00:45] Bölüm 1: Giriş ve 4. Hafta Hedefleri
* **Ekranda Ne Olacak:** Ana sayfa (`https://localhost:7180/`) ve üst menüdeki "Hafta 4 Müşteri Kartı (/s)" butonu.
* **Ne Yapılacak:** Fare ile ana sayfadaki 4. Hafta kartı ve menü gösterilir.
* **Seslendirilecek Metin:**
> *"Merhaba hocam, BLM4581 Ağ Tabanlı Teknolojiler ve Uygulamaları dersi için geliştirdiğimiz Damgio projesinin 4. hafta tanıtım videosuna hoş geldiniz. Ben grup lideri Aslınur Demir.*  
>  
> *Geçtiğimiz 3. haftada damga kartlarımızın Web API full CRUD mimarisini, Swagger dokümantasyonunu ve iOS sözleşmesini tamamlamıştık.*  
>  
> *Bu 4. haftamızda ise projemizin kalbi olan müşteri deneyimine, mobil arayüze ve kasa işlemlerine odaklandık. Müşterilerimizin masadaki QR kodunu okutarak veya NFC'ye dokunarak tarayıcıda açtığı `/s/{slug}` mobil damga kartını, tokmak dokunma akışını (`/s/{slug}/tap`), soğuma süresi (D07) ve ödül döngüsü (D08) iş kurallarını geliştirdik. Ayrıca kasiyerlerimizin masaüstünden müşteri bulup manuel damga basabildiği ve ödül kullandırdığı `/Desk` ekranını ve mobil API uç noktalarımızı entegre ettik."*

---

### [00:45 – 01:30] Bölüm 2: Görev Paylaşımı ve Git İş Akışı
* **Ekranda Ne Olacak:** GitHub commits ve Pull Requests sayfası.
* **Ne Yapılacak:** `aslinur` ve `feat/cashier-desk` dalları, commit geçmişi ve merge kuralları ekranda vurgulanır.
* **Seslendirilecek Metin:**
> *"Mühendislik el kitabımızın D11 ve D12 kurallarına uygun olarak bu hafta da görev dağılımımızı feature branch ve PR yapısıyla yürüttük.*  
>  
> *Ben Aslınur olarak; `/s/{slug}` mobil kart arayüzünü, `DeviceKeyHelper` ile NFC sayaçlarının SHA-256 güvenlik katmanını, tokmak dokunma ve ödül döngüsü algoritmasını, `/api/v1/me/cards` ve `/api/v1/tap` API servislerini ve kapsamlı birim testlerini hazırladım.*  
>  
> *Arkadaşım Zehra ise; hazırladığım `aslinur` branch'i için GitHub üzerinde kod incelemesini (code review) gerçekleştirdi ve merge commit ile ana dalımızla birleştirdi. Ardından kasiyerlerin masaüstünden müşteri kartlarını arayıp yönettiği `/Desk` ekranını ve `damgio-ios` mobil istemcimizin müşteri modellerinin entegrasyonunu tamamladı."*

---

### [01:30 – 02:40] Bölüm 3: Mobil Müşteri Kartı Arayüzü (`/s/{slug}`)
* **Ekranda Ne Olacak:** Tarayıcıda mobil görünüm moduna (F12 -> Responsive / iPhone boyutu) alınmış `/s/kadikoy-damgio-cafe` sayfası.
* **Ne Yapılacak:**
  1. Önce giriş yapılmamış durum gösterilir: İşletme adı, 7 damga hedefi, "Giriş Yap ve Kartı Gör" butonu.
  2. Müşteri hesabı ile giriş yapılır (`musteri@damgio.com` / `Musteri123*`).
  3. Otomatik kayıt (auto-enrollment) sayesinde kartın açıldığı, 7 adet dairesel yuva, kahve damgaları, ödül yuvası ve ilerleme çubuğu gösterilir.
* **Seslendirilecek Metin:**
> *"Şimdi projemizin en önemli kullanıcı arayüzünü canlı olarak inceleyelim. Bir müşteri kafeye gittiğinde masadaki QR kodu tarattığında doğrudan `/s/kadikoy-damgio-cafe` adresine ulaşır.*  
>  
> *Eğer müşteri ilk defa geliyorsa ve henüz giriş yapmamışsa, sistem işletme logosunu, adresini ve kazanacağı ödülü göstererek sade bir giriş ve kayıt ekranı sunar.*  
>  
> *Müşteri giriş yaptığında ise sistem otomatik olarak (auto-enrollment) müşteriye bu işletme için dijital bir kart tanımlar. Tasarımımızda `design/tokens.json` dosyasındaki sıcak kafe renklerini (terracotta, forest yeşili ve krem) kullandık. Kart üzerinde 7 adet damga yuvası, +1 hediye kutusu yuvası, mevcut damga ilerleme çubuğu ve son hareket geçmişi yer alıyor.*  
>  
> *Uygulama gerektirmeden, her türlü akıllı telefon tarayıcısında anında ve akıcı bir native mobil hissi vermektedir."*

---

### [02:40 – 03:45] Bölüm 4: NFC Tokmak Dokunma Akışı, Soğuma Süresi ve Ödül Döngüsü
* **Ekranda Ne Olacak:** Müşteri kartı açıkken alt kısımdaki demo tokmak simülatörüne tıklanır veya URL ile `/s/kadikoy-damgio-cafe/tap?k=damgio-tokmak-secret-2026` tetiklenir.
* **Ne Yapılacak:**
  1. Tokmak butonuna basılır -> 1 damga eklenir, yeşil onay bildirimi çıkar ve damga sayısı artar.
  2. Hemen ardından bir daha basılır -> "Çok hızlı damga basamazsınız! Lütfen bekleyin" uyarısı çıkar ve **canlı geri sayım sayacı** (cooldown) gösterilir.
  3. Ardından hedef damgaya (7/7) ulaşıldığında -> Tebrikler kutusu patlar, "Ödül Kazandınız!" kutlaması çıkar, damga sayısı 0'a sıfırlanır ve yeni döngü başlar (D08 kuralı).
* **Seslendirilecek Metin:**
> *"Şimdi NFC tokmak akışımızı test edelim. Masada veya kasada duran NFC tokmak cihaza telefon dokundurulduğunda cihazın NTAG çipi `/s/{slug}/tap?k=...` adresini tetikler.*  
>  
> *Burada Karar D09 gereği cihazın `k` anahtarı veritabanında asla açık tutulmaz; SHA-256 özeti `Devices` tablomuzla eşleştirilir. Geçersiz veya yabancı bir cihaz anında reddedilir.*  
>  
> *Butona basarak dokunmayı simüle ediyoruz: Gördüğünüz gibi 1 damgamız başarıyla eklendi ve işlem geçmişine NFC dokunma olarak işlendi.*  
>  
> *Şimdi kötüye kullanımı önleyen Karar D07 soğuma süresini (cooldown) test edelim. Arka arkaya hızlıca tekrar dokunulduğunda sistem isteği engeller ve ekranda kalan saniyeyi gösteren canlı bir geri sayım sayacı çalışır.*  
>  
> *Damgalarımız 7'ye ulaştığında ise Karar D08 devreye girer: Tebrik kutusu çıkar, müşteriye 1 Adet Filtre Kahve ödülü tanımlanır ve döngü sıfırlanarak müşterinin yeni ödül için damga toplaması sağlanır."*

---

### [03:45 – 04:30] Bölüm 5: Kasiyer Ekranı (`/Desk`) — Manuel Damga ve Ödül Kullandırma
* **Ekranda Ne Olacak:** Tarayıcıda Sekme 4: `https://localhost:7180/Desk`.
* **Ne Yapılacak:**
  1. Şube seçilir ("Kadıköy Damgio Cafe") ve arama kutusuna müşteri telefonu `05559998877` veya `musteri@damgio.com` yazılıp "Kartı Bul" butonuna basılır.
  2. Müşteri kartı ekrana gelir.
  3. "➕ 1 Damga Bas" butonuna basılır -> Manuel damga basıldığı ve damga sayısının güncellendiği gösterilir.
  4. Müşterinin hak ettiği ödül varsa "🎁 Ödülü Kullan" butonuna basılır -> `RewardUsed` olayı kaydedilir ve ödül sayısı güncellenir.
* **Seslendirilecek Metin:**
> *"Şimdi arkadaşım Zehra'nın geliştirdiği ve sisteme entegre ettiğimiz Kasiyer Ekranı'na (`/Desk`) geçelim.*  
>  
> *Kasada duran personel, işletme şubesini seçtikten sonra müşterinin telefon numarası, e-postası veya kart ID'si ile anında arama yapabiliyor.*  
>  
> *Arama sonucunda müşterinin güncel damga ilerlemesi, toplam topladığı damga sayısı ve hak ettiği kullanılabilir ödül miktarı görüntüleniyor.*  
>  
> *Kasiyer, NFC kullanamayan müşteriler için '1 Damga Bas' butonuyla güvenli manuel damga basabiliyor; müşteri hak ettiği ikram kahvesini almak istediğinde ise 'Ödülü Kullan' butonuyla ödülü tek tıkla düşebiliyor. Böylece hem müşteri hem de işletme tarafındaki döngü kusursuz şekilde tamamlanmış oluyor."*

---

### [04:30 – 05:00] Bölüm 6: Web API Uç Noktaları ve OpenAPI Sözleşmesi
* **Ekranda Ne Olacak:** Swagger UI (`/swagger`) ve ardından VS Code'da `contracts/openapi-v1.json` ve `CustomerController.cs`.
* **Ne Yapılacak:** Swagger'da `/api/v1/me/cards` ve `/api/v1/tap` uç noktaları gösterilir; ardından VS Code'daki kodlar gösterilir.
* **Seslendirilecek Metin:**
> *"Aynı iş mantığını kardes iOS istemcimizin de kullanabilmesi için Web API tarafına taşıdık. Swagger dokümantasyonumuzda görebileceğiniz gibi:*  
>  
> *`GET /api/v1/me/cards` uç noktası müşterinin sahip olduğu tüm kartları ve soğuma durumlarını JSON olarak döner.*  
> *`POST /api/v1/tap` uç noktası ise iOS cihazından NFC okutulduğunda aynı güvenlik ve ödül döngüsünü işleterek güncel kart sonucunu iletir.*  
>  
> *Ayrıca `contracts/openapi-v1.json` sözleşmemiz iOS projesi için tek doğruluk kaynağı (Single Source of Truth) olarak güncellenmiştir."*

---

### [05:00 – 05:35] Bölüm 7: Birim Testleri ve Kapanış
* **Ekranda Ne Olacak:** Terminal penceresi tam ekran.
* **Ne Yapılacak:** Terminalde `dotnet test` komutu çalıştırılır ve tüm testlerin yeşil geçtiği gösterilir (79 passed).
* **Seslendirilecek Metin:**
> *"Son olarak geliştirdiğimiz tüm bu iş kurallarının ve güvenlik mantığının xUnit birim testlerini çalıştıralım.*  
>  
> *(Terminalde `dotnet test` komutu girilir)*  
>  
> *Gördüğünüz gibi; SHA-256 anahtar doğrulama, soğuma süresi ihlalleri, hedef damga ödül döngüsü sıfırlaması, DTO validasyonları ve otomatik kayıt mantığı dahil olmak üzere toplam 79 birim testimizin tamamı yeşil olarak hatasız geçmiştir.*  
>  
> *Böylece 4. haftamızı müşteri mobil arayüzü, NFC tokmak akışı ve kasiyer masasıyla eksiksiz şekilde tamamladık. Bizi dinlediğiniz için teşekkür ederiz."*
