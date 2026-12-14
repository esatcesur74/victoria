# İş devri

Depo kökünden PowerShell ile çalıştır.

```powershell
.\scripts\Coordination.ps1 -Refresh
```

Komut origin'deki üç dalın son durumunu alır. Dosya değiştirmez, birleştirme yapmaz. Ağsız kullanım için `-Refresh` seçeneğini çıkar. Ortak pano ve devir notları yalnız gönderilmiş değişiklikleri yansıtır. Sohbetler veya kaydedilmemiş işler kendiliğinden aktarılmaz.

Her kol yalnız kendi `docs/handoff/<kol>.md` dosyasını günceller. Durumu, değişen yolları, test komutunu ve sonucu, açık riskleri ve sıradaki işi yaz. Son commit kimliği komut tarafından gösterilir.

## İnceleme ve entegrasyon

1. Karşı dalın farkını örneğin `git diff origin/balance/fixes-v1...origin/feature/politics` ile incele. Bulguları dosya konumlarıyla bildir.
2. Ortak dosya çakışması olmasa da kayıt biçimi ve ekonomik etkileri birlikte denetle. Özellik dallarını sırayla temiz bir entegrasyon alanında sınayarak ilerle. Yerel görsel değişikliklerin bulunduğu ana klasöre doğrudan birleştirme yapma.
3. Ortak dal için hedefi açıkça `balance/fixes-v1` seç. GitHub varsayılanı `main` olabilir. Tam testlerden sonra entegrasyon sonucunu ve yeni görevleri panoya işle.
