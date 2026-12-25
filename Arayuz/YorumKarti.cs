using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace PortfoyTakip.Arayuz;

// Yapay zekanın portföy yorumunu gösteren kart.
public class YorumKarti : Kart
{
    // Yorumu isteyen düğme.
    private readonly SimpleButton _yorumla = Kontroller.Dugme("Portföyümü Yorumla", 170, onemli: true);

    // Yorumun yazıldığı alan. Uzun yorumda kaydırılabilir.
    private readonly MemoEdit _metin = new() { Dock = DockStyle.Fill, TabStop = false };

    // Yorum istendiğinde haber verir.
    public event Action? YorumIstendi;

    // Kartı başlığı, düğmesi ve boş yorum alanıyla oluşturur.
    public YorumKarti()
    {
        Padding = new Padding(20, 14, 20, 16);
        _metin.Properties.ReadOnly = true;
        _metin.Properties.BorderStyle = BorderStyles.NoBorder;
        _metin.Properties.ScrollBars = ScrollBars.Vertical;
        _metin.Properties.Appearance.BackColor = Tema.Secili.Kart;
        _metin.Properties.Appearance.ForeColor = Tema.Secili.Yazi;
        _metin.Properties.Appearance.Font = new Font("Segoe UI", 11.5f);
        _metin.Properties.Appearance.Options.UseBackColor = true;
        _metin.Properties.Appearance.Options.UseForeColor = true;
        _metin.Properties.Appearance.Options.UseFont = true;

        Label uyari = Kontroller.Yazi("Yatırım tavsiyesi değildir. Yapay zeka hata yapabilir.", 10, Tema.Secili.SolukYazi);
        uyari.Dock = DockStyle.Bottom;
        uyari.Height = 26;

        // Ortayı dolduran yorum önce eklenir.
        Controls.Add(_metin);
        Controls.Add(uyari);
        Controls.Add(UstOlustur());
        _yorumla.Click += (_, _) => YorumIstendi?.Invoke();
    }

    // Yorumu veya durum yazısını gösterir. Cevap beklenirken düğme kapalıdır.
    public void Goster(string metin, bool bekleniyor = false, bool hata = false)
    {
        _yorumla.Enabled = !bekleniyor;
        _yorumla.Text = bekleniyor ? "Bekleniyor..." : "Portföyümü Yorumla";
        _metin.Properties.Appearance.ForeColor = hata ? Tema.Secili.Zarar : Tema.Secili.Yazi;
        _metin.Text = metin;
    }

    // Başlık ve açıklama solda, düğme sağdadır.
    private TableLayoutPanel UstOlustur()
    {
        var ust = new TableLayoutPanel { Dock = DockStyle.Top, Height = 66, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        ust.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        Label baslik = Kontroller.Yazi("Portföy yorumu", 14, Tema.Secili.Yazi, kalin: true);
        Label aciklama = Kontroller.Yazi("Varlıkların adı, değeri, kâr/zararı ve hedeflerin Google Gemini'ye gönderilir. Rakamları program hesaplar.",
            10.5f, Tema.Secili.SolukYazi);
        baslik.Dock = aciklama.Dock = DockStyle.Fill;
        baslik.Margin = aciklama.Margin = Padding.Empty;
        _yorumla.Margin = new Padding(8, 4, 0, 0);

        ust.Controls.Add(baslik, 0, 0);
        ust.Controls.Add(aciklama, 0, 1);
        ust.Controls.Add(_yorumla, 1, 0);
        ust.SetRowSpan(_yorumla, 2);
        return ust;
    }
}
