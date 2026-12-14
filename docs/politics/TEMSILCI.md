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

## Başarısız temsilci kararı (POL-32)

Vaat tutulmazsa ceza hemen kesilmez. Vali 8 hafta içinde karar verir (`steward_decision`, Choice `keep` ya da `replace`):

| Karar | Merkez itibarı | Yerel güven | Sonrası |
|---|---|---|---|
| Tut | −(ödül + 3) | zümre +4, 52 hafta | Aynı zümre yeni dönem, olağan vaat, başarılı hafta sıfırdan |
| Değiştir | −ödül | zümre −4, 52 hafta | Zümre 52 hafta temsilci veremez |
| Karar yok | 8 hafta sonra "değiştir" uygulanır | | |

- Her dönem bir kez yargılanır (`Term`, `LastJudgedTerm`). Tutulan temsilcinin eski başarısızlığı yeni dönemde tekrar ödenmez.
- Karar beklerken yeni atama yapılamaz.
- Güven terimi `EstateSystem` hedefinde tek kez eklenir (`Steward.Trust`).
- Eski kayıtlarda `Decisions` kapalıdır; başarısızlık eskisi gibi hemen cezalanır.
- Oyun varsayımı: rakamlar denge içindir, tarihsel kayda dayanmaz.
