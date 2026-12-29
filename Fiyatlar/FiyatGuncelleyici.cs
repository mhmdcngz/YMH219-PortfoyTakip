using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// Varlıkların fiyatlarını günceller. Bir kaynak çalışmazsa sıradakini dener.
public class FiyatGuncelleyici
{
    // Kaynaklar, denenecekleri sırayla.
    private readonly IReadOnlyList<IFiyatServisi> _servisler;

    // Hangi kaynakların kullanılacağı dışarıdan verilir.
    public FiyatGuncelleyici(IReadOnlyList<IFiyatServisi> servisler)
    {
        _servisler = servisler;
    }

    // Programda kullanılan kaynaklar. TCMB, Truncgil çalışmazsa devreye girer.
    public static FiyatGuncelleyici Varsayilan() => new(
    [
        new TruncgilFiyatServisi(),
        new TcmbFiyatServisi(),
        new BinanceFiyatServisi(),
        new YahooFiyatServisi()
    ]);

    // Varlığın geçmiş bir gündeki fiyatını alır. Geçmiş fiyat veren kaynak yoksa null döner.
    public async Task<FiyatBilgisi?> GecmisFiyatGetirAsync(Varlik varlik, DateTime gun)
    {
        IGecmisFiyatServisi? servis = _servisler.OfType<IGecmisFiyatServisi>().FirstOrDefault(s => s.Destekler(varlik));
        return servis is null ? null : await servis.GecmisFiyatGetirAsync(varlik, gun);
    }

    // Bütün varlıkları aynı anda günceller ve güncellenemeyenlerin hata mesajlarını döndürür.
    public async Task<List<string>> GuncelleAsync(IEnumerable<Varlik> varliklar)
    {
        string?[] sonuclar = await Task.WhenAll(varliklar.Select(VarligiGuncelleAsync));
        return sonuclar.OfType<string>().ToList();
    }

    // Tek varlığı günceller. Sorun yoksa null, varsa hata mesajı döndürür.
    private async Task<string?> VarligiGuncelleAsync(Varlik varlik)
    {
        var hatalar = new List<string>();

        foreach (IFiyatServisi servis in _servisler.Where(s => s.Destekler(varlik)))
        {
            try
            {
                FiyatBilgisi bilgi = await servis.FiyatGetirAsync(varlik);

                // Elimizdeki fiyat daha yeniyse eskisiyle değiştirilmez.
                if (bilgi.Tarih < varlik.FiyatTarihi)
                    break;

                FiyatiKaydet(varlik, bilgi);
                return null;
            }
            catch (Exception hata) when (hata is FiyatAlinamadiException or ArgumentException)
            {
                // Hata not edilir ve sıradaki kaynak denenir.
                hatalar.Add(hata.Message);
            }
        }

        return hatalar.Count == 0 ? null : $"{varlik.Ad} güncellenemedi. {string.Join(" ", hatalar)}";
    }

    // Dövizde ve altında alış ve satış fiyatı, diğerlerinde tek fiyat kaydedilir.
    private static void FiyatiKaydet(Varlik varlik, FiyatBilgisi bilgi)
    {
        if (varlik is Doviz doviz && bilgi.Satis is decimal satis)
            doviz.KurGuncelle(bilgi.Alis, satis, bilgi.Tarih);
        else if (varlik is Altin altin && bilgi.Satis is decimal satisFiyati)
            altin.FiyatlariGuncelle(bilgi.Alis, satisFiyati, bilgi.Tarih);
        else
            varlik.FiyatGuncelle(bilgi.Alis, bilgi.Tarih);
    }
}
