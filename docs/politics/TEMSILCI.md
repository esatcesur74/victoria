# Temsilcinin hesabı (POL-11)

Oyun dengesi varsayımıdır.

`appoint_steward` (hedef zümre, seçim vaat). Vaat görev başında seçilir ve 52 hafta değişmez. Değerlendirme görev sonunda bir kez yapılır.

| Zümre | Olağan vaat (`standard`) | İddialı vaat (`ambitious`) |
|---|---|---|
| Tüccarlar | 39 hafta ≥ 75 birim deniz ticareti | 39 hafta ≥ 100 birim |
| Loncalar | 39 hafta iki mahallede ekmeğin ≥ %90'ı | 39 hafta ekmeğin tamamı |
| Sonuç | Başarı +3 itibar, başarısızlık −3 | Başarı +6, başarısızlık −6 |

- **Başarı:** aynı zümre 26 hafta içinde 300 akçeye (normalde 600) ve memnuniyet şartı olmadan yeniden atanabilir.
- **Başarısızlık:** o zümre 52 hafta temsilci veremez; diğer zümre atanabilir.
- Eski komut (seçimsiz) olağan vaattir; davranış POL-10 ile aynı (mevcut `CivicTests` geçiyor).

402/402 test; bölgesel `balance.csv` POL-10 ile birebir aynı.
