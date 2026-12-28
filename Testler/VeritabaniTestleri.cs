using DevExpress.XtraEditors;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PortfoyTakip.Arayuz;
using PortfoyTakip.Fiyatlar;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;
using PortfoyTakip.Veri;
using PortfoyTakip.YapayZeka;

namespace PortfoyTakip.Testler;

// Yalnızca PORTFOY_TEST_SUNUCUSU ortam değişkeninde bir SQL Server adresi varsa çalışan test.
public sealed class VeritabaniFactAttribute : FactAttribute
{
    // Test sunucusunun bağlantı yazısı.
    public static readonly string? Sunucu = Environment.GetEnvironmentVariable("PORTFOY_TEST_SUNUCUSU");

    // Adres yoksa test atlanır.
    public VeritabaniFactAttribute()
    {
        if (string.IsNullOrEmpty(Sunucu))
            Skip = "PORTFOY_TEST_SUNUCUSU tanımlı değil.";
    }
}

// Gerçek SQL Server ile yapılan testler. Her test kendi veritabanını oluşturur ve sonunda siler.
public class VeritabaniTestleri : IDisposable
{
    // Teste özel veritabanının adı. Programın "PortfoyTakip" veritabanına dokunulmaz.
    private readonly string _ad = $"PortfoyTest_{Guid.NewGuid():N}";
    private readonly SahteFiyatServisi _fiyatlar = new();
    private readonly KayitHatasi _kayitHatasi = new();

    // Aynı gün satıp yeniden alma, yeniden yüklemeden sonra da aynı sonucu verir. Altının iki fiyatı da saklanır.
    [VeritabaniFact]
    public async Task IslemSirasiVeAltinFiyatiSaklanir()
    {
        var altin = new Altin("GRAM", "Gram Altın", AltinBirimi.Gram);
        altin.FiyatlariGuncelle(100, 105, DateTime.Now);
        using (PortfoyServisi servis = await ServisAcAsync())
        {
            Portfoy portfoy = await servis.PortfoyEkleAsync("Deneme");
            await servis.IslemEkleAsync(portfoy, altin, Bilgi(IslemTuru.Alis, 100, DateTime.Today.AddDays(-1)));
            await servis.IslemEkleAsync(portfoy, altin, Bilgi(IslemTuru.Satis, 150, DateTime.Today));
            await servis.IslemEkleAsync(portfoy, altin, Bilgi(IslemTuru.Alis, 200, DateTime.Today));
        }

        using PortfoyServisi yeni = await ServisAcAsync();
        Pozisyon sonuc = Assert.Single(Assert.Single(yeni.Portfoyler).PozisyonlariHesapla());

        Assert.Equal((500m, 200m), (sonuc.GerceklesenKar, sonuc.OrtalamaMaliyet));
        Assert.Equal((100m, 105m), (sonuc.Varlik.SonFiyat, sonuc.Varlik.AlirkenFiyat));
    }

    // Eski sürümün kayıtları yükseltmeden sonra aynı kâr ve maliyeti verir.
    [VeritabaniFact]
    public async Task EskiKayitlarinSonucuYukseltmedeDegismez()
    {
        using (PortfoyContext context = Context())
        {
            await context.GetService<IMigrator>().MigrateAsync("HedefDagilim");
            await context.Database.ExecuteSqlRawAsync("""
                INSERT Portfoyler (Ad) VALUES (N'Eski');
                INSERT Varliklar (Sembol, Ad, SonFiyat, FiyatTarihi, VarlikTuru, AltinBirimi) VALUES (N'GRAM', N'Gram Altın', 210, '2026-12-02', N'Altin', N'Gram');
                INSERT Islemler (PortfoyId, VarlikId, Tur, Miktar, BirimFiyat, Tarih) VALUES
                    (1, 1, N'Alis', 10, 100, '2026-12-01'), (1, 1, N'Satis', 10, 150, '2026-12-02'), (1, 1, N'Alis', 10, 200, '2026-12-02');
                """);
        }

        using PortfoyServisi servis = await ServisAcAsync();
        Pozisyon sonuc = Assert.Single(Assert.Single(servis.Portfoyler).PozisyonlariHesapla());

        // Sırası bilinmeyen eski kayıtlarda önce alış işlenir.
        Assert.Equal((0m, 150m), (sonuc.GerceklesenKar, sonuc.OrtalamaMaliyet));
        Assert.Equal(210, sonuc.Varlik.AlirkenFiyat);
    }

    // Kaydedilemeyen işlem unutulur ve sonraki kayda karışmaz.
    [VeritabaniFact]
    public async Task BasarisizKayitSonrakineKarismaz()
    {
        using PortfoyServisi servis = await ServisAcAsync();
        Portfoy portfoy = await servis.PortfoyEkleAsync("Deneme");
        var hisse = new Hisse("THYAO", "THY");

        _kayitHatasi.Acik = true;
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => servis.IslemEkleAsync(portfoy, hisse, Bilgi(IslemTuru.Alis, 111, DateTime.Today)));
        _kayitHatasi.Acik = false;
        Assert.False(servis.Yuklendi);

        await servis.YukleAsync();
        await servis.IslemEkleAsync(servis.Portfoyler[0], hisse, Bilgi(IslemTuru.Alis, 222, DateTime.Today));

        using PortfoyContext context = Context();
        Assert.Equal(222, Assert.Single(await context.Islemler.ToListAsync()).BirimFiyat);
    }

    // Yeniden yüklemeden önce alınmış portföy nesnesiyle de silme çalışır.
    [VeritabaniFact]
    public async Task EskiNesneyleSilmeCalisir()
    {
        using PortfoyServisi servis = await ServisAcAsync();
        Portfoy eski = await servis.PortfoyEkleAsync("Deneme");
        await servis.YukleAsync();

        await servis.PortfoySilAsync(eski);

        Assert.Empty(servis.Portfoyler);
    }

    // Tamamı satılmış varlığın fiyatı sorulmaz.
    [VeritabaniFact]
    public async Task YalnizcaEldekilerinFiyatiSorulur()
    {
        using PortfoyServisi servis = await ServisAcAsync();
        Portfoy portfoy = await servis.PortfoyEkleAsync("Deneme");
        var kapali = new Hisse("ASELS", "Aselsan");
        await servis.IslemEkleAsync(portfoy, new Hisse("THYAO", "THY"), Bilgi(IslemTuru.Alis, 100, DateTime.Today));
        await servis.IslemEkleAsync(portfoy, kapali, Bilgi(IslemTuru.Alis, 100, DateTime.Today));
        await servis.IslemEkleAsync(portfoy, kapali, Bilgi(IslemTuru.Satis, 110, DateTime.Today));

        await servis.FiyatlariGuncelleAsync(portfoy);

        Assert.Equal(["THYAO"], _fiyatlar.Sorulanlar);
    }

    // Ana pencerede A güncellenirken B ve C seçilirse C hemen güncellenir, A'nın hatası C'de görünmez.
    [VeritabaniFact]
    public void PortfoyDegisinceSonSecilenGuncellenir() => PencereOrtami.Calistir(async () =>
    {
        using (PortfoyServisi hazirlik = await ServisAcAsync())
        {
            foreach ((string ad, string sembol) in new[] { ("A", "THYAO"), ("B", "ASELS"), ("C", "GARAN") })
                await hazirlik.IslemEkleAsync(await hazirlik.PortfoyEkleAsync(ad), new Hisse(sembol, sembol), Bilgi(IslemTuru.Alis, 100, DateTime.Today));
        }

        // Pencere açılır ve A'nın ilk güncellemesi biter.
        using var pencere = new AnaForm(new PortfoyServisi(Context(), new FiyatGuncelleyici([_fiyatlar])), new GeminiServisi());
        bool GuncellemeBitti() => PencereOrtami.Bul<Label>(pencere).Any(y => y.Text.StartsWith("Son güncelleme"));
        pencere.Show();
        await PencereOrtami.Bekle(GuncellemeBitti);
        _fiyatlar.Sorulanlar.Clear();

        // Kullanıcı A'yı yeniden günceller. A'nın fiyatı bekletilir ve sonunda hata verir, diğerleri hemen gelir.
        var aYaniti = new TaskCompletionSource<FiyatBilgisi>();
        _fiyatlar.Guncel = varlik => varlik.Sembol == "THYAO" ? aYaniti.Task : Task.FromResult(new FiyatBilgisi(100, null, DateTime.Now));
        PencereOrtami.Bul<SimpleButton>(pencere).Single(d => d.Text == "Fiyatları Güncelle").PerformClick();
        await PencereOrtami.Bekle(() => _fiyatlar.Sorulanlar.Contains("THYAO"));

        ComboBoxEdit secim = PencereOrtami.Bul<ComboBoxEdit>(pencere).First();
        secim.SelectedIndex = 1;
        await Task.Delay(100);
        secim.SelectedIndex = 2;
        await Task.Delay(100);

        // A'nın eski durumu C'de görünmez.
        Assert.False(GuncellemeBitti());
        aYaniti.SetException(new FiyatAlinamadiException("A hatası"));
        await PencereOrtami.Bekle(GuncellemeBitti);

        Assert.Equal(["THYAO", "GARAN"], _fiyatlar.Sorulanlar);
        Assert.Equal("C", secim.Text);
        Assert.DoesNotContain(PencereOrtami.Bul<Label>(pencere), y => y.Text.Contains("güncellenemedi"));
        Assert.Single(Application.OpenForms.Cast<Form>());
    });

    // Testte kullanılan 10 birimlik işlem.
    private static IslemBilgisi Bilgi(IslemTuru tur, decimal fiyat, DateTime tarih) => new(tur, 10, fiyat, tarih);

    // Teste özel veritabanına bağlanan context.
    private PortfoyContext Context()
    {
        var baglanti = new SqlConnectionStringBuilder(VeritabaniFactAttribute.Sunucu) { InitialCatalog = _ad };
        return new PortfoyContext(new DbContextOptionsBuilder<PortfoyContext>()
            .UseSqlServer(baglanti.ConnectionString).AddInterceptors(_kayitHatasi).Options);
    }

    // Tabloları oluşturulmuş ve verileri yüklenmiş servis.
    private async Task<PortfoyServisi> ServisAcAsync()
    {
        var servis = new PortfoyServisi(Context(), new FiyatGuncelleyici([_fiyatlar]));
        await servis.YukleAsync();
        return servis;
    }

    // Teste özel veritabanını siler. Test atlandıysa bir şey yapmaz.
    public void Dispose()
    {
        if (string.IsNullOrEmpty(VeritabaniFactAttribute.Sunucu))
            return;

        using PortfoyContext context = Context();
        context.Database.EnsureDeleted();
    }

    // İstendiğinde kaydı, veritabanı dışındaki bir hatayla durdurur.
    private class KayitHatasi : SaveChangesInterceptor
    {
        // Hata verilsin mi?
        public bool Acik { get; set; }

        // Kayıttan hemen önce çalışır.
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData olay, InterceptionResult<int> sonuc, CancellationToken iptal = default) =>
            Acik ? throw new InvalidOperationException("Deneme hatası") : ValueTask.FromResult(sonuc);
    }
}
