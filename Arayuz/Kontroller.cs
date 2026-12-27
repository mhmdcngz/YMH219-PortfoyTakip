using DevExpress.XtraEditors;

namespace PortfoyTakip.Arayuz;

// Sayfalarda tekrar kullanılan yazı ve düğmeleri aynı görünümde hazırlar.
public static class Kontroller
{
    // Yazı oluşturur. Arka planı bulunduğu kartın rengini gösterir.
    public static Label Yazi(string metin, float boyut, Color renk, bool kalin = false) => new()
    {
        Text = metin,
        Font = new Font(kalin ? "Segoe UI Semibold" : "Segoe UI", boyut),
        ForeColor = renk,
        BackColor = Color.Transparent,
        AutoEllipsis = true,
        UseMnemonic = false,
        TextAlign = ContentAlignment.MiddleLeft
    };

    // Düğme oluşturur. Sayfadaki en önemli düğme mavi olur.
    public static SimpleButton Dugme(string metin, int genislik, bool onemli = false)
    {
        var dugme = new SimpleButton
        {
            Text = metin,
            Size = new Size(genislik, 38),
            Margin = new Padding(0, 0, 8, 0)
        };
        dugme.Appearance.BackColor = onemli ? Tema.Vurgu : Tema.Secili.Kart;
        dugme.Appearance.ForeColor = onemli ? Color.White : Tema.Secili.Yazi;
        dugme.Appearance.BorderColor = onemli ? Tema.Vurgu : Tema.Secili.Cizgi;
        dugme.Appearance.Options.UseBackColor = true;
        dugme.Appearance.Options.UseForeColor = true;
        dugme.Appearance.Options.UseBorderColor = true;

        // Beyaz düğme kapalıyken de açık gibi görünmesin diye bizim renkler bırakılır, DevExpress'in soluk görünümü kullanılır.
        if (!onemli)
        {
            dugme.EnabledChanged += (_, _) =>
            {
                dugme.Appearance.Options.UseBackColor = dugme.Enabled;
                dugme.Appearance.Options.UseForeColor = dugme.Enabled;
                dugme.Appearance.Options.UseBorderColor = dugme.Enabled;
            };
        }
        return dugme;
    }

    // Tabloyu başlığı ve sağ üstteki bilgi yazısıyla bir karta yerleştirir.
    public static Kart TabloKarti(string baslikMetni, Label bilgi, Control tablo)
    {
        Label baslik = Yazi(baslikMetni, 13, Tema.Secili.Yazi, kalin: true);
        baslik.Dock = DockStyle.Left;
        baslik.Width = 200;
        bilgi.Dock = DockStyle.Right;
        bilgi.Width = 220;
        bilgi.TextAlign = ContentAlignment.MiddleRight;

        var ust = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.Transparent };
        ust.Controls.Add(baslik);
        ust.Controls.Add(bilgi);

        // Ortayı dolduran tablo önce eklenir.
        var kart = new Kart { Padding = new Padding(12, 10, 12, 12) };
        kart.Controls.Add(tablo);
        kart.Controls.Add(ust);
        return kart;
    }
}
