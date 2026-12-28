using PortfoyTakip.Fiyatlar;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Testler;

// Alış ve satış fiyatlarının ayrı tutulmasının testleri.
public class FiyatTestleri
{
    // Altın alırken satıcının satış fiyatı, satarken alış fiyatı geçerlidir.
    [Fact]
    public async Task AltindaIkiFiyatDaKorunur()
    {
        var altin = new Altin("GRAM", "Gram Altın", AltinBirimi.Gram);

        Assert.Empty(await new FiyatGuncelleyici([new SahteFiyatServisi()]).GuncelleAsync([altin]));

        Assert.Equal(105, altin.AlirkenFiyat);
        Assert.Equal(100, altin.SonFiyat);
        Assert.Equal(200, altin.DegerHesapla(2));
    }

    // Hiç fiyatı yoksa alırken önerilecek fiyat da yoktur, tek fiyat gelirse iki yönde de o kullanılır.
    [Fact]
    public void TekFiyatIkiYondeDeKullanilir()
    {
        Varlik[] varliklar = [new Altin("GRAM", "Gram Altın", AltinBirimi.Gram), new Doviz("USD", "Dolar"), new Hisse("THYAO", "THY")];
        foreach (Varlik varlik in varliklar)
        {
            Assert.Null(varlik.AlirkenFiyat);
            varlik.FiyatGuncelle(50, DateTime.Now);
            Assert.Equal(50, varlik.AlirkenFiyat);
        }
    }

    // Tamamı satılan varlık güncellenecekler arasında yer almaz.
    [Fact]
    public void KapanmisPozisyonGuncellenmez()
    {
        var portfoy = new Portfoy("Deneme");
        var acik = new Hisse("THYAO", "THY");
        var kapali = new Hisse("ASELS", "Aselsan");
        portfoy.IslemEkle(acik, IslemTuru.Alis, 10, 100, DateTime.Today);
        portfoy.IslemEkle(kapali, IslemTuru.Alis, 10, 100, DateTime.Today);
        portfoy.IslemEkle(kapali, IslemTuru.Satis, 10, 110, DateTime.Today);

        Assert.Equal([acik], portfoy.EldekiVarliklar());
    }
}
