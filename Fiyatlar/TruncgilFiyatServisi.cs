using System.Globalization;
using System.Text.Json;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Döviz ve altın fiyatlarını Truncgil Finans'tan alır.
public class TruncgilFiyatServisi : WebFiyatServisi
{
    // Kaynağın adı.
    public override string Ad => "Truncgil";

    // Bu kaynağın yanlış verdiği kurlar. 25 Aralık 2026'da TCMB ile karşılaştırılarak bulundu.
    private static readonly string[] HataliKurlar = ["JPY", "AZN"];

    // Altını ve hatalı olanlar dışındaki dövizleri destekler. Hatalılar TCMB'den alınır.
    public override bool Destekler(Varlik varlik) =>
        varlik is Altin || (varlik is Doviz && !HataliKurlar.Contains(varlik.Sembol));

    // Altının sembolü bu kaynakta farklıdır, birimine göre seçilir.
    protected override string AdresOlustur(Varlik varlik)
    {
        string sembol = varlik is Altin altin
            ? (altin.AltinBirimi == AltinBirimi.Gram ? "GRA" : "CEYREKALTIN")
            : Uri.EscapeDataString(varlik.Sembol);

        return $"https://finans.truncgil.com/api/v1/rates/{sembol}";
    }

    // Alış ve satış fiyatını, güncellenme zamanıyla birlikte okur.
    protected override FiyatBilgisi CevabiOku(string cevap, Varlik varlik)
    {
        using JsonDocument belge = JsonDocument.Parse(cevap);
        JsonElement fiyat = belge.RootElement.GetProperty("data");
        string zaman = belge.RootElement.GetProperty("meta").GetProperty("updated_at").GetString()!;

        return new FiyatBilgisi(
            fiyat.GetProperty("buying").GetDecimal(),
            fiyat.GetProperty("selling").GetDecimal(),
            DateTime.ParseExact(zaman, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
    }
}
