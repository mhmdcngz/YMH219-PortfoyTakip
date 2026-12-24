using System.Globalization;
using System.Text.Json;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Kripto fiyatlarını Binance'in TL paritelerinden alır.
public class BinanceFiyatServisi : WebFiyatServisi
{
    // Kaynağın adı.
    public override string Ad => "Binance";

    // Yalnızca kriptoyu destekler.
    public override bool Destekler(Varlik varlik) => varlik is Kripto;

    // Sembolün sonuna TRY eklenir, örneğin BTCTRY.
    protected override string AdresOlustur(Varlik varlik) =>
        $"https://api.binance.com/api/v3/ticker/price?symbol={Uri.EscapeDataString(varlik.Sembol)}TRY";

    // Fiyat yazı olarak gelir. Kaynak zaman vermediği için şu anki zaman kullanılır.
    protected override FiyatBilgisi CevabiOku(string cevap, Varlik varlik)
    {
        using JsonDocument belge = JsonDocument.Parse(cevap);
        string fiyat = belge.RootElement.GetProperty("price").GetString()!;

        return new FiyatBilgisi(decimal.Parse(fiyat, CultureInfo.InvariantCulture), null, DateTime.Now);
    }
}
