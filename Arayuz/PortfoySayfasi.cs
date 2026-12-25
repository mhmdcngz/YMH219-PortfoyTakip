using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.Arayuz;

// Ana sayfa: portföy seçimi, toplamlar, varlık tablosu ve dağılım grafiği.
// Yalnızca gösterir; kaydetme ve güncelleme işlerini ana pencere yapar.
public class PortfoySayfasi : UserControl
{
    // Portföy seçme kutusu.
    private readonly ComboBoxEdit _portfoySecimi = new();

    // Üstteki düğmeler.
    private readonly SimpleButton _yeni = Kontroller.Dugme("Yeni Portföy", 116);
    private readonly SimpleButton _sil = Kontroller.Dugme("Portföyü Sil", 116);
    private readonly SimpleButton _guncelle = Kontroller.Dugme("Fiyatları Güncelle", 152);
    private readonly SimpleButton _islemEkle = Kontroller.Dugme("+  İşlem Ekle", 124, onemli: true);

    // Fiyatların son güncellenme durumu.
    private readonly Label _durum = Kontroller.Yazi("", 10, Tema.Secili.SolukYazi);

    // Toplamları gösteren kartlar.
    private readonly OzetKarti _toplamKarti = new("Toplam değer", oneCikan: true);
    private readonly OzetKarti _eldekilerKarti = new("Eldekilerin kâr/zararı");
    private readonly OzetKarti _gerceklesenKarti = new("Gerçekleşen kâr/zarar");

    // Tablonun sağ üstündeki varlık sayısı.
    private readonly Label _varlikSayisi = Kontroller.Yazi("", 10.5f, Tema.Secili.SolukYazi);

    // Varlık tablosu ve dağılım grafiği.
    private readonly VarlikTablosu _tablo = new();
    private readonly DagilimKarti _dagilim = new();

    // Liste doldurulurken seçim olayının çalışmasını engeller.
    private bool _dolduruluyor;

    // Kullanıcının istekleri ana pencereye bu olaylarla iletilir.
    public event Action<Portfoy>? PortfoySecildi;
    public event Action? YeniPortfoyIstendi;
    public event Action? PortfoySilIstendi;
    public event Action? GuncellemeIstendi;

    // Sayfayı oluşturur ve düğmeleri olaylara bağlar.
    public PortfoySayfasi()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1100, 700);
        BackColor = Tema.Secili.Zemin;
        Padding = new Padding(16, 12, 8, 8);
        Controls.Add(IcerikOlustur());

        _yeni.Click += (_, _) => YeniPortfoyIstendi?.Invoke();
        _sil.Click += (_, _) => PortfoySilIstendi?.Invoke();
        _guncelle.Click += (_, _) => GuncellemeIstendi?.Invoke();
        _portfoySecimi.SelectedIndexChanged += (_, _) =>
        {
            if (!_dolduruluyor && _portfoySecimi.SelectedItem is PortfoySecenegi secenek)
                PortfoySecildi?.Invoke(secenek.Portfoy);
        };

        // İşlem penceresi yapılınca açılacak.
        _islemEkle.Enabled = false;
    }

    // Seçim kutusunda portföyün adını gösterir.
    private record PortfoySecenegi(Portfoy Portfoy)
    {
        // Kutuda görünen yazı.
        public override string ToString() => Portfoy.Ad;
    }

    // Portföyleri ve seçili portföyün bilgilerini ekrana yazar.
    public void Goster(IReadOnlyList<Portfoy> portfoyler, Portfoy? secili, string bosYazi)
    {
        _dolduruluyor = true;
        _portfoySecimi.Properties.Items.Clear();
        _portfoySecimi.Properties.Items.AddRange(portfoyler.Select(p => new PortfoySecenegi(p)).ToArray());
        _portfoySecimi.EditValue = secili is null ? null : new PortfoySecenegi(secili);
        _portfoySecimi.Enabled = portfoyler.Count > 0;
        _dolduruluyor = false;
        _sil.Enabled = secili is not null;

        // Portföy yoksa toplamlar sıfır görünür.
        PortfoyOzeti? ozet = secili is null ? null : new PortfoyOzeti(secili);
        ToplamlariGoster(ozet);

        IReadOnlyList<Pozisyon> eldekiler = ozet?.Eldekiler ?? [];
        _varlikSayisi.Text = eldekiler.Count == 0 ? "" : $"{eldekiler.Count} varlık · Tutarlar TL";
        _tablo.Goster(eldekiler, bosYazi);
        _dagilim.Goster(ozet?.Dagilim ?? []);
    }

    // Güncelleme sürerken düğmeyi kapatır ve durumu yazar.
    public void DurumGoster(string durum, bool guncelleniyor)
    {
        _durum.Text = durum;
        _guncelle.Enabled = !guncelleniyor;
        _guncelle.Text = guncelleniyor ? "Güncelleniyor..." : "Fiyatları Güncelle";
    }

    // Üç kartı doldurur.
    private void ToplamlariGoster(PortfoyOzeti? ozet)
    {
        decimal deger = ozet?.ToplamDeger ?? 0;
        decimal kar = ozet?.EldekilerinKari ?? 0;
        decimal gerceklesen = ozet?.GerceklesenKar ?? 0;

        string maliyet = $"Maliyet {Bicim.Tutar(ozet?.ToplamMaliyet ?? 0)}";
        if (ozet is { FiyatsizSayisi: > 0 })
            maliyet += $" · {ozet.FiyatsizSayisi} varlığın fiyatı yok";

        _toplamKarti.Goster(Bicim.Tutar(deger), maliyet);
        _eldekilerKarti.Goster($"{Bicim.Isaretli(kar)} TL",
            ozet?.KarYuzdesi is decimal yuzde ? $"Maliyete göre {Bicim.Yuzde(yuzde)}" : "Elde varlık yok", KarRengi(kar));
        _gerceklesenKarti.Goster($"{Bicim.Isaretli(gerceklesen)} TL", "Yapılan satışlardan", KarRengi(gerceklesen));
    }

    // Sıfır normal renkte, kâr yeşil, zarar kırmızı yazılır.
    private static Color KarRengi(decimal tutar) => tutar == 0 ? Tema.Secili.Yazi : Tema.Secili.KarRengi(tutar);

    // Sayfanın yerleşimi: üstte düğmeler, ortada kartlar, altta tablo ve grafik.
    private TableLayoutPanel IcerikOlustur()
    {
        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3 };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 134));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Control ustSatir = UstSatirOlustur();
        icerik.Controls.Add(ustSatir, 0, 0);
        icerik.SetColumnSpan(ustSatir, 3);

        // Kartların arasında boşluk bırakılır.
        var bosluk = new Padding(0, 0, 12, 12);
        _toplamKarti.Margin = _eldekilerKarti.Margin = _gerceklesenKarti.Margin = _dagilim.Margin = bosluk;
        icerik.Controls.Add(_toplamKarti, 0, 1);
        icerik.Controls.Add(_eldekilerKarti, 1, 1);
        icerik.Controls.Add(_gerceklesenKarti, 2, 1);

        Kart tabloKarti = TabloKartiOlustur();
        tabloKarti.Margin = bosluk;
        icerik.Controls.Add(tabloKarti, 0, 2);
        icerik.SetColumnSpan(tabloKarti, 2);
        icerik.Controls.Add(_dagilim, 2, 2);
        return icerik;
    }

    // Portföy seçimi solda, güncelleme ve işlem düğmeleri sağdadır.
    private TableLayoutPanel UstSatirOlustur()
    {
        _portfoySecimi.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _portfoySecimi.Properties.AutoHeight = false;
        _portfoySecimi.Properties.NullText = "Portföy yok";
        _portfoySecimi.Properties.Appearance.BackColor = Tema.Secili.Kart;
        _portfoySecimi.Properties.Appearance.ForeColor = Tema.Secili.Yazi;
        _portfoySecimi.Properties.Appearance.Options.UseBackColor = true;
        _portfoySecimi.Properties.Appearance.Options.UseForeColor = true;
        _portfoySecimi.Size = new Size(190, 38);
        _portfoySecimi.Margin = new Padding(0, 0, 8, 0);

        var satir = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 6, RowCount = 1 };
        for (int i = 0; i < 6; i++)
            satir.ColumnStyles.Add(i == 3 ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));

        _durum.Dock = DockStyle.Fill;
        _durum.Height = 38;
        _durum.TextAlign = ContentAlignment.MiddleRight;
        _durum.Margin = new Padding(0, 0, 10, 14);
        _islemEkle.Margin = new Padding(0, 0, 12, 0);

        satir.Controls.Add(_portfoySecimi, 0, 0);
        satir.Controls.Add(_yeni, 1, 0);
        satir.Controls.Add(_sil, 2, 0);
        satir.Controls.Add(_durum, 3, 0);
        satir.Controls.Add(_guncelle, 4, 0);
        satir.Controls.Add(_islemEkle, 5, 0);
        return satir;
    }

    // Tabloyu başlığı ve varlık sayısıyla bir karta yerleştirir.
    private Kart TabloKartiOlustur()
    {
        Label baslik = Kontroller.Yazi("Varlıklarım", 13, Tema.Secili.Yazi, kalin: true);
        baslik.Dock = DockStyle.Left;
        baslik.Width = 200;
        _varlikSayisi.Dock = DockStyle.Right;
        _varlikSayisi.Width = 220;
        _varlikSayisi.TextAlign = ContentAlignment.MiddleRight;

        var ust = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.Transparent };
        ust.Controls.Add(baslik);
        ust.Controls.Add(_varlikSayisi);

        var kart = new Kart { Padding = new Padding(12, 10, 12, 12) };
        kart.Controls.Add(_tablo);
        kart.Controls.Add(ust);
        return kart;
    }
}
