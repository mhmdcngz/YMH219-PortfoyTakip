using System.Globalization;
using System.Text;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Raporlar;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Testler;

// Rapordaki satırların, tarih aralığının ve sayfalamanın testleri.
public class RaporTestleri
{
    // Testlerde kullanılan tarihler, portföy ve hisse.
    private static readonly DateTime Bugun = new(2026, 12, 20);
    private readonly Portfoy _portfoy = new("Deneme");
    private readonly Hisse _hisse = new("ASELS", "Aselsan");

    // Sayılar her bilgisayarda Türkçe biçimde yazılsın diye kültür ayarlanır.
    public RaporTestleri()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
    }

    // Varlık satırında kâr, yüzdesiyle birlikte yazılır.
    [Fact]
    public void VarlikSatirindaKarYazilir()
    {
        Al(_hisse, 10, 100, Bugun);
        _hisse.FiyatGuncelle(150, Bugun);

        VarlikSatiri satir = VarlikSatiri.Olustur(_portfoy.PozisyonHesapla(_hisse));

        Assert.Equal("Aselsan (ASELS)", satir.Varlik);
        Assert.Equal("10 adet", satir.Miktar);
        Assert.Equal("1.500,00", satir.Deger);
        Assert.Equal("+500,00 (+%50,00)", satir.Kar);
        Assert.False(satir.Zararda);
    }

    // Zarardaki varlık işaretlenir, raporda kırmızı yazılması buna bağlıdır.
    [Fact]
    public void ZarardakiVarlikIsaretlenir()
    {
        Al(_hisse, 10, 100, Bugun);
        _hisse.FiyatGuncelle(80, Bugun);

        VarlikSatiri satir = VarlikSatiri.Olustur(_portfoy.PozisyonHesapla(_hisse));

        Assert.True(satir.Zararda);
        Assert.Equal("-200,00 (-%20,00)", satir.Kar);
    }

    // Fiyatı bilinmeyen varlıkta sıfır yerine "-" yazılır.
    [Fact]
    public void FiyatYoksaTireYazilir()
    {
        Al(_hisse, 10, 100, Bugun);

        VarlikSatiri satir = VarlikSatiri.Olustur(_portfoy.PozisyonHesapla(_hisse));

        Assert.Equal(["-", "-", "-"], [satir.Fiyat, satir.Deger, satir.Kar]);
        Assert.False(satir.Zararda);
    }

    // İşlem satırında tarih, tür ve tutar Türkçe biçimde yazılır.
    [Fact]
    public void IslemSatiriTurkceYazilir()
    {
        Islem islem = Al(_hisse, 10, 123.45m, new DateTime(2026, 12, 5));

        IslemSatiri satir = IslemSatiri.Olustur(islem);

        Assert.Equal("05.12.2026", satir.Tarih);
        Assert.Equal("Alış", satir.Tur);
        Assert.Equal("1.234,50", satir.Tutar);
    }

    // Raporda yalnızca seçilen tarihlerdeki işlemler görünür, ilk ve son gün dahildir.
    [Fact]
    public void YalnizcaSecilenTarihlerdekiIslemlerYazilir()
    {
        Al(_hisse, 1, 101, new DateTime(2026, 12, 1));
        Al(_hisse, 1, 102, new DateTime(2026, 12, 2));
        Al(_hisse, 1, 103, new DateTime(2026, 12, 3, 23, 30, 0));
        Al(_hisse, 1, 104, new DateTime(2026, 12, 4));

        string metin = RaporMetni(new DateTime(2026, 12, 2), new DateTime(2026, 12, 3));

        Assert.Contains("arası, 2 işlem", metin);
        Assert.Contains("102,00", metin);
        Assert.Contains("103,00", metin);
        Assert.DoesNotContain("101,00", metin);
        Assert.DoesNotContain("104,00", metin);
    }

    // Boş portföyün raporu hata vermez, tablo yerine açıklama yazar.
    [Fact]
    public void BosPortfoydeAciklamaYazilir()
    {
        string metin = RaporMetni(Bugun, Bugun);

        Assert.Contains("Portföyde varlık yok.", metin);
        Assert.Contains("Bu tarihler arasında işlem yok.", metin);
    }

    // Uzun işlem listesi sonraki sayfalara geçer.
    [Fact]
    public void UzunListeSonrakiSayfayaGecer()
    {
        for (int i = 0; i < 100; i++)
            Al(_hisse, 1, 100, Bugun.AddDays(-i));

        using var rapor = new PortfoyRaporu(_portfoy, Bugun.AddDays(-99), Bugun);
        rapor.CreateDocument();

        Assert.True(rapor.Pages.Count > 1);
    }

    // Portföye alış ekler.
    private Islem Al(Varlik varlik, decimal miktar, decimal fiyat, DateTime tarih) =>
        _portfoy.IslemEkle(varlik, IslemTuru.Alis, miktar, fiyat, tarih);

    // Raporu oluşturup içindeki yazıları döndürür.
    private string RaporMetni(DateTime baslangic, DateTime bitis)
    {
        using var rapor = new PortfoyRaporu(_portfoy, baslangic, bitis);
        using var akis = new MemoryStream();
        rapor.ExportToText(akis, new DevExpress.XtraPrinting.TextExportOptions { Encoding = Encoding.UTF8 });
        return Encoding.UTF8.GetString(akis.ToArray());
    }
}
