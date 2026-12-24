using System.Text.Json;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Borsa İstanbul hisselerinin fiyatını Yahoo Finance'ten alır. Resmi bir servis değildir.
public class YahooFiyatServisi : WebFiyatServisi
{
    // Kaynağın adı.
    public override string Ad => "Yahoo Finance";

    // Yalnızca hisseyi destekler.
    public override bool Destekler(Varlik varlik) => varlik is Hisse;

    // Borsa İstanbul hisselerinin sonunda .IS bulunur, örneğin THYAO.IS.
    protected override string AdresOlustur(Varlik varlik) =>
        $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(varlik.Sembol)}.IS?range=1d&interval=1d";

    // Son fiyatı ve fiyatın borsada oluştuğu zamanı okur.
    protected override FiyatBilgisi CevabiOku(string cevap, Varlik varlik)
    {
        using JsonDocument belge = JsonDocument.Parse(cevap);
        JsonElement bilgi = belge.RootElement.GetProperty("chart").GetProperty("result")[0].GetProperty("meta");
        long saniye = bilgi.GetProperty("regularMarketTime").GetInt64();

        return new FiyatBilgisi(
            bilgi.GetProperty("regularMarketPrice").GetDecimal(),
            null,
            DateTimeOffset.FromUnixTimeSeconds(saniye).LocalDateTime);
    }
}
