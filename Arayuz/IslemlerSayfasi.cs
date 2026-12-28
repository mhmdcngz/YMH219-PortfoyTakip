using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.Arayuz;

// Seçili portföyün işlemlerinin listelendiği, düzenlendiği ve silindiği sayfa.
public class IslemlerSayfasi : UserControl
{
    // Üstteki düğmeler.
    private readonly SimpleButton _ekle = Kontroller.Dugme("+  İşlem Ekle", 124, onemli: true);
    private readonly SimpleButton _excel = Kontroller.Dugme("Excel'e Aktar", 124);
    private readonly SimpleButton _duzenle = Kontroller.Dugme("Düzenle", 100);
    private readonly SimpleButton _sil = Kontroller.Dugme("İşlemi Sil", 104);

    // Portföyün adı ve işlem sayısı.
    private readonly Label _baslik = Kontroller.Yazi("", 15, Tema.Secili.Yazi, kalin: true);
    private readonly Label _islemSayisi = Kontroller.Yazi("", 10.5f, Tema.Secili.SolukYazi);

    // Tablonun üstündeki arama kutusu ve gruplama listesi.
    private readonly SearchControl _ara = new();
    private readonly ComboBoxEdit _grupla = new();

    // İşlem tablosu.
    private readonly IslemTablosu _tablo = new();

    // Kullanıcının istekleri ana pencereye bu olaylarla iletilir.
    public event Action? IslemEkleIstendi;
    public event Action<Islem>? DuzenlemeIstendi;
    public event Action<Islem>? SilmeIstendi;
    public event Action? ExcelIstendi;

    // Sayfayı oluşturur ve düğmeleri olaylara bağlar.
    public IslemlerSayfasi()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1100, 700);
        BackColor = Tema.Secili.Zemin;
        Padding = new Padding(16, 12, 20, 20);

        Kart kart = Kontroller.TabloKarti("İşlemler", _islemSayisi, _tablo);
        kart.Controls.Add(AramaSatiriOlustur());
        kart.Controls[^2].SendToBack();
        Controls.Add(kart);
        Controls.Add(UstSatirOlustur());

        _ekle.Click += (_, _) => IslemEkleIstendi?.Invoke();
        _excel.Click += (_, _) => ExcelIstendi?.Invoke();
        _duzenle.Click += (_, _) => SeciliIslemle(DuzenlemeIstendi);
        _sil.Click += (_, _) => SeciliIslemle(SilmeIstendi);
        _tablo.IslemAcildi += () => SeciliIslemle(DuzenlemeIstendi);
        _tablo.SecimDegisti += DugmeleriAyarla;
    }

    // Portföyün işlemlerini en yenisi üstte olacak şekilde gösterir.
    public void Goster(Portfoy? portfoy, string bosYazi)
    {
        List<Islem> islemler = portfoy is null ? []
            : portfoy.Islemler.OrderByDescending(i => i.Tarih).ThenByDescending(i => i.Id).ToList();

        _baslik.Text = portfoy?.Ad ?? "Portföy yok";
        _islemSayisi.Text = islemler.Count == 0 ? "" : $"{islemler.Count} işlem · Tutarlar TL";
        _tablo.Goster(islemler, bosYazi);
        _ekle.Enabled = portfoy is not null;
        _excel.Enabled = islemler.Count > 0;
        DugmeleriAyarla();
    }

    // Tablodaki işlemleri verilen dosyaya kaydeder.
    public void ExceleAktar(string dosyaYolu) => _tablo.ExceleAktar(dosyaYolu);

    // Seçili işlem yoksa düzenleme ve silme kapalıdır.
    private void DugmeleriAyarla() => _duzenle.Enabled = _sil.Enabled = _tablo.SeciliIslem() is not null;

    // Verilen isteği tabloda seçili olan işlemle iletir.
    private void SeciliIslemle(Action<Islem>? istek)
    {
        if (_tablo.SeciliIslem() is Islem islem)
            istek?.Invoke(islem);
    }

    // Arama kutusu solda, gruplama listesi sağdadır.
    private Panel AramaSatiriOlustur()
    {
        // Yazdıkça işlemler süzülür.
        _ara.EditValueChanged += (_, _) => _tablo.Ara(_ara.Text);
        _ara.Properties.NullValuePrompt = "Varlık, sembol veya tür ara";
        _ara.Properties.AutoHeight = false;
        _ara.Dock = DockStyle.Left;
        _ara.Width = 320;

        _grupla.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _grupla.Properties.AutoHeight = false;
        _grupla.Properties.Items.AddRange(IslemTablosu.GruplamaAdlari.ToArray());
        _grupla.SelectedIndex = 0;
        _grupla.SelectedIndexChanged += (_, _) => _tablo.Grupla(_grupla.Text);
        _grupla.Dock = DockStyle.Right;
        _grupla.Width = 200;

        var satir = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(4, 2, 4, 6), BackColor = Color.Transparent };
        satir.Controls.Add(_ara);
        satir.Controls.Add(_grupla);
        return satir;
    }

    // Portföy adı solda, düğmeler sağdadır.
    private TableLayoutPanel UstSatirOlustur()
    {
        var satir = new TableLayoutPanel { Dock = DockStyle.Top, Height = 56, ColumnCount = 5, RowCount = 1 };
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++)
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _baslik.Dock = DockStyle.Fill;
        _baslik.Margin = new Padding(0, 0, 0, 14);
        _ekle.Margin = Padding.Empty;
        satir.Controls.Add(_baslik, 0, 0);
        satir.Controls.Add(_excel, 1, 0);
        satir.Controls.Add(_duzenle, 2, 0);
        satir.Controls.Add(_sil, 3, 0);
        satir.Controls.Add(_ekle, 4, 0);
        return satir;
    }
}
