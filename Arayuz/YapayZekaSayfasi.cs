using DevExpress.XtraEditors;

namespace PortfoyTakip.Arayuz;

// Yazıyla işlem eklenen ve portföyün yorumlandığı sayfa. İstekleri ana pencereye iletir, sonuçları gösterir.
public class YapayZekaSayfasi : UserControl
{
    // Kullanıcıya yol gösteren örnek cümleler.
    private static readonly string[] Ornekler =
    [
        "Dün 10 tane THY aldım, 338 liradan",
        "Elimdeki doların hepsini sattım",
        "5.000 liralık gram altın aldım"
    ];

    // Cümlenin yazıldığı kutu.
    private readonly MemoEdit _cumle = new() { Dock = DockStyle.Fill };

    // Cümleyi gönderen düğme.
    private readonly SimpleButton _hazirla = Kontroller.Dugme("İşlemi Hazırla", 150, onemli: true);

    // Sonuç ve hata yazısı.
    private readonly Label _sonuc = Kontroller.Yazi("", 11, Tema.Secili.Yazi);

    // Cümle gönderilmek istendiğinde haber verir.
    public event Action<string>? CumleGonderildi;

    // Portföy yorumunu gösteren kart.
    public YorumKarti Yorum { get; } = new();

    // Sayfayı oluşturur ve düğmeyi olaya bağlar.
    public YapayZekaSayfasi()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1100, 700);
        BackColor = Tema.Secili.Zemin;
        Padding = new Padding(16, 12, 20, 20);

        var kart = new Kart { Dock = DockStyle.Top, Height = 312, Padding = new Padding(20, 14, 20, 16) };
        kart.Controls.Add(IcerikOlustur());

        // Alttaki yorum kartı kalan yeri doldurur, iki kartın arasında boşluk bırakılır.
        Controls.Add(Yorum);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Tema.Secili.Zemin });
        Controls.Add(kart);

        _hazirla.Click += (_, _) => Gonder();
        _cumle.KeyDown += (_, e) =>
        {
            // Enter gönderir, alt satıra geçmek için Shift+Enter kullanılır.
            if (e.KeyCode != Keys.Enter || e.Shift)
                return;

            e.SuppressKeyPress = true;
            Gonder();
        };
    }

    // Cevap beklenirken düğmeyi kapatır ve durumu yazar.
    public void Mesgul(string durum)
    {
        _hazirla.Enabled = false;
        _hazirla.Text = "Bekleniyor...";
        SonucYaz(durum, Tema.Secili.SolukYazi);
    }

    // Sonucu yazar. İşlem kaydedildiyse kutu yeni cümle için boşaltılır.
    public void SonucGoster(string metin, bool hata, bool kutuyuBosalt)
    {
        _hazirla.Enabled = true;
        _hazirla.Text = "İşlemi Hazırla";
        SonucYaz(metin, hata ? Tema.Secili.Zarar : Tema.Secili.Yazi);
        if (kutuyuBosalt)
            _cumle.Text = "";
        _cumle.Focus();
    }

    // Sonuç yazısını verilen renkle gösterir.
    private void SonucYaz(string metin, Color renk)
    {
        _sonuc.ForeColor = renk;
        _sonuc.Text = metin;
    }

    // Kutudaki cümleyi iletir. Boşsa kullanıcıyı uyarır.
    private void Gonder()
    {
        if (!_hazirla.Enabled)
            return;

        string cumle = _cumle.Text.Trim();
        if (cumle.Length == 0)
            SonucYaz("Önce ne aldığını ya da sattığını yaz.", Tema.Secili.Zarar);
        else
            CumleGonderildi?.Invoke(cumle);
    }

    // Başlık, kutu, örnekler, düğme ve sonuç alt alta yerleştirilir.
    private TableLayoutPanel IcerikOlustur()
    {
        _cumle.Properties.NullValuePrompt = "Örnek: 1 Aralık'ta 10 tane THY aldım, 319 liradan";
        _cumle.Properties.MaxLength = 500;
        _cumle.Properties.Appearance.Font = new Font("Segoe UI", 12);
        _cumle.Properties.Appearance.Options.UseFont = true;
        _cumle.Margin = new Padding(0, 6, 0, 6);

        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = Color.Transparent };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int yukseklik in new[] { 34, 26, 0, 46, 48, 50 })
            icerik.RowStyles.Add(yukseklik == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, yukseklik));

        // Küçük açıklama, yazılanın nereye gittiğini de söyler.
        SatirEkle(icerik, Kontroller.Yazi("Yazarak işlem ekle", 14, Tema.Secili.Yazi, kalin: true), 0);
        SatirEkle(icerik, Kontroller.Yazi("Yazdığın cümle Google Gemini'ye gönderilir. Kaydetmeden önce bilgileri sen kontrol edersin.",
            10.5f, Tema.Secili.SolukYazi), 1);
        icerik.Controls.Add(_cumle, 0, 2);
        icerik.Controls.Add(OrnekleriOlustur(), 0, 3);

        _hazirla.Margin = new Padding(0, 4, 0, 0);
        icerik.Controls.Add(_hazirla, 0, 4);
        SatirEkle(icerik, _sonuc, 5);
        return icerik;
    }

    // Yazıyı satırı dolduracak şekilde ekler.
    private static void SatirEkle(TableLayoutPanel icerik, Label yazi, int satir)
    {
        yazi.Dock = DockStyle.Fill;
        yazi.Margin = Padding.Empty;
        icerik.Controls.Add(yazi, 0, satir);
    }

    // Basınca cümleyi kutuya yazan örnek düğmeler.
    private FlowLayoutPanel OrnekleriOlustur()
    {
        var satir = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false, BackColor = Color.Transparent };
        foreach (string ornek in Ornekler)
        {
            SimpleButton dugme = Kontroller.Dugme(ornek, 262);
            dugme.Appearance.BackColor = Tema.Secili.Zemin;
            dugme.Click += (_, _) =>
            {
                _cumle.Text = ornek;
                _cumle.Focus();
            };
            satir.Controls.Add(dugme);
        }

        return satir;
    }
}
