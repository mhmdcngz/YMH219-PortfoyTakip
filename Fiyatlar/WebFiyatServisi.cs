using System.Net;
using System.Net.Http;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Fiyatlar;

// İnternetten fiyat alan servislerin ortak üst sınıfı.
// İndirme ve hata yakalama burada, adres ve cevabı okuma alt sınıflardadır.
public abstract class WebFiyatServisi : IFiyatServisi
{
    // Bütün servisler aynı bağlantı nesnesini kullanır.
    private static readonly HttpClient Istemci = IstemciOlustur();

    // Kaynağın adı.
    public abstract string Ad { get; }

    // Kaynağın hangi varlıkları desteklediğini alt sınıf belirler.
    public abstract bool Destekler(Varlik varlik);

    // Varlığın fiyatının bulunduğu internet adresi.
    protected abstract string AdresOlustur(Varlik varlik);

    // Gelen cevabın içinden fiyatı bulur.
    protected abstract FiyatBilgisi CevabiOku(string cevap, Varlik varlik);

    // Varlığın güncel fiyatını alır.
    public Task<FiyatBilgisi> FiyatGetirAsync(Varlik varlik) =>
        IndirVeOkuAsync(AdresOlustur(varlik), varlik, cevap => CevabiOku(cevap, varlik));

    // Adresteki cevabı indirir ve verilen yöntemle okur. Bütün sorunları anlaşılır tek bir hata türüne çevirir.
    protected async Task<FiyatBilgisi> IndirVeOkuAsync(string adres, Varlik varlik, Func<string, FiyatBilgisi> oku)
    {
        try
        {
            string cevap = await Istemci.GetStringAsync(adres);
            return oku(cevap);
        }
        catch (HttpRequestException hata) when (hata.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            throw new FiyatAlinamadiException($"{Ad}: {varlik.Sembol} bulunamadı.", hata, bulunamadi: true);
        }
        catch (HttpRequestException hata) when (hata.StatusCode is not null)
        {
            throw new FiyatAlinamadiException($"{Ad}: servis hata verdi ({(int)hata.StatusCode}).", hata);
        }
        catch (HttpRequestException hata)
        {
            throw new FiyatAlinamadiException($"{Ad}: bağlantı kurulamadı.", hata);
        }
        catch (TaskCanceledException hata)
        {
            throw new FiyatAlinamadiException($"{Ad}: zamanında cevap vermedi.", hata);
        }
        catch (Exception hata) when (hata is not FiyatAlinamadiException)
        {
            // Cevabın biçimi değişmiş olabilir.
            throw new FiyatAlinamadiException($"{Ad}: gelen cevap okunamadı.", hata);
        }
    }

    // En fazla 10 saniye bekleyen bağlantı nesnesini hazırlar.
    private static HttpClient IstemciOlustur()
    {
        var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        // Yahoo, tarayıcı bilgisi olmayan istekleri reddedebilir.
        istemci.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
        return istemci;
    }
}
