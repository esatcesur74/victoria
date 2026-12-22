# İskele krizi (POL-57) ve merkeze şikâyet (POL-58)

## POL-57 Üç taraflı ayrıcalık krizi

Kod `src/Sim/Politics/PrivilegeCrisis.cs`, test `PrivilegeCrisisTests`. Komut `privilege_crisis neutral|retaliate|compromise`.

Bir ortak (Venedik ya da Amsterdam) iskele ayrıcalığını tutarken öbürü aynı iskeleyi istiyorsa ve İzmir'le duruşu en az 55 ise kriz açılır. Öbür ortağın isteği kendi gözlenebilir ihtiyacına bakar: Amsterdam "premium" duruşta, Venedik açıksız. Fransız konsolosu da krize katılır. Her ayrıcalık için en çok bir kriz açılır. Karar penceresi 8 haftadır; yanıtsız kalırsa tarafsızlık bedelsiz uygulanır.

| Seçenek | Bedel | Ayrıcalık sahibi | İtirazcı | Fransa | Yol çarpanı (52 hafta) |
|---|---|---|---|---|---|
| Tarafsız | — | −2 | −2 | 0 | yok |
| Misilleme | — | +3 | −8 | −2 | itirazcı ×0.92 |
| Uzlaşma | 300 | −2 | +2 | +2 | ikisi de ×1.02 |

Misilleme sahibi en çok memnun eder ama itirazcıyı kaybettirir. Uzlaşma para ister, iki ortağı da yolda tutar. Tarafsızlık bedelsizdir ama herkesi biraz kırar. Sayılar varsayımdır.

## POL-58 Mahalleden merkeze itiraz

Kod `Petitions` (`Escalation`, `Escalate`, `Settle`), test `PetitionCentreTests`. Komut `petition_centre bread|jobs`.

- Ortak dilekçe yanıtsız kalır, sözü tutulmaz ya da reddedilirse iki mahalle şikâyeti İstanbul'a taşır. Bir tür için aynı anda tek şikâyet açık olabilir.
- 13 hafta içinde uzlaşma (250 akçe) dosyayı cezasız kapatır. Sıkıntı 2 hafta geçerse de cezasız kapanır.
- Yanıt verilmezse Divan bir kez kınar: itibar −3.
- Dilekçenin kendi zümre cezası tekrarlanmaz. Mahalle dilekçeleri ve eski kayıtlar merkeze taşınmaz. Görev devrinde açık şikâyet halefe geçer.
