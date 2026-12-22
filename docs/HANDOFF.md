# İş devri

Depo kökünden PowerShell ile çalıştır.

```powershell
.\scripts\Coordination.ps1 -Refresh
```

Komut origin'deki üç dalın son durumunu alır. Dosya değiştirmez, birleştirme yapmaz. Ağsız kullanım için `-Refresh` seçeneğini çıkar. Ortak pano ve devir notları yalnız gönderilmiş değişiklikleri yansıtır. Sohbetler veya kaydedilmemiş işler kendiliğinden aktarılmaz.

Her kol yalnız kendi `docs/handoff/<kol>.md` dosyasını günceller. Durumu, değişen yolları, test komutunu ve sonucu, açık riskleri ve sıradaki işi yaz. Son commit kimliği komut tarafından gösterilir.

## Her görevde ortak panoyu güncelle

PowerShell 7 ile kendi dalında çalış. `Coordination.ps1 -Refresh` uzak panoyu okur. Yerel `docs/TASKS.md` dalın önceki kopyası olabilir. Kendi devir notuna sonuç, dosyalar, test ve sıradaki işi yaz. Tamamlanan işi ve devir notunu kendi dalına göndermeden Dalda işareti koyma.

```powershell
.\scripts\Coordination.ps1 -Refresh
# Örnek önizleme. Gerçek görev numarasını ve açıklamayı kullan.
.\scripts\Update-Task.ps1 -Task ECO-08 -Status Sürüyor -Note 'Hat kapanma senaryosu hazırlanıyor' -Preview
# Önizlemeyi kontrol et. Yayımlamak için -Preview seçeneğini kaldır.
```

- Başlarken Sürüyor, eksik işte Kısmi, engel varsa Bekliyor kullan. Bitince Dalda ile test sonucunu ve varsa riski yaz. Bitti durumunu entegrasyon sorumlusu ortak sürümde doğruladıktan sonra verir.
- Her iki kol **her görev sonunda** bu komutu gerçek sonuçla ve önizleme seçeneği olmadan çalıştırır. Kanıt olarak gönderilmiş dal HEAD kimliği kullanılır. Başarılı pano commitini kullanıcıya bildir. `Coordination.ps1 -Refresh` ile durumu kontrol et. Gönderim başarısızsa tamamlandı sayma.
- Komut yalnız ortak panodaki ilgili satırı ayrı bir commit ile yayımlar. Oyun kodu taşınmaz. Başka satır eşzamanlı değişirse son pano üzerinden tekrar dener. Aynı satır değişirse elle kontrol için durur. Özellik dalındaki pano kopyasını elle düzenleme.
- Ortak çalışma ağacında kod değişikliğine başlamadan önce `git fetch origin balance/fixes-v1` ve `git merge --ff-only origin/balance/fixes-v1` ile yayımlanan satırları al. Ayrışma varsa geçmişi zorla değiştirme.

## İnceleme ve entegrasyon

Entegrasyonu Claude yürütüyor. Güncel dal uçları, birleşim sırası ve yeni görev grupları için [ortak devir notuna](handoff/integration.md) bak. Ekonomi ve siyaset kendi dal notlarını günceller. Ortak dosyaların birleştirilmesi ve ortak sürümde doğrulama entegrasyon sorumlusundadır.

1. Karşı dalın farkını örneğin `git diff origin/balance/fixes-v1...origin/feature/politics` ile incele. Bulguları dosya konumlarıyla bildir.
2. Ortak dosya çakışması olmasa da kayıt biçimi ve ekonomik etkileri birlikte denetle. Özellik dallarını sırayla temiz bir entegrasyon alanında sınayarak ilerle. Yerel görsel değişikliklerin bulunduğu ana klasöre doğrudan birleştirme yapma.
3. Ortak dal için hedefi açıkça `balance/fixes-v1` seç. GitHub varsayılanı `main` olabilir. Tam testlerden sonra entegrasyon sonucunu ve yeni görevleri panoya işle.
