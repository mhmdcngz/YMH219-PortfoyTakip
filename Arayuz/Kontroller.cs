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
        return dugme;
    }
}
