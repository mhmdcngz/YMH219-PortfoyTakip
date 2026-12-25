using DevExpress.XtraEditors;
using Microsoft.Data.SqlClient;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Veri;

namespace PortfoyTakip.Arayuz;

// Programın ana penceresi. Menüyü ve sayfaları gösterir, kullanıcının isteklerini yürütür.
public class AnaForm : XtraForm
{
    // Portföy yokken ve portföy boşken tabloda görünen yazılar.
    private const string PortfoyYok = "Henüz portföy yok. \"Yeni Portföy\" düğmesiyle başlayabilirsin.";
    private const string IslemYok = "Bu portföyde henüz varlık yok.";
    private const string BaglantiYok = "Veritabanına bağlanılamadı. Docker Desktop'ın ve SQL Server'ın çalıştığını kontrol edip \"Fiyatları Güncelle\" düğmesine bas.";

    // Veritabanı ve fiyat işlemleri.
    private readonly PortfoyServisi _servis = new();

    // Veritabanı işlerinin aynı anda değil, sırayla yapılmasını sağlar.
    private readonly SemaphoreSlim _sira = new(1, 1);

    // Fiyatları dakikada bir kendiliğinden günceller.
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 60_000 };

    // Menü ve açık olan sayfa.
    private YanMenu? _menu;
    private Control? _sayfa;

    // Açık olan sayfanın adı ve seçili portföy.
    private string _sayfaAdi = YanMenu.Portfoyum;
    private Portfoy? _seciliPortfoy;

    // Fiyat durumu, tema değişince yeniden yazılabilsin diye saklanır.
    private string _durum = "";
    private bool _guncelleniyor;

    // Veriler veritabanından yüklendi mi?
    private bool _yuklendi;

    // Pencereyi ekrana sığacak boyutta oluşturur.
    public AnaForm()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Portföy Takip";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1360, 800);
        MinimumSize = new Size(1280, 680);
        ArayuzuKur();

        _zamanlayici.Tick += async (_, _) => await FiyatlariGuncelleAsync(kullaniciIstedi: false);
    }

    // Pencere küçük ekrana sığmıyorsa tam ekran açılır, sonra veriler yüklenir.
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        // Açılışta hiçbir düğme seçili görünmesin.
        ActiveControl = null;
        Rectangle ekran = Screen.FromControl(this).WorkingArea;
        if (Width > ekran.Width || Height > ekran.Height)
            WindowState = FormWindowState.Maximized;

        await FiyatlariGuncelleAsync(kullaniciIstedi: true);
        if (!IsDisposed)
            _zamanlayici.Start();
    }

    // Pencere kapanınca zamanlayıcıyı ve veritabanı bağlantısını kapatır.
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _zamanlayici.Dispose();
            _servis.Dispose();
        }

        base.Dispose(disposing);
    }

    // Menüyü ve sayfayı seçili temanın renkleriyle baştan kurar.
    private void ArayuzuKur()
    {
        SuspendLayout();
        _menu?.Dispose();
        BackColor = Tema.Secili.Zemin;
        _menu = new YanMenu(_sayfaAdi) { Dock = DockStyle.Left };
        _menu.SayfaSecildi += ad => Ertele(() => SayfaAc(ad));
        _menu.TemaDegistirildi += () => Ertele(TemaDegistir);

        SayfayiKur();
        Controls.Add(_menu);
        ResumeLayout();
    }

    // Menü kendi tıklama olayını bitirmeden silinmesin diye işi hemen sonrasına bırakır.
    private void Ertele(Action islem) => BeginInvoke(islem);

    // Menüden seçilen sayfayı açar.
    private void SayfaAc(string ad)
    {
        _sayfaAdi = ad;
        ArayuzuKur();
    }

    // Açık ve koyu tema arasında geçer.
    private void TemaDegistir()
    {
        Tema.Degistir();
        ArayuzuKur();
    }

    // Seçili sayfayı oluşturur ve doldurur.
    private void SayfayiKur()
    {
        _sayfa?.Dispose();
        if (_sayfaAdi == YanMenu.Portfoyum)
        {
            var sayfa = new PortfoySayfasi();
            sayfa.PortfoySecildi += async portfoy => await PortfoySecAsync(portfoy);
            sayfa.YeniPortfoyIstendi += async () => await PortfoyEkleAsync();
            sayfa.PortfoySilIstendi += async () => await PortfoySilAsync();
            sayfa.GuncellemeIstendi += async () => await FiyatlariGuncelleAsync(kullaniciIstedi: true);
            _sayfa = sayfa;
        }
        else
        {
            _sayfa = new HazirlaniyorSayfasi(_sayfaAdi);
        }

        _sayfa.Dock = DockStyle.Fill;
        Controls.Add(_sayfa);
        _sayfa.BringToFront();
        SayfayiYenile();
    }

    // Açık sayfadaki bilgileri yeniler.
    private void SayfayiYenile()
    {
        if (_sayfa is not PortfoySayfasi sayfa)
            return;

        string bosYazi = !_yuklendi ? (_guncelleniyor ? "Yükleniyor..." : BaglantiYok)
            : _seciliPortfoy is null ? PortfoyYok : IslemYok;
        sayfa.Goster(_servis.Portfoyler, _seciliPortfoy, bosYazi);
        sayfa.DurumGoster(_durum, _guncelleniyor);
    }

    // Seçilen portföyü gösterir ve fiyatlarını günceller.
    private async Task PortfoySecAsync(Portfoy portfoy)
    {
        _seciliPortfoy = portfoy;
        SayfayiYenile();
        await FiyatlariGuncelleAsync(kullaniciIstedi: false);
    }

    // Adını sorup yeni portföy ekler.
    private async Task PortfoyEkleAsync()
    {
        string? ad = XtraInputBox.Show(this, "Portföyün adı:", "Yeni Portföy", "");
        if (ad is null)
            return;

        await CalistirAsync(async () => _seciliPortfoy = await _servis.PortfoyEkleAsync(ad));
    }

    // Onay alıp seçili portföyü siler.
    private async Task PortfoySilAsync()
    {
        if (_seciliPortfoy is not Portfoy portfoy)
            return;

        string soru = $"\"{portfoy.Ad}\" portföyü ve içindeki {portfoy.Islemler.Count} işlem silinecek. Bu geri alınamaz. Silinsin mi?";
        if (XtraMessageBox.Show(this, soru, "Portföyü Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        await CalistirAsync(async () =>
        {
            await _servis.PortfoySilAsync(portfoy);
            _seciliPortfoy = _servis.Portfoyler.FirstOrDefault();
        });
    }

    // Fiyatları günceller. Kendiliğinden çalışırken hata penceresi açmaz, durumu ekrana yazar.
    private async Task FiyatlariGuncelleAsync(bool kullaniciIstedi)
    {
        if (_guncelleniyor)
            return;

        _guncelleniyor = true;
        SayfayiYenile();
        await CalistirAsync(async () =>
        {
            if (_seciliPortfoy is null || _seciliPortfoy.Islemler.Count == 0)
            {
                _durum = "";
                return;
            }

            List<string> hatalar = await _servis.FiyatlariGuncelleAsync(_seciliPortfoy);
            _durum = hatalar.Count == 0
                ? $"Son güncelleme: {DateTime.Now:HH:mm}"
                : $"{hatalar.Count} varlık güncellenemedi, son bilinen fiyat gösteriliyor";
            if (kullaniciIstedi && hatalar.Count > 0)
                HataGoster(string.Join(Environment.NewLine, hatalar));
        }, hatayiGoster: kullaniciIstedi);

        _guncelleniyor = false;
        SayfayiYenile();
    }

    // Bir işi sırası gelince yapar, hataları yakalar ve sayfayı yeniler.
    private async Task CalistirAsync(Func<Task> islem, bool hatayiGoster = true)
    {
        await _sira.WaitAsync();
        try
        {
            // Açılışta veritabanına ulaşılamadıysa her işten önce yeniden denenir.
            if (!_yuklendi)
            {
                await _servis.YukleAsync();
                _yuklendi = true;
                _seciliPortfoy = _servis.Portfoyler.FirstOrDefault();
            }

            await islem();
        }
        catch (Exception) when (IsDisposed)
        {
            // Pencere kapanırken yarım kalan işin hatası gösterilmez.
        }
        catch (Exception hata)
        {
            if (hatayiGoster)
                HataGoster(HataMesaji(hata));
        }
        finally
        {
            _sira.Release();
        }

        if (!IsDisposed)
            SayfayiYenile();
    }

    // Hatayı kullanıcının anlayacağı bir cümleye çevirir.
    private static string HataMesaji(Exception hata)
    {
        // Veritabanı hatası başka bir hatanın içinde gelebilir.
        for (Exception? ic = hata; ic is not null; ic = ic.InnerException)
        {
            if (ic is SqlException)
                return "Veritabanına ulaşılamadı. Docker Desktop'ın ve SQL Server'ın çalıştığını kontrol edip yeniden dene.";
        }

        return hata is ArgumentException or InvalidOperationException
            ? hata.Message
            : $"Beklenmeyen bir hata oluştu: {hata.Message}";
    }

    // Hata penceresini açar.
    private void HataGoster(string mesaj) =>
        XtraMessageBox.Show(this, mesaj, "Portföy Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
