using System.Net;
using System.Net.Http;
using System.Text.Json;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;
using PortfoyTakip.YapayZeka;

namespace PortfoyTakip.Testler;

// Yapay zeka cevaplarının denetiminin testleri. Google'a bağlanılmaz, cevaplar sahtedir.
public class GeminiTestleri
{
    // Bütün alanları doğru olan bir işlem. Testler tek alanını bozar.
    private const string Dogru = """{"tur":"Hisse","sembol":"THYAO","yon":"Alis","miktar":10,"tumu":false,"birimFiyat":300.5,"toplamTutar":null,"tarih":"2026-12-01"}""";

    // Doğru cevap işleme çevrilir.
    [Fact]
    public async Task DogruIslemOkunur()
    {
        CumleSonucu sonuc = await Servis($$"""{"islemler":[{{Dogru}}],"aciklama":""}""").CumleyiCozAsync("cümle");

        CozulenIslem islem = Assert.Single(sonuc.Islemler);
        Assert.Equal(("THYAO", IslemTuru.Alis, 10m, 300.5m), (islem.Sembol, islem.Yon, islem.Miktar!.Value, islem.BirimFiyat!.Value));
    }

    // Açıkça yazılan yön olduğu gibi okunur.
    [Theory]
    [InlineData("Alis", IslemTuru.Alis)]
    [InlineData("Satis", IslemTuru.Satis)]
    public async Task YonDogruOkunur(string yazilan, IslemTuru beklenen)
    {
        string cevap = $$"""{"islemler":[{{Dogru.Replace("Alis", yazilan)}}],"aciklama":""}""";

        Assert.Equal(beklenen, Assert.Single((await Servis(cevap).CumleyiCozAsync("cümle")).Islemler).Yon);
    }

    // Yönü eksik, boş veya geçersiz tek bir işlem bile varsa cevabın tamamı reddedilir, alış sayılmaz.
    [Theory]
    [InlineData("")]
    [InlineData("\"yon\":null,")]
    [InlineData("\"yon\":\"Takas\",")]
    public async Task YonuBelliOlmayanIslemReddedilir(string yon)
    {
        string bozuk = Dogru.Replace("\"yon\":\"Alis\",", yon);

        await Assert.ThrowsAsync<YapayZekaException>(
            () => Servis($$"""{"islemler":[{{bozuk}}],"aciklama":""}""").CumleyiCozAsync("cümle"));
        await Assert.ThrowsAsync<YapayZekaException>(
            () => Servis($$"""{"islemler":[{{Dogru}},{{bozuk}}],"aciklama":""}""").CumleyiCozAsync("cümle"));
    }

    // Boş öğe veya geçersiz alan pencereye ulaşmadan anlaşılır bir hataya çevrilir.
    [Theory]
    [InlineData("\"tur\":\"Hisse\"", "\"tur\":\"Fon\"")]
    [InlineData("\"tur\":\"Hisse\"", "\"tur\":null")]
    [InlineData("\"THYAO\"", "null")]
    [InlineData("\"Alis\"", "7")]
    [InlineData("\"miktar\":10", "\"miktar\":-10")]
    [InlineData("\"miktar\":10", "\"miktar\":0.000000001")]
    [InlineData("300.5", "99999999999")]
    [InlineData("300.5", "1234567890123456789012345678901234567890")]
    [InlineData(Dogru, "null")]
    public async Task BozukIslemReddedilir(string eski, string yeni)
    {
        string cevap = $$"""{"islemler":[{{Dogru.Replace(eski, yeni)}}],"aciklama":""}""";

        await Assert.ThrowsAsync<YapayZekaException>(() => Servis(cevap).CumleyiCozAsync("cümle"));
    }

    // Sınır dışı veya uydurma sayı içeren yorum programı durdurmaz, anlaşılır hata verir.
    [Theory]
    [InlineData("Değeri 1234567890123456789012345678901234567890 TL.")]
    [InlineData("Değeri 1,12345678901234567890123456789 TL.")]
    [InlineData("500 TL kâr ettin.")]
    public async Task HataliYorumReddedilir(string ozet)
    {
        string cevap = JsonSerializer.Serialize(new { ozet, maddeler = Array.Empty<string>() });

        await Assert.ThrowsAsync<YapayZekaException>(() => Servis(cevap).PortfoyuYorumlaAsync(ZarardakiOzet()));
    }

    // Gerçek portföy metniyle uyuşan yorum kabul edilir.
    [Fact]
    public async Task DogruYorumKabulEdilir()
    {
        string cevap = JsonSerializer.Serialize(new
        {
            ozet = "Portföyün 500,00 TL değerinde ve 500,00 TL (%50,0) zararda.",
            maddeler = new[] { "Paranın %100'ü hissede.", "En çok kaybettiren Türk Hava Yolları, zararı 500 TL." }
        });

        PortfoyYorumu yorum = await Servis(cevap).PortfoyuYorumlaAsync(ZarardakiOzet());

        Assert.Equal(2, yorum.Maddeler.Count);
    }

    // 1.000 TL'ye alınıp 500 TL'ye düşmüş tek hisselik portföy.
    private static PortfoyOzeti ZarardakiOzet()
    {
        var portfoy = new Portfoy("Deneme");
        var hisse = new Hisse("THYAO", "Türk Hava Yolları");
        portfoy.IslemEkle(hisse, IslemTuru.Alis, 10, 100, DateTime.Today);
        hisse.FiyatGuncelle(50, DateTime.Now);
        return new PortfoyOzeti(portfoy);
    }

    // Verilen metni modelin cevabı gibi döndüren servis.
    private static GeminiServisi Servis(string metin) => new(new HttpClient(new SahteBaglanti(metin)), () => "sahte-anahtar");

    // Her isteğe aynı cevabı veren bağlantı.
    private class SahteBaglanti(string metin) : HttpMessageHandler
    {
        // Metni Gemini'nin cevap biçimine sarar.
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    steps = new[] { new { content = new[] { new { type = "text", text = metin } } } }
                }))
            });
    }
}
