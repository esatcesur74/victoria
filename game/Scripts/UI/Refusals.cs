using Sim.Core;

namespace Victoria.UI;

/// Why an order cannot be carried out, and how the last term of an office or contract went, in English.
/// Same form as the notices: the opening of the simulation's line, then the English wording.
public static partial class Notices
{
    private const string Reasons = """
        Hazine yetersiz: {0} akçe gerekir. => The treasury needs {0} akçe.
        Hazine yetersiz => The treasury is too low.
        Hazine bu kaybı karşılayamaz ({0} akçe). => The treasury cannot bear a loss of {0} akçe.
        Hazinede {0} akçe yok. => The treasury does not hold {0} akçe.
        Puan yetersiz: {0} puan kaldı. => Not enough points: {0} left.
        Puan aşıldı. => Too many points spent.
        En çok {0} kusur seçilebilir. => You can take at most {0} flaws.
        İsim 1–{0} harf olmalı. => A name needs 1 to {0} letters.
        Bu özellik zaten seçili. => This trait is already chosen.
        Önce kusurun karşıladığı özelliği çıkar. => First drop the trait that this flaw pays for.
        Önce bir köken seç. => Choose a background first.
        Vali zaten göreve başladı. => The governor has already taken office.
        Vali yalnız ilk ay içinde oluşturulabilir. => A governor can be created only in the first month.
        Halef seçme süresi doldu. => The time to choose an heir has passed.
        Halef yalnız vali öldüğünde seçilir. => An heir is chosen only when the governor dies.
        Ölen valinin yetişkin oğlu yok => The late governor has no grown son.
        Bu oğul halef olamaz. => This son cannot succeed.
        Aynı anda en fazla üç hedef seçilebilir. => You can follow at most three goals at once.
        Mod yalnız başlangıçta seçilebilir. => The mode can be chosen only at the start.
        Serbest devam yalnız dönem sonunda açılır. => Free play opens only at the end of the term.
        Bu mala narh uygulanamaz. => This good cannot have a price cap.
        Haftalık sınır negatif olmayan => The weekly limit must be a whole number of akçe.
        Pamuk yatırımı için boş arazi veya ödenek yok. => There is no free land or money for a cotton field.
        Yatırım artık mümkün değil. => This investment is no longer possible.
        Yalnız kamu yatırımı doğrudan kurulabilir. => Only public works can be built directly.
        Uygun olmayan slot. => This plot does not suit the building.
        Yöntem slotla uyumsuz. => This method does not suit the plot.
        Bu yatırım kullanılamıyor. => This investment is not available.
        Bu atölye zaten mevcut. => This workshop already exists.
        Tüccar ortağın sermayesi yetersiz. => The merchant partner is short of capital.
        Uygun boş arazi yok. => There is no suitable free plot.
        Lonca memnuniyeti en az 40 olmalı. => Guild satisfaction must be at least 40.
        Lonca memnuniyeti en az 50 olmalı. => Guild satisfaction must be at least 50.
        Para vakfının kredi havuzu yetersiz. => The cash vakıf has too little to lend.
        No disaster relief negotiation available. => There is no disaster relief to negotiate now.
        Yatırım kapalı. => Investment is closed.
        İnşaat sürüyor · {0} hafta => Building goes on · {0} weeks
        Azami kapasiteye ulaşıldı. => The highest capacity has been reached.
        Yerel hizmet borcu kapanmalı. => The local service debt must be paid first.
        En az 55 yerel destek gerekiyor. => Needs local support of at least 55.
        Yerel hazine yetersiz. => The town treasury is too low.
        Şehir vergisi şu anda değiştirilemiyor. => The town tax cannot be changed now.
        Yerel hazine tazmin için yetersiz. => The town treasury cannot pay the compensation.
        Erken eğitim koşulları sağlanmadı. => The conditions for early training are not met.
        Çalışır durumda bir değirmen gerekli. => Needs a working mill.
        Kurulum ve ilk bakım için hazine yetersiz. => The treasury cannot cover the installation and the first upkeep.
        Usta ücreti için hazine yetersiz. => The treasury cannot pay the master.
        Deneme için hazine yetersiz. => The treasury cannot pay for the trial.
        Yeni ustaya ihtiyaç yok. => No new master is needed.
        Teknik bilgi eksik. => The know-how is still incomplete.
        Tamamlanmış su değirmeni gerekli. => Needs a finished water mill.
        Bu aşama açık değil. => This stage is not open.
        Yeni eğitim açılamıyor. => No new training can start.
        Önce atölye tamamlanmalı. => The workshop must be finished first.
        Ortaklıktan çıkış mümkün değil. => You cannot leave the partnership.
        Kamu payına depoda yer yok. => There is no room in the store for the public share.
        Yalnız borçsuz özel atölye kapatılabilir. => Only a private workshop without debt can close.
        Hammadde için yeterli depo yok. => There is not enough storage for the raw material.
        Ambar yenilemesi yapılamıyor. => The store cannot be rebuilt now.
        Ambar için finansman sağlanamadı. => No financing was found for the store.
        Dönem kapandı. => The term is over.
        Önce süren iş kapanmalı. => The business under way must close first.
        Yeni iş {0} hafta sonra açılır. => New business opens in {0} weeks.
        Miktar {0}–{1} olmalı. => The amount must be between {0} and {1}.
        Ortaklık teklifi artık geçerli değil. => The partnership offer no longer stands.
        Geçerli onay veya yeterli ödenek yok. => There is no valid approval or not enough money.
        Bu vergi için taahhüt verilemiyor. => This tax cannot be promised.
        Proje görüşmeye açılamıyor. => The project cannot be put to the council.
        Önce senedi kapatın. Ticari güvence => Repay the bond first. The guarantee costs 500 akçe.
        Yaptırım sürerken teklif götürülemez. => No offer can be made while the sanctions last.
        Karşı taraf henüz yeni teklif dinlemiyor. => The other side is not ready for a new offer.
        Bu hat kapalı. => This route is closed.
        Aşevi açılamıyor. => A soup kitchen cannot open now.
        Dört haftalık mahalle talebi gerekiyor. => The quarter must have gone hungry for four weeks.
        Destekçinin alacakları bloke. => The sponsor's claims are held up.
        Destekçinin nakdi yetersiz. => The sponsor is short of cash.
        Ödeme tutarı ertelenen borç => The payment cannot exceed the deferred debt or the treasury.
        Yol yatırımı yapılamıyor. => The road cannot be built now.
        Yol tamamlandı. => The road is finished.
        Yol inşaatı · {0} hafta kaldı => Road works · {0} weeks left
        Başka bir yol yapım aşamasında. => Another road is being built.
        Önce yerel borçları kapat. => Pay the local debts first.
        Merkezden 1.800 ve şehirden 900 akçe gerekir. => Needs 1,800 akçe from the centre and 900 from the town.
        Yardım tutarı değişti veya şartlar sağlanmadı. => The amount changed or the conditions are not met.
        Açık bir itiraz yok. => There is no open petition.
        Yeni ödenek için {0} hafta kaldı. => {0} weeks until a new grant.
        Merkez hazinesinde 600 akçe gerekiyor. => The central treasury needs 600 akçe.
        Önce merkez ve hizmet borçları ödenmeli. => The central and service debts must be paid first.
        Yerel katkı yetersiz. => The town cannot pay its share.
        Şehir şu an yatırım yapamıyor. => The town cannot invest now.
        Ödeme yapılamıyor. => The payment cannot be made.
        Merkez payı değiştirilemiyor. => The central share cannot be changed now.
        Peşinat veya yapılandırma koşulları değişti. => The terms of the payment plan have changed.
        Bu vergi iltizama verilemez. => This tax cannot be farmed out.
        Geri alınabilecek iltizam yok. => There is no tax farm to buy back.
        Geri alım bedeli değişti veya hazine yetersiz. => The price changed or the treasury is too low.
        Denetim için açık sözleşme => An audit needs an open contract, the waiting time to pass and enough money.
        İltizam teklifi artık geçerli değil. => The bid no longer stands.
        Atama yapılamıyor. => No one can be appointed now.
        Ticaret devre dışı. => Trade is closed.
        Mevcut görev süresi dolmadı. => The current term is not over.
        Önce başarısız temsilci hakkında karar ver. => First decide about the steward who failed.
        Tutulmayan vaat yüzünden {0} hafta atanamaz. => After a broken promise this estate must wait {0} weeks.
        Zümre memnuniyeti en az 40 olmalı. => The estate's satisfaction must be at least 40.
        Bu sözleşme kullanılamıyor. => This contract is not available.
        Vade 26 veya 52 hafta olmalı. => The term must be 26 or 52 weeks.
        Önce mevcut senedi kapatın. => Repay the open bond first.
        Finansörün veya kefilin nakdi yetersiz. => The lender or the guarantor is short of cash.
        Açık senet yok. => There is no open bond.
        Nakil yapılamıyor. => The move is not possible.
        Yeni nakil için {0} hafta kaldı. => {0} weeks until the next move.
        Hedef mahallede ekmek kıtlığı sürüyor. => The other quarter is short of bread.
        Gruptaki herkes için boş yer yok. => There is no room for the whole group.
        Nakil bedeli değişti. => The cost of the move has changed.
        Senet sicili için koşullar sağlanmadı. => The conditions for the registry are not met.
        Bloke alacak değişti veya hazine yetersiz. => The claim changed or the treasury is too low.
        Açık bir ihracat hattı ve boş yetki gerekir. => Needs an open export route and a free mandate.
        Senet teklifi değişti veya sermaye yetersiz. => The offer changed or the lender is short of capital.
        Bu şehir için stok hedefi belirlenemiyor. => No stock target can be set for this town.
        Önce mevcut ambar emrini kapat. => Close the current store order first.
        Geçersiz ikmal hattı. => This supply route does not exist.
        İkmal emri geçersiz. => The supply order is not valid.
        Davet için yeterli usta dışı nüfus yok. => There are too few people to invite apart from the masters.
        Yeni davet için {0} hafta kaldı. => {0} weeks until the next invitation.
        Kaynak şehirde destek 60 altında olmalı => The town must have support below 60 and at least 120 people.
        {0} hazinesi yetersiz. => The treasury of {0} is too low.
        Mahallede yeterli yer yok. => There is not enough room in the quarter.
        Mahallede ekmek açığı var. => The quarter is short of bread.
        Teklif değişti veya hazine yetersiz. => The offer changed or the treasury is too low.
        Önce açık taahhüdün sonuçlanması gerekiyor. => The open contract must end first.
        Bu sipariş kullanılamıyor. => This order is not available.
        Bez ihracatı yasak. => Cloth exports are banned.
        Hat kapalı veya varış süresi çok uzun. => The route is closed or too long.
        Tamamlanmış dokumacı atölyesi gerekli. => Needs a finished weaver's workshop.
        Teminat için hazine yetersiz. => The treasury cannot cover the deposit.
        Sevkiyat bekleyen söz yok. => No promise is waiting for a shipment.
        İstanbul hattı kapalı. => The Istanbul route is closed.
        Buğday sevkiyatı yasak. => Wheat shipments are banned.
        Teslim süresine yetişmiyor. => It would arrive too late.
        Gemi kapasitesi yetersiz. => There are too few ships.
        Kamu buğdayı yetersiz. => There is too little public wheat.
        Yanıt bekleyen iaşe talebi yok. => No request for grain is waiting.
        Bu ticaret kararı kullanılamıyor. => This trade decision is not available.
        Mevcut kararın süresi dolmadı. => The current decision still holds.
        Ticaret imtiyazı için 40 itibar gerekli. => The concession needs 40 standing.
        İskele masrafı için 400 akçe gerekli. => The quay costs 400 akçe.
        Panayır siparişi artık geçerli değil. => The fair order no longer stands.
        Böyle bir aile yok. => There is no such family.
        Bu aile {0} hafta önce reddetti. => This family refused {0} weeks ago.
        Aile kesesi yetersiz. => The family purse is too low.
        Eğitimi zaten seçildi. => His schooling is already settled.
        {0} · {1}/{2} başarılı hafta · vaat tutulmadı => {0} · {1}/{2} good weeks · the promise was broken
        {0} · {1}/{2} başarılı hafta · İtibar {3} => {0} · {1}/{2} good weeks · Standing {3}
        {0} · {1} hafta · Açığın {2}/{3} birimi karşılandı · İtibar {4} => {0} · {1} weeks · {2}/{3} of the shortage met · Standing {4}
        {0} · {1}/{2} bez · Teminat iade edildi. => {0} · {1}/{2} cloth · The deposit came back.
        {0} · {1}/{2} bez · Teminat kaybedildi. => {0} · {1}/{2} cloth · The deposit was lost and standing fell by 2.
        """;

    private static readonly (System.Text.RegularExpressions.Regex Pattern, string Text)[] ReasonRules = Compile(Reasons);

    /// The English wording of a refusal, or a plain "not now" for the ones the interface never offers.
    public static string Reason(SimState s, string text)
    {
        if (text == "") return text;
        if (Find(s, ReasonRules, text) is { } known) return known;
        var notice = English(s, text);
        return notice == text && text.Replace("akçe", "").Replace("vakıf", "").Any(c => "çğışöüÇĞİŞÖÜ".Contains(c)) ? "That cannot be done now." : notice;
    }
}
