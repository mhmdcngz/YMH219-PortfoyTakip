using System.Text.Json;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Borsa İstanbul hisselerinin fiyatını Yahoo Finance'ten alır. Resmi bir servis değildir.
public class YahooFiyatServisi : WebFiyatServisi, IGecmisFiyatServisi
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

    // O günün kapanışını alır. Uzun tatiller için önceki 15 gün de istenir, içinden en son iş günü seçilir.
    public Task<FiyatBilgisi> GecmisFiyatGetirAsync(Varlik varlik, DateTime gun)
    {
        long baslangic = new DateTimeOffset(gun.Date.AddDays(-15)).ToUnixTimeSeconds();
        long bitis = new DateTimeOffset(gun.Date.AddDays(1)).ToUnixTimeSeconds();
        string adres = $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(varlik.Sembol)}.IS" +
            $"?period1={baslangic}&period2={bitis}&interval=1d";

        return IndirVeOkuAsync(adres, varlik, cevap => KapanisiOku(cevap, varlik, gun));
    }

    // Gün gün gelen kapanışlardan istenen güne en yakın olanı bulur.
    private FiyatBilgisi KapanisiOku(string cevap, Varlik varlik, DateTime gun)
    {
        using JsonDocument belge = JsonDocument.Parse(cevap);
        JsonElement sonuc = belge.RootElement.GetProperty("chart").GetProperty("result")[0];

        // O aralıkta hiç işlem yoksa tarih listesi gelmez.
        if (sonuc.TryGetProperty("timestamp", out JsonElement gunler))
        {
            JsonElement kapanislar = sonuc.GetProperty("indicators").GetProperty("quote")[0].GetProperty("close");
            for (int i = gunler.GetArrayLength() - 1; i >= 0; i--)
            {
                DateTime tarih = DateTimeOffset.FromUnixTimeSeconds(gunler[i].GetInt64()).LocalDateTime.Date;

                // Kapanışı boş gelen günler atlanır.
                if (tarih <= gun.Date && kapanislar[i].ValueKind == JsonValueKind.Number)
                    return new FiyatBilgisi(decimal.Round(kapanislar[i].GetDecimal(), 4), null, tarih);
            }
        }

        throw new FiyatAlinamadiException($"{Ad}: {varlik.Sembol} için {gun:dd.MM.yyyy} tarihinde fiyat yok.");
    }
}
