using PortfoyTakip.Arayuz;

namespace PortfoyTakip.Testler;

// Güncelleme sürerken portföy değiştirmenin testleri. Pencere ve internet gerekmez.
public class GuncellemeSirasiTestleri
{
    // A güncellenirken B ve C seçilirse, A bitince beklemeden yalnızca C güncellenir.
    [Fact]
    public async Task SonSecilenPortfoyBeklemedenGuncellenir()
    {
        int? secili = 1;
        var aYaniti = new TaskCompletionSource();
        var guncellenenler = new List<(int?, bool)>();
        var sira = new GuncellemeSirasi(() => secili, async kullaniciIstedi =>
        {
            int? portfoy = secili;
            guncellenenler.Add((portfoy, kullaniciIstedi));
            if (portfoy == 1)
                await aYaniti.Task;
            return portfoy;
        });

        Task a = sira.IsteAsync(kullaniciIstedi: true);
        secili = 2;
        await sira.IsteAsync(kullaniciIstedi: false);
        secili = 3;
        await sira.IsteAsync(kullaniciIstedi: false);
        Assert.True(sira.Suruyor);
        aYaniti.SetResult();
        await a;

        Assert.Equal([(1, true), (3, false)], guncellenenler);
        Assert.False(sira.Suruyor);
    }

    // Seçim değişmediyse aynı portföy ikinci kez güncellenmez.
    [Fact]
    public async Task AyniPortfoyIkinciKezGuncellenmez()
    {
        int sayi = 0;
        var yanit = new TaskCompletionSource();
        var sira = new GuncellemeSirasi(() => 1, async _ =>
        {
            sayi++;
            await yanit.Task;
            return 1;
        });

        Task ilk = sira.IsteAsync(false);
        await sira.IsteAsync(false);
        yanit.SetResult();
        await ilk;

        Assert.Equal(1, sayi);
    }

    // Beklenmeyen bir hatadan sonra yeni istekler çalışmaya devam eder.
    [Fact]
    public async Task HatadanSonraYenidenCalisir()
    {
        bool hataVer = true;
        var sira = new GuncellemeSirasi(() => 1, _ => hataVer ? throw new InvalidOperationException() : Task.FromResult<int?>(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => sira.IsteAsync(false));
        hataVer = false;
        await sira.IsteAsync(false);

        Assert.False(sira.Suruyor);
    }
}
