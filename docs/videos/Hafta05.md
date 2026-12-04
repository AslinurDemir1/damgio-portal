# Hafta 05 — Video Kayıt Senaryosu ve Konuşma Metni

**Dosya:** `Hafta05_Damgio.mp4` · **Hedef Süre:** 5:30 – 6:00 dk  
**Lider / Sunan:** Aslınur Demir *(W1–5 liderliği kapanışı)*  

---

## 🎬 Video Öncesi Hazırlık

1. **Uygulamayı Çalıştır:**  
   `.\run.ps1` veya `dotnet run --project src/Damgio.Web` ile uygulamayı başlatın.
2. **Tarayıcı Sekmelerini Hazırla:**
   - **Sekme 1:** Ana sayfa (Admin hesabı `admin@damgio.com` / `Admin123*` ile giriş yapılmış).
   - **Sekme 2:** `/Admin` (Canlı sistem KPI dashboard ve son hareketler).
   - **Sekme 3:** `/Devices` (NFC sayaç cihazları listesi ve yeni cihaz ekleme / anahtar yenileme).
   - **Sekme 4:** `/Admin/Reports` (İşletme & tarih filtreli raporlar, NFC vs Manuel barı ve CSV indirme).
   - **Sekme 5:** `/Desk` (Kasiyer ekranı: Ad soyad / telefon araması ve manuel damga/ödül).
   - **Sekme 6:** GitHub commits / PR ekranı (`aslinur` dalı ve 6. hafta liderlik devri).
3. **Terminal:** `dotnet test` çalıştırmaya hazır temiz bir terminal penceresi.

---

## 🎙️ Sahne Sahne Çekim ve Konuşma Rehberi

### [00:00 – 00:45] Bölüm 1: Giriş ve 5. Hafta Hedefleri
* **Ekranda:** Ana sayfa ve üst menü (`NFC Cihazlar`, `Raporlar`, `Kasa Paneli`).
* **Konuşma:**
> *"Merhaba hocam, BLM4581 Ağ Tabanlı Teknolojiler ve Uygulamaları dersi için geliştirdiğimiz Damgio Portal projesinin 5. hafta tanıtım videosuna hoş geldiniz. Ben Aslınur Demir.*  
>  
> *Geçtiğimiz 4. haftada müşterilerimizin kullandığı `/s/{slug}` mobil damga kartını, NFC dokunma akışını ve kasiyer ekranının temelini tamamlamıştık. Bu 5. haftamızda ise sistemin yönetim, güvenlik ve raporlama ayaklarını tamamladık: Admin canlı KPI dashboard'u, işletme bazlı metrik raporlama ve CSV dışa aktarma, NFC tokmak cihaz yönetimi ve anahtar rotasyonu, son olarak da `/Desk` kasiyer panelinde şube yetki güvenliğini geliştirdik."*

### [00:45 – 02:00] Bölüm 2: NFC Sayaç Cihazları ("Tokmak") Yönetimi (`/Devices`)
* **Ekranda:** `/Shops/Details/1` -> `NFC Sayaç Cihazları` kartı ve `/Devices/Create`.
* **Ne Yapılacak:**
  1. `/Devices` listesinde tohumlanmış cihazın (`Kasa 1 NFC Tokmak`) yalnızca SHA-256 özet önizlemesinin göründüğünü göster.
  2. `+ Yeni NFC Cihazı Ekle` ile "Masa 3 NFC" cihazı oluştur -> açılan sarı uyarı kutusunda **tek seferlik** düz anahtar ve tam NTAG URL'sinin gösterildiğini, `Tarayıcıda Test Et` ile doğrudan çalışabildiğini vurgula.
  3. `Anahtar Yenile` butonuna basarak `RotatedAt` tarihinin güncellendiğini ve eski anahtarın geçersiz kılındığını göster.
* **Konuşma:**
> *"İlk olarak Mühendislik El Kitabımızdaki `Devices` tablomuzu tam yönetilebilir hale getirdik. Karar D09 gereği fiziksel NFC tokmakların gizli anahtarları veritabanında asla açık metin olarak tutulmaz; yalnızca SHA-256 özeti saklanır.*  
>  
> *Yeni bir cihaz eklediğimizde sistem kriptografik olarak güvenli bir anahtar üretir, veritabanına sadece özetini yazar ve NTAG etiketine yazılacak tam `/s/{slug}/tap?k=...` adresini yöneticiye yalnızca bir kez gösterir. Etiket kaybolursa veya değiştirilirse 'Anahtar Yenile' butonu ile tek tıkla anahtar rotasyonu yapılabilir."*

### [02:00 – 03:30] Bölüm 3: Admin Canlı KPI Paneli, Raporlama ve CSV Dışa Aktarma (`/Admin` & `/Admin/Reports`)
* **Ekranda:** `/Admin` dashboard ve `/Admin/Reports`.
* **Ne Yapılacak:**
  1. `/Admin` üzerinde canlı KPI kartlarını (İşletme, Müşteri Kartı, Toplam Damga, NFC vs Kasa Manuel dağılımı, Kazanılan/Kullanılan/Bekleyen Ödüller) ve Son Hareketler tablosunu göster.
  2. `/Admin/Reports` sayfasına geç, zaman aralığı (`Son 7 Gün` / `Son 30 Gün`) ve işletme filtresi uygula.
  3. NFC vs Kasa Manuel ilerleme çubuğunu, İşletme Bazlı Performans tablosunu ve Günlük Aktivite özetini göster.
  4. `CSV Rapor İndir` butonuna tıkla ve `.csv` dosyasının indirildiğini göster.
* **Konuşma:**
> *"Şimdi Admin Yönetim Paneli ve Raporlama ekranımıza geçelim. `/Admin` ana ekranında artık veritabanından canlı hesaplanan özet KPI metrikleri ve son damga/ödül hareketleri yer alıyor.*  
>  
> *Detaylı Raporlar sayfasında ise işletme ve tarih aralığı filtreleriyle hangi şubede kaç kart açıldığını, damgaların yüzde kaçının NFC dokunması yüzde kaçının kasa manuel işlemi olduğunu ve kazanılan ödüllerin kullanım oranını takip edebiliyoruz. Ayrıca yöneticiler bu raporu tek tıkla UTF-8 BOM uyumlu CSV olarak indirip Excel'de analiz edebiliyor."*

### [03:30 – 04:20] Bölüm 4: Kasiyer Paneli (`/Desk`) Güvenlik ve Arama İyileştirmeleri
* **Ekranda:** `/Desk` ve `DeskController.cs` kodu.
* **Ne Yapılacak:**
  1. Arama kutusuna müşteri adı (`Demo`) yazıp Ad Soyad ile anında sonuç geldiğini göster.
  2. Kodda `CanAccessShopAsync` ve `BeginTransactionAsync` ile `AddStamp` / `RedeemReward` aksiyonlarının şube yetkisi ve transaction koruması altına alındığını göster.
* **Konuşma:**
> *"4. haftada ekip arkadaşım Zehra ile başlattığımız Kasiyer Paneli (`/Desk`) tarafında da 5. haftada önemli güvenlik ve kullanım iyileştirmeleri yaptık. Artık kasiyerler müşteriyi sadece telefon veya e-posta ile değil ad soyad ile de arayabiliyor. Ayrıca `AddStamp` ve `RedeemReward` işlemlerinde kasiyerin o şubeye `ShopMembers` üzerinden yetkili olup olmadığı sunucu tarafında doğrulanıyor ve işlemler transaction içinde gerçekleştiriliyor."*

### [04:20 – 05:10] Bölüm 5: Ekip Görev Paylaşımı, Liderlik Devri ve Birim Testleri
* **Ekranda:** `docs/tasks/Hafta05.md` ve terminalde `dotnet test`.
* **Ne Yapılacak:** Terminalde `dotnet test` çalıştırılır ve tüm testlerin geçtiği gösterilir.
* **Konuşma:**
> *"5. haftayla birlikte benim 1–5. haftalar arası proje liderliği dönemim tamamlanıyor; 6. haftadan itibaren liderliği ekip arkadaşım Zehra Vural devralacak. Zehra bu hafta hazırladığım PR'ı inceleyip merge edecek ve Web API için `/api/v1/auth/token` JWT kimlik doğrulama katmanını iOS istemcisiyle entegre edecek.*  
>  
> *Son olarak terminalde birim testlerimizi çalıştıralım: gördüğünüz gibi yeni eklediğimiz cihaz anahtar üretimi, metrik hesaplama ve CSV güvenlik testleri dahil tüm testlerimiz hatasız geçmiştir. Teşekkür ederiz."*
