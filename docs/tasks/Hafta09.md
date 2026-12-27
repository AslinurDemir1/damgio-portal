# Hafta 09 — Görevler (14 – 20 Aralık 2026)

**Lider:** Zehra Vural *(6–9. haftalar)*  
**Video:** `Hafta09_Damgio.mp4` → Drive

## 9. Hafta Hedefi
7. haftadan devreden **güvenlik incelemesini** tamamlamak ve bulunan açıkları testle birlikte kapatmak.

## Bulgular ve düzeltmeler

| Bulgu | Düzeltme |
|---|---|
| Kilitlenen ya da rolü alınan kullanıcının JWT'si süresi dolana kadar (120 dk) çalışıyordu. | Token'a güvenlik damgasının SHA-256 özeti (`ssh`) eklendi; her API isteğinde güncel damgayla karşılaştırılıyor. Uyuşmazsa 401. |
| Web'deki `/s/{slug}/tap` damga kuralını kendi içinde tekrar ediyordu; eşzamanlı dokunuşlarda isteklerden biri sunucu hatası alabiliyordu. | API ve kasa gibi `StampRules` + transaction + satır kilidi; kart açma `ON CONFLICT DO NOTHING`. |
| Yeni bir sayfaya `[Authorize]` eklemek unutulursa fark edilmiyordu. | `Week9Tests` bütün controller'ları tarıyor; herkese açık olanlar açık bir listede. |

## Testler
- [x] `Week9Tests.cs`: yetki taraması, damga özeti kuralları.
- [x] `EndToEnd/SecurityEndToEndTests.cs`: kilitli hesap, alınan kasiyer rolü, 5 eşzamanlı dokunuş.
- [ ] **Yerelde doğrulama:** `DAMGIO_E2E_CONNECTION` tanımlıyken `dotnet test`.

## Not
Bu sürümden önce alınmış token'lar geçersiz olur; kullanıcılar bir kez yeniden giriş yapar.
