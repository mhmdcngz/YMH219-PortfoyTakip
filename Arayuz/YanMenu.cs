using System.Drawing.Drawing2D;
using System.IO;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

namespace PortfoyTakip.Arayuz;

// Soldaki menü: sayfalar ve tema düğmesi. DevExpress'in AccordionControl menüsü kullanılır.
public class YanMenu : UserControl
{
    // Menüdeki sayfaların adları.
    public const string Portfoyum = "Portföyüm", Islemler = "İşlemler", YapayZeka = "Yapay Zeka", Rapor = "Rapor";

    // Bir menü satırının yüksekliği.
    private const int SatirYuksekligi = 48;

    // Menü yazılarının ve simgelerinin rengi.
    private static readonly Color YaziRengi = Color.FromArgb(200, 209, 226);

    // Bir sayfa seçildiğinde adıyla birlikte haber verir.
    public event Action<string>? SayfaSecildi;

    // Tema düğmesine basıldığında haber verir.
    public event Action? TemaDegistirildi;

    // Menüyü, açık olan sayfayı işaretleyerek oluşturur.
    public YanMenu(string seciliSayfa)
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(204, 600);
        BackColor = Tema.Secili.Menu;
        Padding = new Padding(12, 0, 0, 14);

        // Simgeler Windows'un kendi simge yazı tipinden gelir.
        AccordionControl sayfalar = MenuOlustur(DockStyle.Fill);
        SayfaEkle(sayfalar, Portfoyum, "\uE80F", seciliSayfa);
        SayfaEkle(sayfalar, Islemler, "\uE8FD", seciliSayfa);
        SayfaEkle(sayfalar, YapayZeka, "\uE99A", seciliSayfa);
        SayfaEkle(sayfalar, Rapor, "\uE8A5", seciliSayfa);
        Controls.Add(sayfalar);

        Controls.Add(BaslikOlustur());

        // Satır, basınca geçilecek temanın adını gösterir. Altta durması için ayrı bir menüdedir.
        AccordionControl altMenu = MenuOlustur(DockStyle.Bottom);
        altMenu.Height = SatirYuksekligi + 8;
        AccordionControlElement tema = Tema.Secili.Koyu
            ? SatirEkle(altMenu, "Açık tema", "\uE706", YaziRengi)
            : SatirEkle(altMenu, "Koyu tema", "\uE708", YaziRengi);
        tema.Click += (_, _) => TemaDegistirildi?.Invoke();
        Controls.Add(altMenu);
    }

    // Menünün üstündeki logoyu ve uygulama adını hazırlar.
    private static Panel BaslikOlustur()
    {
        Label ad = Kontroller.Yazi("Portföy Takip", 14, Color.White, kalin: true);
        ad.Dock = DockStyle.Fill;
        ad.Padding = new Padding(4, 0, 0, 0);

        // Logo programın içine gömülüdür. SVG olduğu için her ekran ölçeğinde net görünür.
        using Stream dosya = typeof(YanMenu).Assembly.GetManifestResourceStream("logo.svg")!;
        var logo = new SvgImageBox
        {
            SvgImage = SvgImage.FromStream(dosya),
            SizeMode = SvgImageSizeMode.Zoom,
            BackColor = Color.Transparent,
            Dock = DockStyle.Left,
            Width = 36
        };

        // Ortayı dolduran yazı önce eklenir.
        var baslik = new Panel { Dock = DockStyle.Top, Height = 84, Padding = new Padding(2, 24, 0, 24), BackColor = Color.Transparent };
        baslik.Controls.Add(ad);
        baslik.Controls.Add(logo);
        return baslik;
    }

    // Koyu zeminli boş bir menü hazırlar.
    private static AccordionControl MenuOlustur(DockStyle yer)
    {
        var menu = new AccordionControl
        {
            Dock = yer,
            AllowItemSelection = true,
            ScrollBarMode = ScrollBarMode.Hidden
        };

        // Menü açık temada da koyudur, bu yüzden renkleri temadan alınmaz.
        menu.Appearance.AccordionControl.BackColor = Tema.Secili.Menu;
        menu.Appearance.AccordionControl.Options.UseBackColor = true;

        menu.Appearance.Item.Normal.Font = new Font("Segoe UI", 11);
        menu.Appearance.Item.Normal.ForeColor = YaziRengi;
        menu.Appearance.Item.Hovered.Font = new Font("Segoe UI", 11);
        menu.Appearance.Item.Hovered.ForeColor = Color.White;
        menu.Appearance.Item.Hovered.BackColor = Color.FromArgb(30, 42, 70);
        menu.Appearance.Item.Pressed.Font = new Font("Segoe UI Semibold", 11);
        menu.Appearance.Item.Pressed.ForeColor = Color.White;
        menu.Appearance.Item.Pressed.BackColor = Color.FromArgb(48, 68, 120);
        menu.CustomDrawElement += SatirZeminiCiz;
        return menu;
    }

    // Seçili veya fareyle üzerine gelinen satırın zeminini yuvarlak köşeli çizer. Simge ve yazıyı DevExpress çizer.
    private static void SatirZeminiCiz(object sender, CustomDrawElementEventArgs e)
    {
        var menu = (AccordionControl)sender;
        bool secili = menu.SelectedElement == e.Element;
        using (var zemin = new SolidBrush(Tema.Secili.Menu))
            e.Graphics.FillRectangle(zemin, e.ObjectInfo.HeaderBounds);

        if (secili || e.ObjectInfo.State != DevExpress.Utils.Drawing.ObjectState.Normal)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle alan = Rectangle.Inflate(e.ObjectInfo.HeaderBounds, -1, -menu.LogicalToDeviceUnits(2));
            using GraphicsPath yol = Kart.YuvarlakKutu(alan, menu.LogicalToDeviceUnits(10));
            using var dolgu = new SolidBrush(secili ? Color.FromArgb(48, 68, 120) : Color.FromArgb(30, 42, 70));
            e.Graphics.FillPath(dolgu, yol);
        }

        e.DrawImage();
        e.DrawText();
        e.Handled = true;
    }

    // Menüye bir sayfa ekler, açık olan sayfayı seçili gösterir.
    private void SayfaEkle(AccordionControl menu, string ad, string simge, string seciliSayfa)
    {
        bool secili = ad == seciliSayfa;
        AccordionControlElement satir = SatirEkle(menu, ad, simge, secili ? Color.White : YaziRengi);
        if (secili)
            menu.SelectedElement = satir;
        satir.Click += (_, _) => SayfaSecildi?.Invoke(ad);
    }

    // Menüye simgeli bir satır ekler.
    private AccordionControlElement SatirEkle(AccordionControl menu, string ad, string simge, Color renk)
    {
        var satir = new AccordionControlElement(ElementStyle.Item) { Text = ad, Height = SatirYuksekligi };
        satir.ImageOptions.Image = SimgeCiz(simge, renk);
        menu.Elements.Add(satir);
        return satir;
    }

    // Simge yazı tipindeki karakteri, menünün istediği gibi resme çevirir.
    private Bitmap SimgeCiz(string simge, Color renk)
    {
        // Resmin sağındaki boşluk simgeyi yazıdan ayırır.
        int kenar = LogicalToDeviceUnits(20);
        var resim = new Bitmap(kenar + LogicalToDeviceUnits(6), kenar);
        using Graphics cizim = Graphics.FromImage(resim);
        using var font = new Font("Segoe MDL2 Assets", kenar * 0.8f, GraphicsUnit.Pixel);
        using var firca = new SolidBrush(renk);
        using var ortala = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        cizim.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        cizim.DrawString(simge, font, firca, new RectangleF(0, 0, kenar, kenar), ortala);
        return resim;
    }
}
