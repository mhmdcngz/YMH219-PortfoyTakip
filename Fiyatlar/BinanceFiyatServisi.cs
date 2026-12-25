using System.Globalization;
using System.Text.Json;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Kripto fiyatlarını Binance'in TL paritelerinden alır.
public class BinanceFiyatServisi : WebFiyatServisi, IGecmisFiyatServisi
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

    // O günün kapanışını alır. Kripto piyasası tatilde de açıktır.
    public Task<FiyatBilgisi> GecmisFiyatGetirAsync(Varlik varlik, DateTime gun)
    {
        // Binance günleri evrensel saate göre başlar.
        long baslangic = new DateTimeOffset(gun.Date, TimeSpan.Zero).ToUnixTimeMilliseconds();
        string adres = $"https://api.binance.com/api/v3/klines?symbol={Uri.EscapeDataString(varlik.Sembol)}TRY" +
            $"&interval=1d&startTime={baslangic}&limit=1";

        return IndirVeOkuAsync(adres, varlik, cevap =>
        {
            using JsonDocument belge = JsonDocument.Parse(cevap);
            JsonElement gunler = belge.RootElement;

            // Kripto o gün henüz listede yoksa daha sonraki bir gün gelir, o fiyat kullanılmaz.
            if (gunler.GetArrayLength() == 0 || gunler[0][0].GetInt64() != baslangic)
                throw new FiyatAlinamadiException($"{Ad}: {varlik.Sembol} için {gun:dd.MM.yyyy} tarihinde fiyat yok.");

            // Beşinci değer günün kapanışıdır.
            return new FiyatBilgisi(decimal.Parse(gunler[0][4].GetString()!, CultureInfo.InvariantCulture), null, gun.Date);
        });
    }
}
