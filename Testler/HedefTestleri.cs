using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Testler;

// Hedef dağılım kurallarının testleri.
public class HedefTestleri
{
    // Testlerde kullanılan portföy.
    private readonly Portfoy _portfoy = new("Deneme");

    // Hedeflerin toplamı 100 değilse kabul edilmez ve eski hedefler korunur.
    [Fact]
    public void ToplamYuzDegilseReddedilir()
    {
        _portfoy.HedefleriBelirle(new Dictionary<string, decimal> { ["Altın"] = 60, ["Hisse"] = 40 });

        Assert.Throws<ArgumentException>(
            () => _portfoy.HedefleriBelirle(new Dictionary<string, decimal> { ["Altın"] = 60, ["Hisse"] = 30 }));
        Assert.Equal(100, _portfoy.Hedefler.Sum(h => h.Yuzde));
    }

    // Payın hedeften kaç puan uzak olduğu hesaplanır. Elde olmayan tür de görünür.
    [Fact]
    public void HedeftenSapmaHesaplanir()
    {
        var hisse = new Hisse("THYAO", "Türk Hava Yolları");
        _portfoy.IslemEkle(hisse, IslemTuru.Alis, 10, 100, new DateTime(2026, 12, 1));
        hisse.FiyatGuncelle(100, new DateTime(2026, 12, 2));
        _portfoy.HedefleriBelirle(new Dictionary<string, decimal> { ["Hisse"] = 70, ["Altın"] = 30 });

        IReadOnlyList<TurDurumu> dagilim = new PortfoyOzeti(_portfoy).Dagilim;

        Assert.Equal(30, dagilim.Single(d => d.Tur == "Hisse").Fark);
        Assert.Equal(-30, dagilim.Single(d => d.Tur == "Altın").Fark);
    }

    // Bütün yüzdeler sıfırlanınca hedef kaldırılır.
    [Fact]
    public void HepsiSifirsaHedefKalkar()
    {
        _portfoy.HedefleriBelirle(new Dictionary<string, decimal> { ["Altın"] = 100 });
        _portfoy.HedefleriBelirle(new Dictionary<string, decimal> { ["Altın"] = 0 });

        Assert.Empty(_portfoy.Hedefler);
        Assert.False(new PortfoyOzeti(_portfoy).HedefVar);
    }
}
