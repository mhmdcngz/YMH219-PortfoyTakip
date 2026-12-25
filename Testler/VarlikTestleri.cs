using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Testler;

// Her varlık türünün kendi miktar kuralının testleri.
public class VarlikTestleri
{
    // Hisse ve çeyrek altın bölünemez.
    [Fact]
    public void HisseVeCeyrekTamSayiOlmali()
    {
        Varlik[] bolunemeyenler = [new Hisse("THYAO", "Türk Hava Yolları"), new Altin("CEYREK", "Çeyrek Altın", AltinBirimi.Ceyrek)];

        // Aynı metot çağrılır, kuralı her sınıf kendisi belirler.
        foreach (Varlik varlik in bolunemeyenler)
            Assert.Throws<ArgumentException>(() => varlik.MiktarDogrula(1.5m));
    }

    // Kriptoda sekiz basamak geçerlidir, dokuz basamak geçersizdir.
    [Fact]
    public void KriptodaEnFazlaSekizBasamakOlur()
    {
        var bitcoin = new Kripto("BTC", "Bitcoin");

        bitcoin.MiktarDogrula(0.00000001m);
        Assert.Throws<ArgumentException>(() => bitcoin.MiktarDogrula(0.000000001m));
    }

    // Tutardan hesaplanan miktar varlığın kuralına göre aşağı yuvarlanır.
    [Fact]
    public void TutardanMiktarAsagiYuvarlanir()
    {
        Assert.Equal(35, new Hisse("GARAN", "Garanti BBVA").TutardanMiktar(5000, 140.4m));
        Assert.Equal(0.82m, new Altin("GRAM", "Gram Altın", AltinBirimi.Gram).TutardanMiktar(5000, 6026.2m));
    }

    // Dövizde satış kuru alış kurundan düşük olamaz.
    [Fact]
    public void DovizdeSatisKuruAlistanDusukOlamaz()
    {
        var dolar = new Doviz("USD", "Amerikan Doları");

        Assert.Throws<ArgumentException>(() => dolar.KurGuncelle(51, 50, new DateTime(2026, 12, 1)));
    }
}
