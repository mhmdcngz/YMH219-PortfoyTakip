using PortfoyTakip.YapayZeka;

namespace PortfoyTakip.Testler;

// Yapay zekanın yazdığı rakamların denetiminin testleri.
public class YorumTestleri
{
    // İşareti veya birimi değişen rakam reddedilir.
    [Theory]
    [InlineData("-500 TL", "500 TL kâr ettin.")]
    [InlineData("-500 TL", "-500 TL kâr")]
    [InlineData("-500 TL", "Kârın -500 TL.")]
    [InlineData("kârı veya zararı 500,00 TL", "+500 TL zarar")]
    [InlineData("kârı veya zararı -500,00 TL (%-5,0)", "%-5,0 kâr ettin.")]
    [InlineData("50 TL", "Payı %50.")]
    [InlineData("%50,0", "Değeri 50 TL.")]
    [InlineData("Varlık sayısı: 3", "Değeri 3 TL.")]
    [InlineData("Toplam değer: 900,00 TL", "900 TL kâr ettin.")]
    [InlineData("kârı veya zararı 500,00 TL (%5,0)", "500 TL zarar ettin.")]
    [InlineData("kârı veya zararı 500,00 TL (%5,0)", "-500 TL durumdasın.")]
    [InlineData("kârı veya zararı -500,00 TL (%-5,0)", "Bu varlıkta 500 TL var.")]
    [InlineData("Toplam değer: 500,00 TL\nkârı veya zararı -500,00 TL", "500 TL'lik kâr elde ettin.")]
    public void IsaretiVeyaBirimiUymayanRakamReddedilir(string gonderilen, string yorum) =>
        Assert.False(PortfoyMetni.RakamlarUyuyor(yorum, gonderilen));

    // Doğru rakamlar Türkçe yazım biçimleri ve yuvarlamalarla kabul edilir.
    [Theory]
    [InlineData("-500 TL", "500 TL zarar ettin.")]
    [InlineData("-500 TL", "Durumun -500 TL.")]
    [InlineData("-500 TL", "-500 TL zarar ettin.")]
    [InlineData("kârı veya zararı 500,00 TL", "+500 TL kâr ettin.")]
    [InlineData("kârı veya zararı 300,00 TL\nkârı veya zararı -500,00 TL", "Hisse 300 TL kâr ederken altın -500 TL durumunda.")]
    [InlineData("kârı veya zararı 300,00 TL\nkârı veya zararı -500,00 TL", "Altın -500 TL, hisse 300 TL kâr.")]
    [InlineData("kârı veya zararı -500,00 TL (%-5,0)", "Altın 500,00 TL (%5,0) kaybettirdi.")]
    [InlineData("kârı veya zararı -500,00 TL (%-5,0)", "Toplam zararın 500 TL, yani %5.")]
    [InlineData("kârı veya zararı 500,00 TL\nkârı veya zararı -300,00 TL", "En çok kazandıran THYAO 500 TL, en çok kaybettiren BTC 300 TL.")]
    [InlineData("kârı veya zararı 500,00 TL\nkârı veya zararı -300,00 TL", "Hisse 500 TL kâr ederken altın 300 TL zarar etti.")]
    [InlineData("Toplam değer: 227.939,89 TL", "Zarara rağmen portföyün 227.940 TL değerinde.")]
    [InlineData("payı %46,1", "Payı yüzde 46, en çok kaybettiren tür.")]
    [InlineData("hedeften 5,0 puan eksik", "Hedefinden 5 puan eksik.")]
    [InlineData("Satışlardan kesinleşen kâr veya zarar: 0,00 TL", "Kesinleşen kârın 0 TL.")]
    [InlineData("kârı veya zararı 500,00 TL", "Altın - 500 TL kâr.")]
    [InlineData("payı %46,1", "Payı % 46,1.")]
    [InlineData("Varlık sayısı: 3", "Portföyünde 3 varlık var.")]
    public void DogruRakamlarKabulEdilir(string gonderilen, string yorum) =>
        Assert.True(PortfoyMetni.RakamlarUyuyor(yorum, gonderilen));

    // Çok büyük veya çok basamaklı sayı programı durdurmaz, yorum reddedilir.
    [Theory]
    [InlineData("1234567890123456789012345678901234567890 TL")]
    [InlineData("1,12345678901234567890123456789 TL")]
    public void SinirDisiSayiReddedilir(string yorum) =>
        Assert.False(PortfoyMetni.RakamlarUyuyor(yorum, "Toplam değer: 1,12 TL"));
}
