using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Politics;

namespace Victoria.UI;

/// City notices in English. The simulation writes its log in Turkish; each line below pairs the opening of one
/// notice with its English wording, and {0}, {1}… stand for the names and numbers inside it. Whatever follows
/// the matched part (option lists, fine print) is left out: the decision card shows it.
public static partial class Notices
{
    private const string Table = """
        {0} · {1} kişi ayrıldı => {0}: {1} people have left. Guilds and ulema lament the empty streets.
        {0} · {1} kişi geldi => {0}: {1} people have arrived. Guilds fear the competition, merchants like the cheap labour.
        İstanbul iaşe kotası tamamlandı => The grain quota for Istanbul is met.
        İstanbul'un ek talebinin süresi => The time for Istanbul's extra demand has run out.
        Mal bildirimi ve itiraf: {0} akçe => Declaration of property: {0} akçe in bribes were confessed and returned.
        Muafiyetler satıldı: zenginler ödemeden kurtuldu, hazineye {0} akçe => Exemptions were sold: the rich escaped payment and {0} akçe more reached the treasury.
        Harp masrafı tüccarlardan borç alındı: bir yıl haftada {0} akçe => The cost of war was borrowed from merchants: {0} akçe a week for a year.
        Harp masrafı imdad => The cost of war was raised as a levy from guilds and people.
        Harp masrafı hazineden ödendi ({0} akçe) => The treasury paid the cost of war ({0} akçe).
        Amsterdam naipleri pamuk açığı yüzünden alış fiyatını %{0} => Short of cotton, the regents of Amsterdam pay {0}% more for it.
        {0} müdahalesi merkeze bildirildi: itibar +{1}. => You reported the meddling of {0} to the capital: reputation +{1}.
        {0} aracısı sürüldü; {1} kırgın => The agent of {0} was banished. The {1} are offended.
        {0} teklifi sessizce geri çevrildi => The offer of the {0} was quietly refused.
        {0} teklifine yanıt verilmedi => The offer of the {0} went unanswered and was withdrawn.
        {0} dilekçesi sınırlı olarak kabul edildi; cemaat {1} akçe => The petition of {0} was granted in part, for a fee of {1} akçe.
        {0} dilekçesi sınırlı olarak => The petition of {0} was granted in part.
        {0} dilekçesi kabul edildi; cemaat {1} akçe => The petition of {0} was granted, for a fee of {1} akçe.
        {0} dilekçesi kabul edildi => The petition of {0} was granted.
        {0} hocası onun olağanüstü zeki => A tutor finds one of the children uncommonly bright.
        {0} pazarda borçlanmış => {0} has run up a debt in the market.
        {0} sık sık hastalanıyor => {0} is often ill. The physician advises country air.
        {0} mahalle çocuklarıyla kavgadan => {0} came home hurt from a fight in the street.
        {0} yaşında {1} hastalığından öldü => A member of the family has died of illness.
        {0}: Tutumlu. => {0} has grown up thrifty.
        {0}: Mirasyedi. => {0} has grown up a spendthrift.
        {0}: Cazibeli. => {0} has grown up charming.
        {0}: Zeki. => {0} has grown up clever.
        {0}: Muttaki. => {0} has grown up pious.
        {0}: Sağlam. => {0} has grown up hale.
        {0}: Zayıf bünye. => {0} has grown up frail.
        {0} affedildi: komplo => The {0} were pardoned and the plot has dissolved.
        Soruşturma komployu çözdü: elebaşı {0} => The inquiry uncovered the plot: the {0} were punished.
        {0} İstanbul'u ikna etti => The {0} have persuaded Istanbul.
        {0} komplosu İstanbul'da çürütüldü => The plot of the {0} was refuted in Istanbul.
        Komplo: {0} ve destekçilerinin => The {0} and their friends plotted against you: you are dismissed.
        Rüşvet kaydı ikinci kez => A second bribe has come to light: you are dismissed.
        İtibar 10'un altına düştü => Your reputation fell below 10: you are dismissed at once.
        Üç yıllık değerlendirme: itibar 30'un => The three-year review: a reputation below 30. You are dismissed.
        1700: şehir defteri kapandı => 1700: the city's ledger is closed.
        {0}: yeni {1} ({2}.) iş başında => {0} has a new ruler; the aims of its court stand.
        İki mahalle dilekçesine söz verildi. Süre: {0} hafta => A promise was made to both districts: {0} weeks to keep it.
        {0} (itiraz sonucu): => After objections, the court of {0} has decided.
        {0} Seçenekler: => An affair of state waits for your decision.
        {0} hafta içinde karar ver: => The war asks a decision of you.
        Müfettiş rüşveti ortaya çıkardı ({0}, {1} akçe) => The inspector uncovered a bribe of {1} akçe from the {0}. A second one will cost you the office.
        Bir muhbir rüşveti merkeze bildirdi ({0}, {1} akçe) => An informer reported a bribe of {1} akçe from the {0}. A second one will cost you the office.
        Kötü hasat => A bad harvest
        Akçenin ayarı => The debasement of the akçe
        Tütün ve kahvehane yasağı => The ban on tobacco and coffeehouses
        Büyük İzmir depremi => The great earthquake of Izmir
        Girit Savaşı => The Cretan War
        Veba salgını => The plague
        Korsan tehdidi => The corsair threat
        Celali kaçkınları => Refugees from the Celali revolts
        Frenk konsolosluğu için => A Frankish consulate asks for leave to open
        Barış: sefer yetkisi sona erdi => Peace: the governor's powers of campaign have ended.
        Savaş: valiye geçici sefer yetkisi verildi => War: the governor is given powers of campaign and may raise a war levy.
        Savaş yılı: şehrin kendi harp masrafı {0} akçe => A year of war: it costs the city {0} akçe. Choose how to pay.
        Değirmen ustaları yeni öğütme düzenini => The master millers are ready to try a new way of milling.
        Öğütme denemesi tamamlandı => The milling trial is done. The new way can be spread.
        Yeni öğütme düzeni kuruldu => The new way of milling is in place; it needs 5% less wheat.
        Ek sevkiyat reddedildi => The extra shipment was refused. The yearly quota stands.
        Hat kapalı. Alacaklı => The route is closed. The lender can take no new bills.
        Kamu ambarından ek buğday => Extra wheat has left the public granary.
        Kefilli senet kapandı => The guaranteed bill has been settled.
        Merkeze taşınan şikâyet, => The complaint taken to the capital is closed: the hardship has passed.
        Merkeze taşınan şikâyette => The complaint taken to the capital has been settled.
        Müfettiş raporu: => The inspector's report: lax practices have hurt your reputation.
        Senet sicili kuruldu => A register of bills is set up. Weekly discount halves and the yearly limit rises.
        Soruşturma kanıt bulamadı => The inquiry found no proof. The plotters have covered their tracks and hurry on.
        Soruşturma başladı: {0} hafta, başarı şansı %{1}. => The inquiry has begun: {0} weeks, {1}% chance.
        Surat imtiyaz teklifi yanıtsız => Surat's offer of a concession went unanswered and has lapsed.
        Surat imtiyazı kabul => The Surat concession is accepted.
        Surat imtiyazı reddedildi => The Surat concession is declined.
        Surat imtiyazının süresi => The Surat concession has run out.
        Surat liman görevlileri {0} hafta gümrük imtiyazı teklif ediyor: {1} akçe => Surat's port officials offer a customs concession: {0} weeks for {1} akçe.
        Ticaret güvencesi verildi => Trade is guaranteed again. The limits on shipments are lifted.
        Vakıf faizi eksik => The interest due to the foundation was paid short. The rest will be collected.
        Vakıf faizinin geciken => The overdue interest to the foundation is paid.
        Vali karardan çekildi => The governor stepped aside; the kadı decided.
        Vergi taahhüdü bir yıl => The tax pledge holds for a year, even if the project is delayed.
        Yanıtlanmayan kayırma => An unanswered complaint of favouritism reached the capital. Reputation −2.
        Ödeme krizi 26 hafta => A crisis of payments squeezed the merchant routes and trade with Amsterdam for 26 weeks.
        Üç yıllık değerlendirme: => The three-year review: your term is renewed.
        İki hatta tahsilat => Two routes have paid up. Look in the treasury ledger to set up a register of bills.
        İki mahallede de başarılı => Bread was shared out well in both districts. The soup kitchens can now serve 30 units a week.
        İstanbul ek buğdayı teslim => Istanbul has received the extra wheat. The yearly quota stands.
        İstanbul'a ek buğday sözü => Extra wheat is promised to Istanbul. Late delivery costs 3 reputation.
        İstanbul 8 hafta içinde {0} birim => Istanbul asks for {0} more units of wheat within 8 weeks.
        Şeffaf inceleme yapıldı => An open inquiry was held. The books are clean.
        Şehir ambarı yenilendi => The city granary is rebuilt. Losses of wheat and barley are halved.
        Şehir ambarının yenilenmesi başladı. Süre {0} hafta => Work on the city granary has begun. It takes {0} weeks.
        Şikâyet örtbas edildi => The complaint was hushed up. An inspector may yet find it.
        Aktarma bekleme bedeli: {0} akçe => Waiting for transshipment cost {0} akçe.
        Ambar kapasitesi aşıldı: {0} {1} birim kayıp => The granary is over capacity: {1} units of {0} lost.
        Borcun {0}/{1} akçesi tahsil => {0} of {1} akçe of the debt has been collected.
        Borç kapandı => The debt is settled and the lender's trust is mended.
        Borç kesin kayıp yazıldı ({0} akçe) => The debt is written off: {0} akçe lost.
        Borç ödemesi {0} hafta gecikti => The debt payment is {0} weeks late.
        Cülus: {0} tahta çıktı. Yenilenecek => {0} has taken the throne. There are no privileges to renew.
        Cülus: {0} tahta çıktı. {1} imtiyaz {2} hafta => {0} has taken the throne. {1} privileges lapse unless renewed within {2} weeks.
        Divan şikâyete cevap alamadı: itibar −{0}. => The Divan had no answer to the complaint: reputation −{0}.
        Görev sona erdi: => The term is over. Open decisions pass to the successor.
        Görücüler geri çevrildi => The matchmakers were sent away; their houses took offence.
        Harp borcu merkez senedine => The war debt has been turned into a bill on the capital.
        Hazine {0} alacaklarını {1} akçeye => The treasury took over the claims of the {0} for {1} akçe.
        Hedef tamamlandı: {0} => Goal reached: {0}
        Kayırma şikâyeti: {0} iki yılda {1} kez => A complaint of favouritism: the {0} were favoured {1} times in two years.
        Kefil çekildi: {0} => The guarantor has withdrawn; credit is tighter in the market.
        Mal bildirimi: aile kesesi {0} akçe => Declaration of property: a family purse of {0} akçe was declared.
        Merkez {0} senedini ödeyemedi => The capital could not honour bill {0}. The merchants are offended.
        Merkeze {0} akçe taksit ödendi. Kalan {1} akçe => An instalment of {0} akçe went to the capital. {1} akçe remain.
        Merkeze {0} akçe ödendi. Kalan ertelenmiş borç {1} akçe => {0} akçe went to the capital. {1} akçe of deferred debt remain.
        Merkezle ödeme takvimi belirlendi. İlk taksit {0} akçe => A calendar of payments is agreed with the capital. The first is {0} akçe.
        Müfettiş {0} ihalesinde kayırma buldu: {1} akçe geri alındı, itibar −{2}. => The inspector found favouritism in a tender: {1} akçe returned, reputation −{2}.
        Müfettiş {0} örtbası ortaya => The inspector uncovered {0} hushed-up complaints.
        Müfettiş {0} yolsuzluğunu buldu => The inspector found one of your officers corrupt: dismissed, and your reputation suffers.
        Resmî açıklama: {0} sarrafının => A public statement: the queue at the bankers of {0} has gone.
        Senet gecikti. İtibar −5. {0} {1} akçe => A bill is overdue. Reputation −5; the {0} paid {1} akçe as guarantor.
        Senet için son 4 hafta. Ödenecek tutar {0} akçe => Four weeks are left on the bill: {0} akçe due.
        Söylenti sarrafa ulaştı: {0} mevduatı => The rumour has reached the bankers: deposits are being withdrawn in {0}.
        Söylenti yalanlandı => The rumour has been denied.
        Söylenti ( => A new rumour is going round the city.
        Taahhüt ikinci kez bozuldu. {0} hattına {1} hafta => A pledge was broken again. The route to {0} is under sanction for {1} weeks.
        Taksit aksadı. {0} akçe => An instalment was missed. {0} akçe carry over to the year's end; reputation −5.
        Vali Gündemi: {0} bırakıldı. => Agenda: {0} was abandoned.
        Vali Gündemi: {0} başladı ({1} hafta). => Agenda: {0} has begun ({1} weeks).
        Vali Gündemi: {0} tamamlandı. => Agenda: {0} is complete.
        Vali söz verdi: => The governor has given a promise.
        Valinin oğlu {0} yetişkin oldu. => {0}, the governor's son, has come of age.
        Valinin kızı {0} yetişkin oldu. => {0}, the governor's daughter, has come of age.
        Yalanlama tepti => The denial misfired: everyone knows the rumour is true.
        Yeni {0}: {1}. Şehrin imtiyazları => A new head of state: {1}. The city's privileges stand.
        Yerel bir aracı {0} adına {1} zümresine => A local agent is secretly handing out money to the {1} for {0}.
        Venedik artık İzmir'e => Venice now sees Izmir in a new light.
        Amsterdam artık İzmir'e => Amsterdam now sees Izmir in a new light.
        {0} geri döndü: => The {0} are back with their demand.
        {0} vergi payı istiyor. => The {0} want a share of the taxes.
        {0} kendi mahkemesi ve muhafızı istiyor. => The {0} want a court and guards of their own.
        {0} ortaklığı sona erdi. Net sonuç {1} akçe => The partnership is over. Net result: {1} akçe.
        {0}: aracılar => {0}: your envoys have been at work.
        {0} işten çıkarıldı. => {0} was dismissed.
        {0} akçe tazminat ödendi. {1} yaptırımı kalktı => {0} akçe in damages paid. The sanction of {1} is lifted.
        {0} peşin {1} akçe ödedi. => A tax farm is let: {1} akçe paid in advance.
        {0} aşevi 13 hafta hizmet => The soup kitchen of {0} will serve for 13 weeks.
        {0} dört haftadır yeterli ekmek => {0} has been short of bread for four weeks and asks for relief.
        {0} tahsilatı yeniden hazinede => The {0} is collected by the treasury again.
        {0} şikâyetleri merkeze ulaştı => Complaints about the {0} have reached the capital. Reputation −2.
        {0} · Dört haftalık istişare başladı => {0}: four weeks of consultation have begun.
        {0} · İnşaat başladı. Hazine payı {1} akçe => {0}: building has begun. The treasury pays {1} akçe.
        {0} kabul mektubu yola çıktı. {1} hafta => The letter accepting {0} is on its way: {1} weeks.
        {0} reddedildi. Karşı taraf bir yıl => {0} was refused. There will be no new offer for a year.
        {0} hafta için kabul edildi. => An agreement was accepted: {0} weeks.
        {0} gizlice {1} akçe teklif ediyor => The {0} secretly offer you {1} akçe.
        {0} hat kapandığı için askıya => {0} is suspended because the route is closed.
        {0} karşı tarafa ulaştı ve {1} hafta => {0} has arrived and holds for {1} weeks.
        {0} teklifi yanıtsız kaldı => The offer of {0} went unanswered.
        {0} teklifi: {1}. => An offer: {0}. Open the decisions to answer.
        {0} yürürlüğe giremedi => {0} could not come into force.
        {0} akçe karşılığında karşılıklı sona erdi => An agreement was ended by consent.
        {0} · Çeyrek teslimi {1}/{2}. => {0}: {1} of {2} delivered this quarter. A second breach brings sanctions.
        {0} denetimi başladı. 13 hafta => An audit of the {0} has begun: 13 weeks.
        {0} yaşında) göreve başladı => The governor has taken office.
        {0} hammadde tedariki ve üretim kapasitesi => The city's supply of raw materials and its output grew by 10%.
        {0} ile {1} haftalık mutabakat => An accord with {0} for {1} weeks.
        {0} limanı artık => The harbour of {0} has changed its standing among your rivals.
        {0} mutabakatı bozuldu => The accord with {0} is broken: ships return to the city and your reputation suffers.
        {0} mutabakatı süresini doldurdu => The accord with {0} has run out.
        {0} valinin Kızılbaş olduğu => The governor's hidden faith is known. The ulema will not forget it.
        {0} vergi kararı 13 hafta => A tax decision cannot be changed for 13 weeks.
        {0} yeni bir sıfat kazandı: {1}. => The governor is now known as {1}.
        {0} öldü. Halef için {1} hafta => The governor is dead. {1} weeks to settle the succession.
        {0} · Yerel hizmet borcu kapandı => {0}: the debt for local services is settled.
        {0} · Yerel hizmetler için ödeme => {0}: a payment for local services was missed.
        {0} üretim yatırımı başladı => An investment in output has begun.
        {0} dilekçesi: ekmek yetmiyor => A petition from {0}: there is not enough bread.
        {0} dilekçesi: iş kaybı => A petition from {0}: people are losing their work.
        {0} dilekçesi çözüldü => The petition of {0} is resolved.
        {0} dilekçesi sözü tutulmadı => The promise made to {0} was not kept.
        {0} dilekçesi reddedildi => The petition of {0} was dismissed.
        {0} dilekçesi yanıtsız => The petition of {0} went unanswered.
        {0} dilekçesine söz verildi. Süre: {1} hafta => A promise was made to {0}: {1} weeks to keep it.
        İki mahalle ortak dilekçe => Two districts sent a petition together.
        İki mahalle şikâyetini İstanbul'a taşıdı. {0} hafta => Two districts have taken their complaint to Istanbul. Settle within {0} weeks.
        {0} tutuldu: => {0} was hired.
        {0} yakalandı: itibar −{1} => {0} was caught: reputation −{1}.
        {0} ücret alamadı => {0} was not paid and has left.
        {0} tarafı ambargonun kalkması için {1} akçe => {0} offers {1} akçe for an end to the embargo.
        {0} panayırı · Teslim {1}/{2} => The fair at {0}: {1} of {2} delivered.
        {0} panayırı için {1} akçe => {1} akçe set aside for the fair at {0}.
        {0} dilekçe verdi => A community has handed in a petition.
        {0} desteği toparlandı => {0} has come round and withdrawn its objection.
        {0} itirazı kabul edildi => The objection of {0} was accepted. The central share is now 20%.
        {0} itirazı sonuçsuz => The objection of {0} came to nothing. Reputation −2.
        {0} karşı teklifi kabul etti => {0} accepted your counter-offer.
        {0} karşı teklifi reddetti => {0} refused your counter-offer.
        {0} merkez payına itiraz => {0} objects to the central share. Lower it, or win support, within 13 weeks.
        {0} yatırımı için merkezden {1} akçe => The centre has set aside {1} akçe for {0}.
        {0} · Esnaf ile tüccar anlaşmazlığı => {0}: the quarrel of guilds and merchants was left to fester. Both are offended.
        {0} · Esnaf ile tüccar arasında anlaşmazlık: {1} hafta => {0}: guilds and merchants have fallen out. Mediate within {1} weeks.
        {0} · Esnaf ile tüccar uzlaşması bozuldu => {0}: the peace between guilds and merchants has broken down.
        {0} · Karar verilmedi. Merkez payı {1} hafta => {0}: no decision was made. The central share is halved for {1} weeks.
        {0} · Merkez borcunun {1} akçesi => {0}: {1} akçe of the debt to the centre was paid.
        {0} · {1} {2} hafta himaye => {0}: the {1} will enjoy your patronage for {2} weeks.
        {0} · {1} ayaklanmanın eşiğinde. {2} hafta => {0}: the {1} are on the brink of revolt. Decide within {2} weeks.
        {0} · {1} hoşnutsuz => {0}: the {1} are discontented.
        {0} · {1} yerel ağırlığı %{2} oldu => {0}: the {1} now hold {2}% of local power.
        {0} · {1} bastırılamadı => {0}: the {1} could not be put down. Reputation −3.
        {0} · {1} bastırıldı => {0}: the {1} were put down. Reputation −1.
        {0} · {1} direnişe geçti => {0}: the {1} are in open resistance.
        {0} · {1} tavizle yatıştı => {0}: concessions have calmed the {1}.
        {0} · {1} birim {2} yola çıktı => {0}: {1} units of {2} are on their way.
        {0} · {1} birim {2} teslim edildi => {0}: {1} units of {2} delivered.
        {0} ikmali sona erdi · {1} birim, {2} akçe => The supply of {0} is over: {1} units for {2} akçe.
        {0} şehrinden {1} kişi {2} mahallesine => {1} people from {0} have settled in {2}.
        {0} karşı teklif: => Your counter-offer is with the city council.
        {0} için {1} aileden görücü geldi => {1} houses have sent matchmakers for {0}.
        {0}, {1} ailesinden {2} ile evlendi => {0} has married {2}, of the {1}.
        {0} akçe, {1}): => An inheritance has been shared out by the law of the city.
        {0} kendi hedefine ulaştı => {0} has reached its own goal.
        {0} hafta içinde karar verilecek: => A foreign court is about to decide. You may send an envoy.
        {0} ve {1}'in bir oğlu oldu: {2}. => {0} and {1} have a son: {2}.
        {0} ve {1}'in bir kızı oldu: {2}. => {0} and {1} have a daughter: {2}.
        {0} yeni hükümdar adına yenilendi ({1} akçe). => A privilege was renewed under the new ruler ({1} akçe).
        {0} yenilenmedi ve düştü => A privilege was not renewed and has lapsed.
        {0} kişi taşındı. Yeni mahalle · {1} => {0} people have moved to {1}.
        {0} kişi iş ve düşük kira için taşındı. Yeni mahalle · {1} => {0} people moved to {1} for work and cheaper rent.
        {0} İkinci rüşvet kaydı => A second bribe has come to light: you are dismissed.
        Aynı dosyadan bir rüşvet daha => The same file held another bribe. It has to be paid back as well.
        {0} hazineye {1} akçe verdi. Kefil {2}. => The {0} lent the treasury {1} akçe.
        {0} ailesi {1} için istenen kızı vermedi => A house has refused its daughter to {1}.
        {0} hastalığına yakalandı. => Someone in the family has fallen ill. Choose the treatment.
        {0} hastalığını atlattı => A member of the family has recovered.
        {0} için elçi yola çıktı: => An envoy is on the way to {0}.
        {0} için {1} akçe nişane => A gift of {1} akçe was sent to {0}. Influence will slowly return.
        {0} İzmir'le yeni görüşmeleri {1} hafta => {0} has broken off talks with Izmir for {1} weeks.
        {0} aracısından {1} akçe pay => You took {1} akçe from the agent of {0}. The money keeps flowing.
        {0} ile itibar onarıldı => Relations with {0} are mended.
        {0} onarım teklifi zamanında => The offer to {0} went unanswered. The door is closed.
        {0} onarım kapısını açık bıraktı => {0} has left the door open for {1} weeks.
        {0} için bir yıllık senet yetkisi => Bills may be drawn on {0} for a year.
        {0} yetkisi doldu. Toplam avans {1} akçe => The leave to draw bills on {0} has ended: {1} akçe advanced.
        {0} ambargosunda zorunlu mallara => Vital goods are exempt from the embargo on {0}.
        {0} hattına ambargo => An embargo is laid on the route to {0}.
        {0} uzlaşma teklifi reddedildi => The offer of {0} was refused. The embargo stands.
        {0} eğitimi tamamlandı => Training is complete: {0} needs 5% less input.
        {0} · {1} kapandı: {2} akçe => {0}: {1} is closed: {2} akçe.
        {0} – {1} yolu tamamlandı => The road from {0} to {1} is finished.
        {0} – {1} yolunun yapımı => Work on the road from {0} to {1} has begun.
        {0}–{1} ittifakı dağıldı => The alliance of the {0} and the {1} has fallen apart.
        {0} ile {1} {2} için anlaştı => The {0} and the {1} have joined hands.
        {0} temsilcisi bir yıllığına => A steward from the {0} is appointed for a year.
        {0} temsilcisi değiştirildi => The steward from the {0} was replaced; they are offended.
        {0} temsilcisi görevde tutuldu => The steward from the {0} stays on. The capital is not pleased.
        {0} aracını yakaladı: itibar −{1} => {0} caught your agent: reputation −{1}.
        {0} limanındaki aracının işi => Your agent in the harbour of {0} has finished.
        {0} limanındaki bir hizbe => Money is on its way to a faction in the harbour of {0}.
        {0} görevden alındı => An officer was dismissed.
        {0} ile gizli anlaşma: => A secret deal with the {0}: money for your purse, a loss for the treasury.
        {0} rüşvet teklifi İstanbul'a => You reported the bribe of the {0} to Istanbul.
        {0} talebi reddedildi => The demand of the {0} was refused.
        Çıkar çatışması: {0} valinin => A conflict of interest: the {0} are tied to you by marriage.
        {0} şikâyetinden vazgeçti: gönülleri alındı. => The {0} are content again. Their complaint was never sent.
        İhbar: {0} sana karşı => Word reaches you: the {0} are preparing a complaint against you in Istanbul.
        İnceleme: {0} çıkar çatışması => An inquiry found {0} conflicts of interest.
        İskele krizi: {0} {1} ayrıcalığına => A harbour dispute: {0} contests the privilege of {1}.
        İskele krizi: => The harbour dispute is settled.
        {0} harçlığını yoksullara => {0} gave a month's pocket money to the poor.
        {0} artık öne => {0} stands out from the others.
        Mülk davası: {0}, {1} elindeki {2} akçelik => A lawsuit: the {0} claim a property worth {2} akçe that the {1} hold.
        Kesin hüküm: mülk {0} tarafına => The last word is spoken: the property belongs to the {0}.
        {0}: mülk {1} lehine. => The judges have ruled for the {1}. The losing side may still appeal.
        {0} kararı {1} önüne taşıdı => The {0} have taken the case to the higher court.
        Tapu kaydı reformu: {0} hafta => The register of deeds is being drawn up. In {0} weeks the judges will follow it.
        Soruşturma sonucu: sızıntı yerel => The inquiry is done: it points to a clerk of your own.
        Soruşturma sonucu: sızıntı => The inquiry is done: it points to a foreign envoy.
        Sızıntı kendiliğinden kurudu => The leak has dried up by itself.
        Planlarımız sızıyor => Your plans are leaking: rivals know your trade before your ships sail.
        Sızıntı kapatıldı: => You named the right one. The leak is closed, and your name gains by it.
        Yanlış suçlama: => You accused an innocent. Your name suffers, and the leak goes on.
        Sızıntı kapandı => The leak is closed. Whose it was, you will never know.
        Yeni hak: => A new right is granted.
        Hükümdar onayını çekti: => The ruler has withdrawn his consent, and a right falls.
        {0} geri alındı: itibar −{1}, => A right was taken back: reputation −{1}, and those who held it will remember.
        Geçici yetki: yılın merkez payı ({0} akçe) => This year's share of the capital, {0} akçe, is kept in trust.
        Merkez sessiz: => The capital is silent. You have taken authority for the time being.
        Emanet merkeze teslim edildi ({0} akçe) => The money in trust went to the capital: {0} akçe.
        Emanet hazinede tutuldu; {0} akçe => The money in trust stays here. {0} akçe are written down as a debt to the capital.
        Merkez döndü: emanetteki {0} akçe => The capital is back in order, and asks about the {0} akçe in trust.
        Merkez döndü; => The capital is back in order. Your borrowed authority has ended.
        {0} sığınanların iadesini istiyor => {0} wants the refugees back.
        Sığınanlar teslim edilmedi: {0} duruşu −{1} => The refugees stay. {0} is offended (−{1}).
        {0} sığınan {1} teslim edildi => {0} refugees were handed over.
        {0} ({1} kişi) şehre sığınmak istiyor => {1} people ask for shelter in the city.
        {0} kabul edildi: {1} kişi şehre yerleşti => {1} refugees have settled in the city.
        {0} iade edildi. => The refugees were sent back.
        {0} geri çevrildi. => They were turned away at the gate.
        Uzlaşılan gizli cemiyet dağıldı => The secret society has dissolved, as agreed.
        Gizli cemiyet sokağa döküldü ({0}): itibar −{1} => A secret society of the {0} took to the streets: reputation −{1}.
        İhbar: {0} arasında gizli bir cemiyet => Word reaches you of a secret society among the {0}.
        Cemiyet basıldı: {0} −{1}. => The secret society was broken up. The {0} will not forget it for two years.
        {0} ile uzlaşıldı (+{1}); cemiyet {2} haftada => You made peace with the {0}. Their society dissolves in {2} weeks.
        {0} arasındaki cemiyete göz yumuldu => You looked away from the society of the {0}.
        Şehir {0} ile {1} birliğine girdi (haftada {2} akçe => The city has joined a league. Its dues are {2} akçe a week.
        Şehir borcu olmadan birlikten => The city has left the league and owes it nothing.
        Şehir aidat borcunu ödeyip => The city paid its dues and left the league.
        Şehir borçlu ayrıldı: {0} akçe {1} itibar −{2}. => The city left the league and still owes it {0} akçe: reputation −{2}.
        Birliğe olan borç ödendi => The debt to the league is paid.
        {0}: işini bilen {1} liyakatle atandı => {1}, who knows the work, was appointed.
        {0}: {1} adamı {2} atandı => {2}, a friend of the {1}, was appointed.
        Bir {0} kapatıldı. => A school was closed.
        {0} gelirinden yeni bir {1} açıldı ({2} öğrenci) => A new school lives from an endowment: {2} pupils.
        {0} okulun yıllık giderini karşılayamadı => The endowment could not pay for its schools, and one had to close.
        {0}, {1} ile evlendi; hanedan ittifakı => A marriage joins your house with {1}.
        {0} ile hanedan ittifakı sona erdi => The alliance of the houses has ended: {0}.
        {0} konsolosluğuna yargı imtiyazı => A consul was granted a court of his own.
        {0} konsolosluğuna ticaret imtiyazı => A consul was granted rights of trade.
        {0} konsolosluğunun imtiyazları iptal => The rights of a consul were taken back.
        {0} antlaşması bitti; konsolosluk => A treaty has run out, and the rights of the consul with it.
        Kuşak değişimi: {0} kişi => A new generation: {0} people have moved to another estate.
        Valinin oğlu {0} yetişkin => Your son {0} has come of age.
        Valinin kızı {0} yetişkin => Your daughter {0} has come of age.
        Görev süreniz => Your term has ended.
        """;

    private static readonly (Regex Pattern, string Text)[] Rules = Compile(Table);

    private static (Regex Pattern, string Text)[] Compile(string table) =>
        [.. table.Split('\n').Select(line => line.Trim().Split(" => ")).Where(x => x.Length == 2).Select(x => (Opening(x[0]), x[1]))];

    private static Regex Opening(string opening)
    {
        var pattern = Regex.Replace(Regex.Escape(opening), @"\\\{(\d)}", "(?<g$1>.+?)");
        return new Regex("^" + (opening.EndsWith('}') ? pattern + "$" : pattern), RegexOptions.CultureInvariant);
    }

    private static readonly Dictionary<string, string> Fixed = new()
    {
        ["Venedik"] = "Venice", ["Hollanda"] = "Holland", ["venice"] = "Venice", ["amsterdam"] = "Amsterdam", ["marseille"] = "Marseille",
        ["İskele"] = "the port quarter", ["İç Mahalle"] = "the inner quarter", ["Zahire kapanı"] = "The grain hall", ["Kervansaray"] = "The caravanserai",
        ["Kuzey Afrika"] = "North Africa", ["İran"] = "Persia",
        ["Simsar"] = "a broker", ["Kervanbaşı"] = "a caravan leader", ["Tercüman"] = "an interpreter", ["Kapı kethüdası"] = "an agent at the capital", ["Kaçakçı ağı"] = "a ring of smugglers",
        ["Sakız"] = "Chios", ["İzmir"] = "Izmir", ["İstanbul"] = "Istanbul", ["Selanik"] = "Salonica", ["İsfahan"] = "Isfahan", ["Marsilya"] = "Marseille",
        ["Hollanda iskele ayrıcalığı"] = "the Dutch berth", ["Venedik tahıl ruhsatı"] = "the Venetian grain licence", ["Venedik iskele önceliği"] = "the Venetian berth",
    };

    /// The English wording, or the notice as it stands when it has none.
    public static string English(SimState s, string notice)
    {
        if (notice == "") return notice;
        if (Find(s, Rules, notice) is { } known) return known;
        // "Osmanlı-Safevi savaşı · Hazineden öde." and "Venedik: Tavan konur." only record what was decided.
        if (s.War.Enabled && notice.StartsWith(s.War.Name + " · ")) return "Your decision about the war has been carried out.";
        if (ForeignCourts.Defs.FirstOrDefault(d => notice.StartsWith(d.Name + ": ")) is { } court) return $"The court of {Name(s, court.Name)} has made its decision.";
        if (EventChains.Catalogue(s.CityId).Any(c => notice.StartsWith(c.Title + ": "))) return "An affair of state has run its course.";
        return notice;
    }

    private static string? Find(SimState s, (Regex Pattern, string Text)[] rules, string line)
    {
        foreach (var (pattern, text) in rules)
            if (pattern.Match(line) is { Success: true } m)
                return FamilyWords.Cap(Regex.Replace(text, @"\{(\d)}", x => Name(s, m.Groups["g" + x.Groups[1].Value].Value)));
        return null;
    }

    private static string Name(SimState s, string word)
    {
        if (word.Contains(", ")) return string.Join(", ", word.Split(", ").Select(w => Name(s, w)));
        if (Fixed.TryGetValue(word, out var name)) return name;
        if (s.Defs.Estates.FirstOrDefault(e => e.Value.Name == word) is { Key: not null } estate) return Lexicon.Estate(estate.Key, s.Defs);
        if (s.Defs.Goods.FirstOrDefault(g => g.Value.Name == word) is { Key: not null } good) return good.Key.Replace('_', ' ');
        if (s.Defs.Buildings.FirstOrDefault(b => b.Value.Name == word) is { Key: not null } building) return "the " + building.Key.Replace('_', ' ');
        if (PromptWords.Outsider(s, word) is { } outsider) return outsider;
        if (Lexicon.Governor.Keys.FirstOrDefault(id => Known(id) == word) is { } trait) return Lexicon.GovernorName(trait);
        return FamilyWords.Called(PromptWords.Ruler(word));
    }

    private static string? Known(string id) { try { return Sim.Politics.Governor.Get(id).Title; } catch { return null; } }
}
