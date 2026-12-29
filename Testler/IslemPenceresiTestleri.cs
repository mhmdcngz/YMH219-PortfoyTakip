using DevExpress.XtraEditors;
using Microsoft.EntityFrameworkCore;
using PortfoyTakip.Arayuz;
using PortfoyTakip.Fiyatlar;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;
using PortfoyTakip.Veri;

namespace PortfoyTakip.Testler;

// Kayıt sürerken işlem penceresinin davranışının testleri. Veritabanına bağlanılmaz.
public class IslemPenceresiTestleri
{
    // Fiyat beklenirken kutular kilitlenir ve Kaydet'e basıldığında görülen bilgiler kaydedilir.
    [Fact]
    public void KayitSurerkenKutularKilitlenir() => PencereOrtami.Calistir(async () =>
    {
        using var ortam = new Ortam();
        ortam.KaydaBasla();

        Assert.All(new BaseEdit[] { ortam.Miktar, ortam.Fiyat, ortam.Tarih, ortam.Yon }, kutu => Assert.False(kutu.Enabled));
        ortam.GecmisFiyat.SetResult(new FiyatBilgisi(90, null, Ortam.Dun));
        await PencereOrtami.Bekle(() => ortam.Kayitlar.Count > 0 && ortam.Miktar.Enabled);

        Assert.Equal(new IslemBilgisi(IslemTuru.Alis, 10, 123, Ortam.Dun), Assert.Single(ortam.Kayitlar));

        // Kayıt hatasından sonra kutular açılır, sabitlenmiş varlık kapalı kalır.
        Assert.All(new BaseEdit[] { ortam.Fiyat, ortam.Tarih, ortam.Yon }, kutu => Assert.True(kutu.Enabled));
        Assert.All(PencereOrtami.Bul<ComboBoxEdit>(ortam.Pencere), kutu => Assert.False(kutu.Enabled));
    });

    // Beklerken bir bilgi yine de değişirse kayıt yapılmaz, kullanıcının onayı yeniden istenir.
    [Fact]
    public void BeklerkenDegisenBilgiKaydedilmez() => PencereOrtami.Calistir(async () =>
    {
        using var ortam = new Ortam();
        ortam.KaydaBasla();

        ortam.Miktar.Value = 99;
        ortam.GecmisFiyat.SetResult(new FiyatBilgisi(90, null, Ortam.Dun));
        await PencereOrtami.Bekle(() => ortam.Miktar.Enabled);

        Assert.Empty(ortam.Kayitlar);
        Assert.Contains(PencereOrtami.Bul<Label>(ortam.Pencere), yazi => yazi.Text.Contains("yeniden kaydet"));
    });

    // Altın alırken satış fiyatı, satarken alış fiyatı önerilir. Elle yazılan fiyat korunur.
    [Fact]
    public void AltindaYoneGoreFiyatOnerilir() => PencereOrtami.Calistir(async () =>
    {
        using var ortam = new Ortam(new Altin("GRAM", "Gram Altın", AltinBirimi.Gram));
        await PencereOrtami.Bekle(() => ortam.Fiyat.Value == 105);

        ortam.Yon.EditValue = IslemTuru.Satis;
        Assert.Equal(100, ortam.Fiyat.Value);

        ortam.Fiyat.Value = 77;
        ortam.Yon.EditValue = IslemTuru.Alis;
        Assert.Equal(77, ortam.Fiyat.Value);
    });

    // Fiyatı hazır bir varlıkla açılmış pencere. Geçmiş fiyat, test izin verene kadar gelmez.
    private sealed class Ortam : IDisposable
    {
        // Testte seçilen geçmiş gün.
        public static readonly DateTime Dun = DateTime.Today.AddDays(-1);

        // Veritabanına bağlanmayan servis.
        private readonly PortfoyServisi _servis;

        // Pencereyi verilen varlıkla açar, varlık verilmezse hisse kullanılır.
        public Ortam(Varlik? varlik = null)
        {
            varlik ??= new Hisse("THYAO", "Türk Hava Yolları");
            var fiyatlar = new SahteFiyatServisi { Gecmis = (_, _) => GecmisFiyat.Task };
            var guncelleyici = new FiyatGuncelleyici([fiyatlar]);
            guncelleyici.GuncelleAsync([varlik]).GetAwaiter().GetResult();

            // Yalnızca bellekteki varlık listesi okunur, bu adrese bağlanılmaz.
            var ayarlar = new DbContextOptionsBuilder<PortfoyContext>().UseSqlServer("Server=kullanilmaz").Options;
            _servis = new PortfoyServisi(new PortfoyContext(ayarlar), guncelleyici);
            Pencere = new IslemPenceresi(new Portfoy("Deneme"), _servis, (_, bilgi) =>
            {
                Kayitlar.Add(bilgi);
                return Task.FromResult<string?>("Deneme hatası");
            });
            Pencere.VarlikHazirla(varlik, IslemTuru.Alis);
            Pencere.Show();
        }

        // Açılan pencere, kaydedilmek istenenler ve bekletilen fiyat yanıtı.
        public IslemPenceresi Pencere { get; }
        public List<IslemBilgisi> Kayitlar { get; } = [];
        public TaskCompletionSource<FiyatBilgisi> GecmisFiyat { get; } = new();

        // Penceredeki kutular.
        public SpinEdit Miktar => PencereOrtami.Bul<SpinEdit>(Pencere).First();
        public SpinEdit Fiyat => PencereOrtami.Bul<SpinEdit>(Pencere).Last();
        public DateEdit Tarih => PencereOrtami.Bul<DateEdit>(Pencere).Single();
        public RadioGroup Yon => PencereOrtami.Bul<RadioGroup>(Pencere).Single();

        // Kutuları doldurur, dünü seçer ve fiyat yanıtı gelmeden Kaydet'e basar.
        public void KaydaBasla()
        {
            Miktar.Value = 10;
            Fiyat.Value = 123;
            Tarih.DateTime = Dun;
            PencereOrtami.Bul<SimpleButton>(Pencere).Single(d => d.Text == "Kaydet").PerformClick();
        }

        // Pencereyi ve servisi kapatır.
        public void Dispose()
        {
            Pencere.Dispose();
            _servis.Dispose();
        }
    }
}
