using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Testler;

// Ortalama maliyet, kâr/zarar ve satış kurallarının testleri.
// Her test boş bir portföyle başlar, veritabanı ve internet gerekmez.
public class PozisyonTestleri
{
    // Testlerde kullanılan portföy ve hisse.
    private readonly Portfoy _portfoy = new("Deneme");
    private readonly Hisse _hisse = new("THYAO", "Türk Hava Yolları");

    // İki farklı fiyattan alışın ortalaması alınır.
    [Fact]
    public void IkiAlistaOrtalamaMaliyetHesaplanir()
    {
        Al(10, 300, gun: 1);
        Al(10, 400, gun: 2);

        Pozisyon sonuc = _portfoy.PozisyonHesapla(_hisse);

        Assert.Equal(20, sonuc.Miktar);
        Assert.Equal(350, sonuc.OrtalamaMaliyet);
    }

    // Satış kârı kesinleştirir ama kalanların ortalama maliyetini değiştirmez.
    [Fact]
    public void SatisKariKesinlestirirOrtalamayiDegistirmez()
    {
        Al(10, 300, gun: 1);
        Al(10, 400, gun: 2);
        Sat(10, 450, gun: 3);

        Pozisyon sonuc = _portfoy.PozisyonHesapla(_hisse);

        Assert.Equal(10, sonuc.Miktar);
        Assert.Equal(350, sonuc.OrtalamaMaliyet);
        Assert.Equal(1000, sonuc.GerceklesenKar);
    }

    // Maliyetin altına satış zarar yazar.
    [Fact]
    public void MaliyetinAltinaSatisZararYazar()
    {
        Al(10, 300, gun: 1);
        Sat(4, 250, gun: 2);

        Assert.Equal(-200, _portfoy.PozisyonHesapla(_hisse).GerceklesenKar);
    }

    // Hepsi satılıp yeniden alınınca eski maliyet yeni ortalamaya karışmaz.
    [Fact]
    public void HepsiSatilincaMaliyetSifirdanBaslar()
    {
        Al(10, 300, gun: 1);
        Sat(10, 350, gun: 2);
        Al(5, 100, gun: 3);

        Assert.Equal(100, _portfoy.PozisyonHesapla(_hisse).OrtalamaMaliyet);
    }

    // Güncel kâr son fiyata göre hesaplanır.
    [Fact]
    public void GuncelKarSonFiyataGoreHesaplanir()
    {
        Al(10, 200, gun: 1);
        _hisse.FiyatGuncelle(250, new DateTime(2026, 12, 2));

        Pozisyon sonuc = _portfoy.PozisyonHesapla(_hisse);

        Assert.Equal(2500, sonuc.GuncelDeger);
        Assert.Equal(500, sonuc.GuncelKar);
        Assert.Equal(25, sonuc.GuncelKarYuzdesi);
    }

    // Fiyat bilinmiyorsa kâr sıfır değil, boş olur.
    [Fact]
    public void FiyatYoksaGuncelKarBosOlur()
    {
        Al(10, 200, gun: 1);

        Assert.Null(_portfoy.PozisyonHesapla(_hisse).GuncelKar);
    }

    // Elde olandan fazlası satılamaz ve hatalı işlem portföye eklenmez.
    [Fact]
    public void EldekindenFazlasiSatilamaz()
    {
        Al(10, 300, gun: 1);

        Assert.Throws<InvalidOperationException>(() => Sat(11, 350, gun: 2));
        Assert.Single(_portfoy.Islemler);
    }

    // Satışın tarihi alıştan önceyse elde henüz varlık yoktur.
    [Fact]
    public void AlistanOncekiTariheSatisEklenemez()
    {
        Al(10, 300, gun: 5);

        Assert.Throws<InvalidOperationException>(() => Sat(1, 350, gun: 4));
    }

    // Sonraki bir satışın dayandığı alış silinemez.
    [Fact]
    public void SatisinDayandigiAlisSilinemez()
    {
        Islem alis = Al(10, 300, gun: 1);
        Sat(5, 350, gun: 2);

        Assert.Throws<InvalidOperationException>(() => _portfoy.IslemSil(alis));
        Assert.Equal(2, _portfoy.Islemler.Count);
    }

    // Düzenleme satışı bozuyorsa reddedilir ve işlem eski halinde kalır.
    [Fact]
    public void SatisiBozanDuzenlemeReddedilir()
    {
        Islem alis = Al(10, 300, gun: 1);
        Sat(5, 350, gun: 2);

        Assert.Throws<InvalidOperationException>(
            () => _portfoy.IslemGuncelle(alis, IslemTuru.Alis, 4, 300, alis.Tarih));
        Assert.Equal(10, alis.Miktar);
    }

    // Aynı gün önce satış, sonra alış yapıldıysa yeni alış önceki satışın kârını değiştirmez.
    [Fact]
    public void AyniGundeIslemlerGirildigiSiraylaHesaplanir()
    {
        Al(10, 100, gun: 1);
        Sat(10, 150, gun: 2);
        Al(10, 200, gun: 2);

        Pozisyon sonuc = _portfoy.PozisyonHesapla(_hisse);

        Assert.Equal(500, sonuc.GerceklesenKar);
        Assert.Equal(200, sonuc.OrtalamaMaliyet);
    }

    // Aralık 2026'nın verilen gününe alış ekler.
    private Islem Al(decimal miktar, decimal fiyat, int gun) =>
        _portfoy.IslemEkle(_hisse, IslemTuru.Alis, miktar, fiyat, new DateTime(2026, 12, gun));

    // Aralık 2026'nın verilen gününe satış ekler.
    private Islem Sat(decimal miktar, decimal fiyat, int gun) =>
        _portfoy.IslemEkle(_hisse, IslemTuru.Satis, miktar, fiyat, new DateTime(2026, 12, gun));
}
