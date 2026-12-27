using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraPrinting.Preview;
using PortfoyTakip.Portfoyler;
using PortfoyTakip.Raporlar;

namespace PortfoyTakip.Arayuz;

// Raporun önizlendiği, PDF olarak kaydedildiği ve yazdırıldığı sayfa.
public class RaporSayfasi : UserControl
{
    // İşlem listesinin tarih aralığı.
    private readonly DateEdit _baslangic = new();
    private readonly DateEdit _bitis = new();

    // Üstteki düğmeler.
    private readonly SimpleButton _yenile = Kontroller.Dugme("Yenile", 90);
    private readonly SimpleButton _yazdir = Kontroller.Dugme("Yazdır", 90);
    private readonly SimpleButton _pdf = Kontroller.Dugme("PDF Kaydet", 120, onemli: true);

    // Tarih hatası veya portföy yokluğu burada yazar.
    private readonly Label _uyari = Kontroller.Yazi("", 10.5f, Tema.Secili.Zarar);

    // DevExpress'in rapor önizleme kontrolü.
    private readonly DocumentViewer _onizleme = new() { Dock = DockStyle.Fill, ShowPageMargins = false };

    // Raporu hazırlanan portföy ve ekranda duran rapor.
    private Portfoy? _portfoy;
    private PortfoyRaporu? _rapor;

    // Ekrandaki raporun hazırlandığı başlangıç ve bitiş tarihi.
    private (DateTime, DateTime) _raporTarihleri;

    // Kullanıcının istekleri ana pencereye bu olaylarla iletilir.
    public event Action? PdfIstendi;
    public event Action? YazdirIstendi;

    // Sayfayı oluşturur ve düğmeleri olaylara bağlar.
    public RaporSayfasi()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1100, 700);
        BackColor = Tema.Secili.Zemin;
        Padding = new Padding(16, 12, 20, 20);

        Controls.Add(_onizleme);
        Controls.Add(UstSatirOlustur());

        _yenile.Click += (_, _) => RaporuHazirla();
        _pdf.Click += (_, _) => PdfIstendi?.Invoke();
        _yazdir.Click += (_, _) => YazdirIstendi?.Invoke();

        // Rapor her tuşta değil, tarih girişi bitince yenilenir: kutudan çıkınca, takvimden seçince veya Enter'a basınca.
        foreach (DateEdit tarih in new[] { _baslangic, _bitis })
        {
            tarih.Validated += (_, _) => TarihleriUygula();
            tarih.Closed += (_, _) => TarihleriUygula();
            tarih.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter && tarih.DoValidate())
                    TarihleriUygula();
            };
        }
    }

    // Portföyü değiştirir. Aynı portföyde dakikalık fiyat güncellemesi okunan raporu değiştirmez.
    public void Goster(Portfoy? portfoy, string bosYazi)
    {
        if (portfoy is not null && portfoy == _portfoy)
            return;

        _portfoy = null;
        _uyari.Text = portfoy is null ? bosYazi : "";
        if (portfoy is not null)
        {
            // Başlangıçta ilk işlemden bugüne kadar bütün işlemler görünür.
            _baslangic.DateTime = portfoy.Islemler.Count == 0 ? DateTime.Today : portfoy.Islemler.Min(i => i.Tarih).Date;
            _bitis.DateTime = DateTime.Today;
        }

        _portfoy = portfoy;
        RaporuHazirla();
    }

    // Ekrandaki raporu PDF dosyası olarak kaydeder.
    public void PdfKaydet(string dosyaYolu) => _rapor?.ExportToPdf(dosyaYolu);

    // Windows'un yazdırma penceresini açar ve seçilen ayarlarla yazdırır.
    // DevExpress'in kendi penceresi İngilizce olduğu için kullanılmaz.
    public void Yazdir()
    {
        if (_rapor is null)
            return;

        using var pencere = new PrintDialog { UseEXDialog = true, AllowSomePages = true };
        pencere.PrinterSettings.MinimumPage = pencere.PrinterSettings.FromPage = 1;
        pencere.PrinterSettings.MaximumPage = pencere.PrinterSettings.ToPage = _rapor.Pages.Count;
        if (pencere.ShowDialog(this) == DialogResult.OK)
            _rapor.Yazdir(pencere.PrinterSettings);
    }

    // Tarihler değiştiyse raporu yeniler. Kutu kendi işini bitirsin diye hemen sonrasına bırakılır.
    private void TarihleriUygula()
    {
        if (!IsHandleCreated)
            return;

        BeginInvoke(() =>
        {
            if (!IsDisposed && (_baslangic.DateTime, _bitis.DateTime) != _raporTarihleri)
                RaporuHazirla();
        });
    }

    // Seçili tarihlerle raporu baştan oluşturur ve önizlemede gösterir.
    private void RaporuHazirla()
    {
        bool tarihlerDogru = _baslangic.DateTime.Date <= _bitis.DateTime.Date;
        bool hazir = _portfoy is not null && tarihlerDogru;
        _baslangic.Enabled = _bitis.Enabled = _portfoy is not null;
        _yenile.Enabled = _portfoy is not null;
        _pdf.Enabled = _yazdir.Enabled = hazir;
        _raporTarihleri = (_baslangic.DateTime, _bitis.DateTime);
        if (_portfoy is not null)
            _uyari.Text = tarihlerDogru ? "" : "Başlangıç tarihi bitişten sonra olamaz.";

        // Önizleme yeni raporu alınca imleci de kendine alır, bu yüzden imlecin yeri saklanır.
        Control? odak = ActiveControl;

        // Önizleme önce eski rapordan ayrılır, sonra eski rapor silinir.
        PortfoyRaporu? eski = _rapor;
        _rapor = hazir ? new PortfoyRaporu(_portfoy!, _baslangic.DateTime, _bitis.DateTime) : null;
        _rapor?.CreateDocument();
        _onizleme.DocumentSource = _rapor;
        eski?.Dispose();
        if (odak is { Enabled: true })
            ActiveControl = odak;
    }

    // Tarihler solda, düğmeler sağdadır.
    private TableLayoutPanel UstSatirOlustur()
    {
        var satir = new TableLayoutPanel { Dock = DockStyle.Top, Height = 56, ColumnCount = 8, RowCount = 1 };
        for (int i = 0; i < 8; i++)
            satir.ColumnStyles.Add(i == 4 ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));

        foreach (DateEdit tarih in new[] { _baslangic, _bitis })
        {
            tarih.Properties.AutoHeight = false;
            tarih.Properties.MaxValue = DateTime.Today;
            tarih.Properties.AllowNullInput = DefaultBoolean.False;
            tarih.Size = new Size(136, 38);
            tarih.Margin = new Padding(0, 0, 10, 0);
        }

        _uyari.Dock = DockStyle.Fill;
        _uyari.Margin = new Padding(0, 0, 8, 18);
        _pdf.Margin = Padding.Empty;

        satir.Controls.Add(EtiketOlustur("İşlemler:", 70), 0, 0);
        satir.Controls.Add(_baslangic, 1, 0);
        satir.Controls.Add(EtiketOlustur("-", 16), 2, 0);
        satir.Controls.Add(_bitis, 3, 0);
        satir.Controls.Add(_uyari, 4, 0);
        satir.Controls.Add(_yenile, 5, 0);
        satir.Controls.Add(_yazdir, 6, 0);
        satir.Controls.Add(_pdf, 7, 0);
        return satir;
    }

    // Tarih kutularının yanındaki yazı.
    private static Label EtiketOlustur(string metin, int genislik)
    {
        Label etiket = Kontroller.Yazi(metin, 10.5f, Tema.Secili.SolukYazi);
        etiket.Size = new Size(genislik, 38);
        etiket.Margin = Padding.Empty;
        return etiket;
    }

    // Sayfa kapanınca raporu da bırakır.
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _rapor?.Dispose();
    }
}
