namespace PortfoyTakip.Arayuz;

// Soldaki menü: sayfalar ve tema düğmesi.
public class YanMenu : UserControl
{
    // Menüdeki sayfaların adları.
    public const string Portfoyum = "Portföyüm", Islemler = "İşlemler", YapayZeka = "Yapay Zeka", Rapor = "Rapor";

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
        Padding = new Padding(12, 0, 12, 14);

        // Üste yaslananlar ters sırayla eklenir, son eklenen en üstte durur.
        // Simgeler Windows'un kendi simge yazı tipinden gelir.
        Controls.Add(SayfaEkle(Rapor, "\uE8A5", seciliSayfa));
        Controls.Add(SayfaEkle(YapayZeka, "\uE99A", seciliSayfa));
        Controls.Add(SayfaEkle(Islemler, "\uE8FD", seciliSayfa));
        Controls.Add(SayfaEkle(Portfoyum, "\uE80F", seciliSayfa));

        Label baslik = Kontroller.Yazi("Portföy Takip", 14, Color.White, kalin: true);
        baslik.Dock = DockStyle.Top;
        baslik.Height = 84;
        baslik.Padding = new Padding(8, 0, 0, 0);
        Controls.Add(baslik);

        // Düğme, basınca geçilecek temanın adını gösterir.
        var tema = Tema.Secili.Koyu
            ? new MenuDugmesi("Açık tema", "\uE706", secili: false)
            : new MenuDugmesi("Koyu tema", "\uE708", secili: false);
        tema.Dock = DockStyle.Bottom;
        tema.Click += (_, _) => TemaDegistirildi?.Invoke();
        Controls.Add(tema);
    }

    // Menüye bir sayfa düğmesi hazırlar.
    private MenuDugmesi SayfaEkle(string ad, string simge, string seciliSayfa)
    {
        var dugme = new MenuDugmesi(ad, simge, ad == seciliSayfa) { Dock = DockStyle.Top };
        dugme.Click += (_, _) => SayfaSecildi?.Invoke(ad);
        return dugme;
    }
}
