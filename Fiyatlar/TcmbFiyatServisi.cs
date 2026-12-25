using System.Globalization;
using System.Xml.Linq;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Merkez Bankası'nın günlük kuru. Güncel dövizde yedek, geçmiş tarihli dövizde ana kaynaktır.
public class TcmbFiyatServisi : WebFiyatServisi, IGecmisFiyatServisi
{
    // Kaynağın adı.
    public override string Ad => "TCMB";

    // Yalnızca dövizi destekler.
    public override bool Destekler(Varlik varlik) => varlik is Doviz;

    // Bütün kurlar tek dosyada bulunur.
    protected override string AdresOlustur(Varlik varlik) => "https://www.tcmb.gov.tr/kurlar/today.xml";

    // O günün kurunu alır. Hafta sonu ve tatilde kur yayımlanmadığı için geriye doğru gün gün aranır.
    public async Task<FiyatBilgisi> GecmisFiyatGetirAsync(Varlik varlik, DateTime gun)
    {
        for (int geri = 0; geri < 15; geri++)
        {
            DateTime denenen = gun.Date.AddDays(-geri);
            string adres = string.Create(CultureInfo.InvariantCulture,
                $"https://www.tcmb.gov.tr/kurlar/{denenen:yyyyMM}/{denenen:ddMMyyyy}.xml");
            try
            {
                return await IndirVeOkuAsync(adres, varlik, cevap => CevabiOku(cevap, varlik));
            }
            catch (FiyatAlinamadiException hata) when (hata.Bulunamadi)
            {
                // O gün kur yayımlanmamış, bir önceki güne bakılır.
            }
        }

        throw new FiyatAlinamadiException($"{Ad}: {varlik.Sembol} için {gun:dd.MM.yyyy} tarihinde kur yok.");
    }

    // Dosyadan istenen dövizin alış ve satış kurunu bulur.
    protected override FiyatBilgisi CevabiOku(string cevap, Varlik varlik)
    {
        XElement kurlar = XDocument.Parse(cevap).Root!;
        XElement kur = kurlar.Elements("Currency").FirstOrDefault(k => (string?)k.Attribute("Kod") == varlik.Sembol)
            ?? throw new FiyatAlinamadiException($"{Ad}: {varlik.Sembol} bulunamadı.");

        // Bazı kurlar 100 birim için verilir, örneğin Japon yeni. Bir birimin fiyatına çevrilir.
        decimal birim = SayiOku(kur, "Unit");

        return new FiyatBilgisi(
            SayiOku(kur, "ForexBuying") / birim,
            SayiOku(kur, "ForexSelling") / birim,
            DateTime.ParseExact(kurlar.Attribute("Tarih")!.Value, "dd.MM.yyyy", CultureInfo.InvariantCulture));
    }

    // Noktalı ondalık sayıyı bilgisayarın dil ayarından bağımsız okur.
    private static decimal SayiOku(XElement kur, string ad) =>
        decimal.Parse(kur.Element(ad)!.Value, CultureInfo.InvariantCulture);
}
