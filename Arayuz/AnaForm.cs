using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Printing;
using System.IO;
using DevExpress.XtraEditors;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Varliklar;
using PortfoyTakip.Veri;
using PortfoyTakip.YapayZeka;

namespace PortfoyTakip.Arayuz;

// Programın ana penceresi. Menüyü ve sayfaları gösterir, kullanıcının isteklerini yürütür.
public class AnaForm : XtraForm
{
    // Portföy yokken ve portföy boşken tabloda görünen yazılar.
    private const string PortfoyYok = "Henüz portföy yok. \"Yeni Portföy\" düğmesiyle başlayabilirsin.";
    private const string IslemYok = "Bu portföyde henüz işlem yok. \"İşlem Ekle\" düğmesiyle ilk alışını girebilirsin.";
    private const string BaglantiYok = "Veritabanına bağlanılamadı. Docker Desktop'ın ve SQL Server'ın çalıştığını kontrol edip \"Fiyatları Güncelle\" düğmesine bas.";

    // Veritabanı ve fiyat işlemleri.
    private readonly PortfoyServisi _servis;

    // Cümleleri çözen yapay zeka servisi.
    private readonly IYapayZekaServisi _yapayZeka;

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

    // Son yorum ve ait olduğu portföy. Sayfa değişince kaybolmasın diye saklanır.
    private (int PortfoyId, string Metin) _yorum;

    // Son fiyat durumu ve ait olduğu portföy. Başka portföyde gösterilmez.
    private (int PortfoyId, string Metin) _durum;

    // Güncelleme sürerken başka portföy seçilirse onu da günceller.
    private readonly GuncellemeSirasi _guncelleme;

    // Pencereyi ekrana sığacak boyutta oluşturur.
    public AnaForm(PortfoyServisi servis, IYapayZekaServisi yapayZeka)
    {
        _servis = servis;
        _yapayZeka = yapayZeka;
        _guncelleme = new GuncellemeSirasi(() => _seciliPortfoy?.Id, SeciliyiGuncelleAsync);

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

        // Raporun hazırlanması sürebilir. Menü ve sayfa yerleştikten sonra doldurulur, yoksa ekran dağınık görünür.
        Update();
        SayfayiYenile();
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

    // Seçili sayfayı oluşturur. İçi, pencere yerleştikten sonra doldurulur.
    private void SayfayiKur()
    {
        _sayfa?.Dispose();
        if (_sayfaAdi == YanMenu.Islemler)
        {
            var sayfa = new IslemlerSayfasi();
            sayfa.IslemEkleIstendi += async () => await IslemEkleAsync();
            sayfa.DuzenlemeIstendi += IslemDuzenle;
            sayfa.SilmeIstendi += async islem => await IslemSilAsync(islem);
            sayfa.ExcelIstendi += () => DosyayaKaydet("Excel'e Aktar", "Excel dosyası", "xlsx", "işlemler", sayfa.ExceleAktar);
            _sayfa = sayfa;
        }
        else if (_sayfaAdi == YanMenu.YapayZeka)
        {
            var sayfa = new YapayZekaSayfasi();
            sayfa.CumleGonderildi += async cumle => await CumledenIslemEkleAsync(sayfa, cumle);
            sayfa.Yorum.YorumIstendi += async () => await PortfoyuYorumlaAsync(sayfa.Yorum);
            sayfa.Yorum.Goster(_yorum.PortfoyId == _seciliPortfoy?.Id ? _yorum.Metin : "");
            _sayfa = sayfa;
        }
        else if (_sayfaAdi == YanMenu.Rapor)
        {
            var sayfa = new RaporSayfasi();
            sayfa.PdfIstendi += () => DosyayaKaydet("PDF Kaydet", "PDF dosyası", "pdf", "raporu", sayfa.PdfKaydet);
            sayfa.YazdirIstendi += () => Yazdir(sayfa);
            _sayfa = sayfa;
        }
        else
        {
            var sayfa = new PortfoySayfasi();
            sayfa.PortfoySecildi += async portfoy => await PortfoySecAsync(portfoy);
            sayfa.YeniPortfoyIstendi += async () => await PortfoyEkleAsync();
            sayfa.PortfoySilIstendi += async () => await PortfoySilAsync();
            sayfa.GuncellemeIstendi += async () => await FiyatlariGuncelleAsync(kullaniciIstedi: true);
            sayfa.HedefIstendi += HedefBelirle;
            sayfa.VarlikIslemiIstendi += async (varlik, tur) => await IslemEkleAsync(varlik, tur);
            sayfa.IslemEkleIstendi += async () => await IslemEkleAsync();
            _sayfa = sayfa;
        }

        _sayfa.Dock = DockStyle.Fill;
        Controls.Add(_sayfa);
        _sayfa.BringToFront();
    }

    // Açık sayfadaki bilgileri yeniler.
    private void SayfayiYenile()
    {
        // Veritabanına ulaşılamıyorsa kaydedilip kaydedilmediği belli olmayan bilgiler gösterilmez.
        Portfoy? portfoy = _servis.Yuklendi ? _seciliPortfoy : null;
        string bosYazi = !_servis.Yuklendi ? (_guncelleme.Suruyor ? "Yükleniyor..." : BaglantiYok)
            : portfoy is null ? PortfoyYok : IslemYok;

        if (_sayfa is PortfoySayfasi portfoySayfasi)
        {
            portfoySayfasi.Goster(_servis.Yuklendi ? _servis.Portfoyler : [], portfoy, bosYazi);
            portfoySayfasi.DurumGoster(_durum.PortfoyId == portfoy?.Id ? _durum.Metin : "", _guncelleme.Suruyor);
        }
        else if (_sayfa is IslemlerSayfasi islemlerSayfasi)
        {
            islemlerSayfasi.Goster(portfoy, bosYazi);
        }
        else if (_sayfa is RaporSayfasi raporSayfasi)
        {
            raporSayfasi.Goster(portfoy, bosYazi);
        }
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

    // İşlem penceresini açıp yeni işlem ekler, sonra fiyatları günceller.
    // Tablodaki Al veya Sat düğmesinden gelindiyse varlık ve işlem türü hazır gelir.
    private async Task IslemEkleAsync(Varlik? hazirVarlik = null, IslemTuru hazirTur = IslemTuru.Alis)
    {
        if (_seciliPortfoy is null)
            return;

        using var pencere = new IslemPenceresi(_seciliPortfoy, _servis,
            (varlik, bilgi) => DeneAsync(() => _servis.IslemEkleAsync(_seciliPortfoy!, varlik, bilgi)));
        if (hazirVarlik is not null)
            pencere.VarlikHazirla(hazirVarlik, hazirTur);
        if (pencere.ShowDialog(this) == DialogResult.OK)
            await FiyatlariGuncelleAsync(kullaniciIstedi: false);
    }

    // Cümleyi yapay zekaya çözdürür ve bulunan her işlem için dolu işlem penceresini açar.
    // Yapay zeka kayıt yapamaz, her işlemi kullanıcı onaylar.
    private async Task CumledenIslemEkleAsync(YapayZekaSayfasi sayfa, string cumle)
    {
        if (!_servis.Yuklendi || _seciliPortfoy is null)
        {
            sayfa.SonucGoster(_servis.Yuklendi ? "Önce Portföyüm sayfasından bir portföy ekle." : BaglantiYok, hata: true, kutuyuBosalt: false);
            return;
        }

        sayfa.Mesgul("Cümle çözülüyor...");
        CumleSonucu sonuc;
        try
        {
            sonuc = await _yapayZeka.CumleyiCozAsync(cumle);
        }
        catch (Exception hata) when (hata is YapayZekaException or InvalidOperationException)
        {
            if (!sayfa.IsDisposed)
                sayfa.SonucGoster(hata.Message, hata: true, kutuyuBosalt: false);
            return;
        }

        // Beklerken başka sayfaya geçildiyse pencere açılmaz.
        if (sayfa.IsDisposed)
            return;

        int kaydedilen = 0;
        foreach (CozulenIslem cozulen in sonuc.Islemler)
        {
            using var pencere = new IslemPenceresi(_seciliPortfoy!, _servis,
                (varlik, bilgi) => DeneAsync(() => _servis.IslemEkleAsync(_seciliPortfoy!, varlik, bilgi)));
            pencere.CumledenDoldur(cozulen);
            if (pencere.ShowDialog(this) == DialogResult.OK)
                kaydedilen++;
        }

        sayfa.SonucGoster(CumleSonucMetni(sonuc, kaydedilen), hata: false, kutuyuBosalt: kaydedilen > 0);
        if (kaydedilen > 0)
            await FiyatlariGuncelleAsync(kullaniciIstedi: false);
    }

    // Seçili portföyün rakamlarını yapay zekaya yorumlatır.
    private async Task PortfoyuYorumlaAsync(YorumKarti kart)
    {
        if (!_servis.Yuklendi || _seciliPortfoy is not Portfoy portfoy)
        {
            kart.Goster(_servis.Yuklendi ? "Önce Portföyüm sayfasından bir portföy ekle." : BaglantiYok, hata: true);
            return;
        }

        var ozet = new PortfoyOzeti(portfoy);
        if (ozet.ToplamDeger == 0)
        {
            kart.Goster("Bu portföyde yorumlanacak, fiyatı bilinen bir varlık yok.", hata: true);
            return;
        }

        kart.Goster("Portföyün yorumlanıyor...", bekleniyor: true);
        try
        {
            PortfoyYorumu yorum = await _yapayZeka.PortfoyuYorumlaAsync(ozet);
            IEnumerable<string> satirlar = yorum.Maddeler.Select(m => $"•  {m}").Prepend(yorum.Ozet)
                .Append($"Yorum {DateTime.Now:HH:mm} itibarıyla yazıldı.");
            _yorum = (portfoy.Id, string.Join(Environment.NewLine + Environment.NewLine, satirlar));
            if (!kart.IsDisposed)
                kart.Goster(_yorum.Metin);
        }
        catch (Exception hata) when (hata is YapayZekaException or InvalidOperationException)
        {
            if (!kart.IsDisposed)
                kart.Goster(hata.Message, hata: true);
        }
    }

    // Cümleden sonra sayfada görünecek yazıyı hazırlar.
    private string CumleSonucMetni(CumleSonucu sonuc, int kaydedilen)
    {
        if (sonuc.Islemler.Count == 0)
            return sonuc.Aciklama.Length > 0 ? sonuc.Aciklama : "Cümlede bir alış veya satış bulunamadı.";

        // Bazı işlemler kaydedilmediyse bu da açıkça yazılır.
        int toplam = sonuc.Islemler.Count;
        string metin = kaydedilen == 0
            ? "İşlem kaydedilmedi."
            : kaydedilen == toplam
                ? $"{kaydedilen} işlem \"{_seciliPortfoy!.Ad}\" portföyüne kaydedildi."
                : $"{toplam} işlemden {kaydedilen} tanesi \"{_seciliPortfoy!.Ad}\" portföyüne kaydedildi, {toplam - kaydedilen} tanesi kaydedilmedi.";
        return sonuc.Aciklama.Length > 0 ? $"{metin} {sonuc.Aciklama}" : metin;
    }

    // Seçilen işlemi aynı pencerede düzenler.
    private void IslemDuzenle(Islem islem)
    {
        if (_seciliPortfoy is null)
            return;

        using var pencere = new IslemPenceresi(_seciliPortfoy, _servis,
            (_, bilgi) => DeneAsync(() => _servis.IslemGuncelleAsync(_seciliPortfoy!, islem.Id, bilgi)), islem);
        pencere.ShowDialog(this);
    }

    // Onay alıp işlemi siler.
    private async Task IslemSilAsync(Islem islem)
    {
        string tur = islem.Tur == IslemTuru.Alis ? "alış" : "satış";
        string soru = $"{islem.Tarih:dd.MM.yyyy} tarihli {Bicim.Miktar(islem.Miktar, islem.Varlik.Birim)} {islem.Varlik.Ad} {tur} işlemi silinsin mi?";
        if (XtraMessageBox.Show(this, soru, "İşlemi Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            await CalistirAsync(() => _servis.IslemSilAsync(_seciliPortfoy!, islem.Id));
    }

    // Hedef dağılım penceresini açar.
    private void HedefBelirle()
    {
        if (_seciliPortfoy is null)
            return;

        using var pencere = new HedefPenceresi(_seciliPortfoy,
            yuzdeler => DeneAsync(() => _servis.HedefleriKaydetAsync(_seciliPortfoy!, yuzdeler)));
        pencere.ShowDialog(this);
    }

    // Kaydedilecek yeri sorar, dosyayı verilen yöntemle kaydeder ve açmayı önerir. Excel ve PDF için kullanılır.
    private void DosyayaKaydet(string baslik, string dosyaTuru, string uzanti, string adEki, Action<string> kaydet)
    {
        // Portföy adında dosya adına yazılamayan karakterler olabilir, örneğin "/".
        string ad = string.Join("_", _seciliPortfoy!.Ad.Split(Path.GetInvalidFileNameChars()));
        using var pencere = new SaveFileDialog
        {
            Title = baslik,
            Filter = $"{dosyaTuru} (*.{uzanti})|*.{uzanti}",
            FileName = $"{ad} {adEki} {DateTime.Today:yyyy-MM-dd}.{uzanti}"
        };
        if (pencere.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            kaydet(pencere.FileName);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            HataGoster("Dosya kaydedilemedi. Aynı dosya başka bir programda açıksa kapatıp yeniden dene.");
            return;
        }

        if (XtraMessageBox.Show(this, "Dosya kaydedildi. Şimdi açılsın mı?", baslik, MessageBoxButtons.YesNo) == DialogResult.Yes)
            DosyayiAc(pencere.FileName);
    }

    // Raporu yazdırır. Bilgisayarda yazıcı yoksa veya yazıcı hata verirse kullanıcıya söyler.
    private void Yazdir(RaporSayfasi sayfa)
    {
        try
        {
            sayfa.Yazdir();
        }
        catch (Exception hata) when (hata is InvalidPrinterException or Win32Exception)
        {
            HataGoster("Yazdırılamadı. Bilgisayarda çalışan bir yazıcı olduğunu kontrol et ya da raporu PDF olarak kaydet.");
        }
    }

    // Dosyayı bilgisayardaki varsayılan programla açar.
    private void DosyayiAc(string dosyaYolu)
    {
        try
        {
            Process.Start(new ProcessStartInfo(dosyaYolu) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            HataGoster("Bu dosyayı açacak bir program bulunamadı. Dosya kaydedildi, başka bir bilgisayarda açabilirsin.");
        }
    }

    // Fiyatları günceller. Kendiliğinden çalışırken hata penceresi açmaz, durumu ekrana yazar.
    private async Task FiyatlariGuncelleAsync(bool kullaniciIstedi)
    {
        await _guncelleme.IsteAsync(kullaniciIstedi);
        if (!IsDisposed)
            SayfayiYenile();
    }

    // Seçili portföyün fiyatlarını günceller ve hangi portföyü güncellediğini döndürür.
    private async Task<int?> SeciliyiGuncelleAsync(bool kullaniciIstedi)
    {
        int? guncellenen = _seciliPortfoy?.Id;
        SayfayiYenile();
        await CalistirAsync(async () =>
        {
            // İlk açılışta portföyler bu işten hemen önce yüklenir, seçim o yüzden burada yeniden okunur.
            guncellenen = _seciliPortfoy?.Id;
            if (_seciliPortfoy is not Portfoy portfoy)
                return;

            // Elde varlık yoksa güncellenecek fiyat da yoktur.
            if (portfoy.EldekiVarliklar().Count == 0)
            {
                _durum = (portfoy.Id, "");
                return;
            }

            List<string> hatalar = await _servis.FiyatlariGuncelleAsync(portfoy);
            _durum = (portfoy.Id, hatalar.Count == 0
                ? $"Son güncelleme: {DateTime.Now:HH:mm}"
                : $"{hatalar.Count} varlık güncellenemedi, son bilinen fiyat gösteriliyor");

            // Beklerken başka portföye geçildiyse bu portföyün hatası gösterilmez.
            if (kullaniciIstedi && hatalar.Count > 0 && _seciliPortfoy?.Id == portfoy.Id)
                HataGoster(string.Join(Environment.NewLine, hatalar));
        }, hatayiGoster: kullaniciIstedi);
        return guncellenen;
    }

    // Bir işi yapar, hata olursa istenirse hata penceresini açar.
    private async Task CalistirAsync(Func<Task> islem, bool hatayiGoster = true)
    {
        string? hata = await DeneAsync(islem);
        if (hata is not null && hatayiGoster)
            HataGoster(hata);
    }

    // Bir işi sırası gelince yapar ve sayfayı yeniler. Sorun varsa hata mesajı, yoksa null döner.
    private async Task<string?> DeneAsync(Func<Task> islem)
    {
        string? mesaj = null;
        await _sira.WaitAsync();
        try
        {
            // Veritabanına daha önce ulaşılamadıysa veriler her işten önce yeniden yüklenir.
            if (!_servis.Yuklendi)
            {
                await _servis.YukleAsync();
                _seciliPortfoy = _servis.Portfoyler.FirstOrDefault(p => p.Id == _seciliPortfoy?.Id) ?? _servis.Portfoyler.FirstOrDefault();
            }

            await islem();
        }
        catch (Exception) when (IsDisposed)
        {
            // Pencere kapanırken yarım kalan işin hatası gösterilmez.
        }
        catch (Exception hata)
        {
            // Veritabanı hatasında kaydın durumu bilinmez, sonraki işte her şey yeniden yüklenir.
            if (VeritabaniHatasi(hata))
                _servis.BellektekileriUnut();
            mesaj = HataMesaji(hata);
        }
        finally
        {
            _sira.Release();
        }

        if (!IsDisposed)
            SayfayiYenile();
        return mesaj;
    }

    // Hatanın veritabanından gelip gelmediğini bulur. Asıl hata başka bir hatanın içinde olabilir.
    private static bool VeritabaniHatasi(Exception? hata) =>
        hata is not null && (hata is SqlException or DbUpdateException || VeritabaniHatasi(hata.InnerException));

    // Hatayı kullanıcının anlayacağı bir cümleye çevirir.
    private static string HataMesaji(Exception hata)
    {
        if (VeritabaniHatasi(hata))
            return "Veritabanına ulaşılamadı. Docker Desktop'ın ve SQL Server'ın çalıştığını kontrol edip yeniden dene.";

        return hata is ArgumentException or InvalidOperationException
            ? hata.Message
            : $"Beklenmeyen bir hata oluştu: {hata.Message}";
    }

    // Hata penceresini açar.
    private void HataGoster(string mesaj) =>
        XtraMessageBox.Show(this, mesaj, "Portföy Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
