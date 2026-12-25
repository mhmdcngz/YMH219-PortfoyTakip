using System.IO;
using DevExpress.LookAndFeel;

namespace PortfoyTakip.Arayuz;

// Programın açık ve koyu renkleri. Seçilen tema dosyada saklanır.
public class Tema
{
    // Açık tema.
    private static readonly Tema Acik = new()
    {
        Koyu = false,
        Zemin = Renk("#F3F5F9"), Kart = Renk("#FFFFFF"), Menu = Renk("#111A2E"),
        Yazi = Renk("#151B2B"), SolukYazi = Renk("#4B5563"), Cizgi = Renk("#E1E5EE"),
        Kar = Renk("#0B7A4B"), KarZemini = Renk("#DDF4E8"),
        SeciliSatir = Renk("#EAF0FF"), Zarar = Renk("#C02634"), ZararZemini = Renk("#FCE4E7")
    };

    // Koyu tema.
    private static readonly Tema Karanlik = new()
    {
        Koyu = true,
        Zemin = Renk("#0F1420"), Kart = Renk("#1A2130"), Menu = Renk("#0A0E17"),
        Yazi = Renk("#EEF1F7"), SolukYazi = Renk("#B4BFD3"), Cizgi = Renk("#2C364C"),
        Kar = Renk("#3DDC97"), KarZemini = Renk("#17382F"),
        SeciliSatir = Renk("#24304A"), Zarar = Renk("#FF8D96"), ZararZemini = Renk("#40232D")
    };

    // Seçimin saklandığı dosya, kullanıcının kendi klasöründedir.
    private static readonly string DosyaYolu = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PortfoyTakip", "tema.txt");

    // Şu an kullanılan tema.
    public static Tema Secili { get; private set; } = Acik;

    // İki temada da aynı olan ana renk.
    public static Color Vurgu { get; } = Renk("#3B6EF5");

    // Koyu tema mı?
    public bool Koyu { get; private init; }

    // Pencerenin arka planı.
    public Color Zemin { get; private init; }

    // Kartların ve tablonun arka planı.
    public Color Kart { get; private init; }

    // Sol menünün arka planı.
    public Color Menu { get; private init; }

    // Ana yazı rengi.
    public Color Yazi { get; private init; }

    // Açıklama yazılarının rengi.
    public Color SolukYazi { get; private init; }

    // Ayırıcı çizgiler ve kenarlıklar.
    public Color Cizgi { get; private init; }

    // Tabloda seçili satırın arka planı.
    public Color SeciliSatir { get; private init; }

    // Kâr yazısı.
    public Color Kar { get; private init; }

    // Kâr etiketinin arka planı.
    public Color KarZemini { get; private init; }

    // Zarar yazısı.
    public Color Zarar { get; private init; }

    // Zarar etiketinin arka planı.
    public Color ZararZemini { get; private init; }

    // Tutarın işaretine göre kâr veya zarar rengini verir.
    public Color KarRengi(decimal tutar) => tutar < 0 ? Zarar : Kar;

    // Her varlık türünün tabloda ve grafikte kullanılan rengi.
    public static Color TurRengi(string tur) => tur switch
    {
        "Hisse" => Vurgu,
        "Altın" => Renk("#EEA92B"),
        "Döviz" => Renk("#17A58C"),
        _ => Renk("#8B5CF0")
    };

    // Program açılırken son seçilen temayı uygular.
    public static void Yukle()
    {
        bool koyu = false;
        try
        {
            koyu = File.Exists(DosyaYolu) && File.ReadAllText(DosyaYolu).Trim() == "koyu";
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            // Dosya okunamazsa açık temayla devam edilir.
        }

        Uygula(koyu ? Karanlik : Acik);
    }

    // Açık temadan koyuya veya koyudan açığa geçer ve seçimi kaydeder.
    public static void Degistir()
    {
        Uygula(Secili.Koyu ? Acik : Karanlik);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DosyaYolu)!);
            File.WriteAllText(DosyaYolu, Secili.Koyu ? "koyu" : "acik");
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            // Kaydedilemezse tema yalnızca bu açılışta geçerli olur.
        }
    }

    // Renkleri seçer ve DevExpress kontrollerini aynı temaya geçirir.
    private static void Uygula(Tema tema)
    {
        Secili = tema;
        UserLookAndFeel.Default.SetSkinStyle(tema.Koyu ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Default);
    }

    // "#RRGGBB" biçimindeki yazıyı renge çevirir.
    private static Color Renk(string kod) => ColorTranslator.FromHtml(kod);
}
