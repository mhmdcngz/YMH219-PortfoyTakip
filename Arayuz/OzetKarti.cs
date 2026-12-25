namespace PortfoyTakip.Arayuz;

// Üstteki toplamlardan birini gösteren kart: başlık, büyük tutar ve açıklama.
public class OzetKarti : Kart
{
    // Büyük tutar yazısı.
    private readonly Label _tutar;

    // Tutarın altındaki açıklama.
    private readonly Label _aciklama;

    // Kartı başlığıyla oluşturur. Öne çıkan kart mavi olur.
    public OzetKarti(string baslik, bool oneCikan = false)
        : base(oneCikan ? Tema.Vurgu : Tema.Secili.Kart)
    {
        Padding = new Padding(20, 12, 12, 12);
        Color yardimciRenk = oneCikan ? Color.White : Tema.Secili.SolukYazi;

        _tutar = Kontroller.Yazi("", 20, oneCikan ? Color.White : Tema.Secili.Yazi, kalin: true);
        _tutar.Dock = DockStyle.Fill;
        _aciklama = Kontroller.Yazi("", 10.5f, yardimciRenk);
        _aciklama.Dock = DockStyle.Bottom;
        _aciklama.Height = 24;
        Label baslikYazisi = Kontroller.Yazi(baslik, 11, yardimciRenk);
        baslikYazisi.Dock = DockStyle.Top;
        baslikYazisi.Height = 24;

        // Ortayı dolduran yazı önce eklenir, kenardakiler yerlerini ondan alır.
        Controls.Add(_tutar);
        Controls.Add(_aciklama);
        Controls.Add(baslikYazisi);
    }

    // Karttaki tutarı ve açıklamayı değiştirir.
    public void Goster(string tutar, string aciklama, Color? renk = null)
    {
        _tutar.Text = tutar;
        _aciklama.Text = aciklama;
        if (renk is not null)
            _tutar.ForeColor = renk.Value;
    }
}
