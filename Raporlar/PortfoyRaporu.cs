using System.Drawing.Printing;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using PortfoyTakip.Arayuz;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.Raporlar;

// Portföyün yazdırılabilir raporu: toplamlar, dağılım, varlıklar ve seçilen tarihlerdeki işlemler.
// Kâğıda uygun olması için temadan bağımsız olarak hep beyaz zeminlidir.
public class PortfoyRaporu : XtraReport
{
    // Sayfanın yazılabilir genişliği. Ölçüler inçin yüzde biri cinsindendir.
    private const float Genislik = 727;

    // Raporda kullanılan renkler.
    private static readonly Color Yazi = Color.FromArgb(21, 27, 43);
    private static readonly Color SolukYazi = Color.FromArgb(75, 85, 99);
    private static readonly Color Cizgi = Color.FromArgb(214, 219, 230);
    private static readonly Color BaslikZemini = Color.FromArgb(240, 243, 249);
    private static readonly Color Yesil = Color.FromArgb(11, 122, 75);
    private static readonly Color Kirmizi = Color.FromArgb(192, 38, 52);

    // Raporu portföy ve işlemlerin tarih aralığıyla oluşturur.
    public PortfoyRaporu(Portfoy portfoy, DateTime baslangic, DateTime bitis)
    {
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(50, 50, 45, 45);
        Font = new DXFont("Segoe UI", 9);
        ForeColor = Yazi;
        DisplayName = $"{portfoy.Ad} raporu";

        var ozet = new PortfoyOzeti(portfoy);
        List<IslemSatiri> islemler = portfoy.Islemler
            .Where(i => i.Tarih.Date >= baslangic.Date && i.Tarih.Date <= bitis.Date)
            .OrderByDescending(i => i.Tarih).ThenByDescending(i => i.Id)
            .Select(IslemSatiri.Olustur)
            .ToList();

        // Bölümler rapora yukarıdan aşağıya bu sırayla eklenir.
        Bands.Add(new DetailBand { HeightF = 0 });
        Bands.Add(UstBolumOlustur(portfoy, ozet));
        Bands.Add(VarliklarOlustur(ozet));
        Bands.Add(IslemlerOlustur(islemler, baslangic, bitis));
        Bands.Add(AltBilgiOlustur(ozet));
    }

    // Raporu seçilen yazıcı, kopya sayısı ve sayfa aralığıyla yazdırır.
    public void Yazdir(PrinterSettings ayarlar)
    {
        // Yazdırma sürerken çıkan İngilizce durum penceresi gösterilmez.
        ShowPrintStatusDialog = false;
        PrintingSystem.StartPrint += (_, e) => e.PrintDocument.PrinterSettings = ayarlar;
        using var arac = new ReportPrintTool(this);
        arac.Print();
    }

    // Başlık, dört toplam, dağılım grafiği ve dağılım tablosu.
    private static ReportHeaderBand UstBolumOlustur(Portfoy portfoy, PortfoyOzeti ozet)
    {
        var bant = new ReportHeaderBand();
        bant.Controls.Add(YaziOlustur("Portföy Raporu", 20, 0, 0, 480, 36, kalin: true));
        bant.Controls.Add(YaziOlustur(portfoy.Ad, 12, 0, 36, 480, 24, SolukYazi));
        bant.Controls.Add(YaziOlustur($"{DateTime.Now:dd.MM.yyyy HH:mm}", 10, 480, 10, Genislik - 480, 24, SolukYazi, hiza: TextAlignment.MiddleRight));

        // Toplamlar yan yana dört kutuda durur.
        ToplamEkle(bant, 0, "Toplam değer", Bicim.Tutar(ozet.ToplamDeger), Yazi);
        ToplamEkle(bant, 1, "Toplam maliyet", Bicim.Tutar(ozet.ToplamMaliyet), Yazi);
        ToplamEkle(bant, 2, "Eldekilerin kâr/zararı", $"{Bicim.Isaretli(ozet.EldekilerinKari)} TL", KarRengi(ozet.EldekilerinKari));
        ToplamEkle(bant, 3, "Gerçekleşen kâr/zarar", $"{Bicim.Isaretli(ozet.GerceklesenKar)} TL", KarRengi(ozet.GerceklesenKar));

        // Portföy boşsa dağılım bölümü hiç yazılmaz.
        bant.HeightF = 140;
        if (ozet.Dagilim.Count == 0)
            return bant;

        bant.Controls.Add(YaziOlustur("Dağılım", 13, 0, 148, Genislik, 26, kalin: true));
        if (ozet.ToplamDeger > 0)
            bant.Controls.Add(GrafikOlustur(ozet));
        bant.Controls.Add(DagilimTablosu(ozet));
        bant.HeightF = 370;
        return bant;
    }

    // Toplam kutularından birini sırasına göre yerleştirir.
    private static void ToplamEkle(Band bant, int sira, string baslik, string tutar, Color renk)
    {
        const float bosluk = 9, kutu = (Genislik - 3 * bosluk) / 4;
        float sol = sira * (kutu + bosluk);

        XRLabel ust = YaziOlustur(baslik, 9, sol, 74, kutu, 24, SolukYazi);
        XRLabel alt = YaziOlustur(tutar, 12, sol, 98, kutu, 32, renk, kalin: true);
        ust.BackColor = alt.BackColor = BaslikZemini;
        ust.Padding = alt.Padding = new PaddingInfo(10, 4, 2, 2);
        bant.Controls.Add(ust);
        bant.Controls.Add(alt);
    }

    // Türlerin payını gösteren halka grafik.
    private static XRChart GrafikOlustur(PortfoyOzeti ozet)
    {
        var grafik = new XRChart { BoundsF = new RectangleF(0, 178, 250, 180), Borders = BorderSide.None };
        grafik.Legend.Visibility = DefaultBoolean.False;

        var dilimler = new Series("Dağılım", ViewType.Doughnut) { LabelsVisibility = DefaultBoolean.False };
        foreach (TurDurumu durum in ozet.Dagilim.Where(d => d.Deger > 0))
            dilimler.Points.Add(new SeriesPoint(durum.Tur, (double)durum.Deger) { Color = Tema.TurRengi(durum.Tur) });
        grafik.Series.Add(dilimler);
        ((DoughnutSeriesView)dilimler.View).HoleRadiusPercent = 62;
        return grafik;
    }

    // Türlerin tutarı, payı ve varsa hedefi. Tür adı grafikteki rengiyle yazılır.
    private static XRTable DagilimTablosu(PortfoyOzeti ozet)
    {
        float[] genislikler = ozet.HedefVar ? [95, 125, 70, 70, 97] : [160, 180, 117];
        XRTable tablo = TabloOlustur(270, 190, genislikler.Sum());

        SatirEkle(tablo, genislikler, ozet.HedefVar ? ["Tür", "Tutar (TL)", "Pay", "Hedef", "Fark"] : ["Tür", "Tutar (TL)", "Pay"], baslik: true, solaYasli: 1);
        foreach (TurDurumu durum in ozet.Dagilim)
        {
            string[] hucreler = durum is { Hedef: decimal hedef, Fark: decimal fark }
                ? [durum.Tur, $"{durum.Deger:N2}", $"%{durum.Pay:N1}", $"%{hedef:0.##}", $"{decimal.Round(fark, 1):+0.0;-0.0;0.0} puan"]
                : [durum.Tur, $"{durum.Deger:N2}", $"%{durum.Pay:N1}"];
            XRTableRow satir = SatirEkle(tablo, genislikler, hucreler, baslik: false, solaYasli: 1);
            satir.Cells[0].ForeColor = Tema.TurRengi(durum.Tur);
            satir.Cells[0].Font = new DXFont("Segoe UI Semibold", 9);
        }

        tablo.EndInit();
        return tablo;
    }

    // Eldeki varlıkların tablosu. Uzarsa sonraki sayfaya geçer ve başlığı orada tekrar eder.
    private static DetailReportBand VarliklarOlustur(PortfoyOzeti ozet)
    {
        List<VarlikSatiri> satirlar = ozet.Eldekiler.Select(VarlikSatiri.Olustur).ToList();
        string aciklama = "Rapor tarihindeki durum. Tutarlar TL.";
        if (ozet.FiyatsizSayisi > 0)
            aciklama += $" Fiyatı bilinmeyen {ozet.FiyatsizSayisi} varlık toplamlara dahil değildir.";

        DetailReportBand bolum = ListeOlustur("Varlıklar", aciklama, "Portföyde varlık yok.", satirlar,
            [190, 95, 95, 95, 97, 155],
            ["Varlık", "Miktar", "Ort. maliyet", "Son fiyat", "Değer", "Kâr/Zarar"],
            [nameof(VarlikSatiri.Varlik), nameof(VarlikSatiri.Miktar), nameof(VarlikSatiri.Maliyet), nameof(VarlikSatiri.Fiyat),
                nameof(VarlikSatiri.Deger), nameof(VarlikSatiri.Kar)],
            solaYasli: 1, out XRTableRow satir);

        // Zarar kırmızı, kâr yeşil yazılır. Renk her satırda verinin kendisinden belirlenir.
        satir.Cells[5].ForeColor = Yesil;
        satir.Cells[5].ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "ForeColor",
            $"Iif([{nameof(VarlikSatiri.Zararda)}], '{ColorTranslator.ToHtml(Kirmizi)}', '{ColorTranslator.ToHtml(Yesil)}')"));
        return bolum;
    }

    // Seçilen tarih aralığındaki işlemlerin tablosu.
    private static DetailReportBand IslemlerOlustur(List<IslemSatiri> satirlar, DateTime baslangic, DateTime bitis) =>
        ListeOlustur("İşlemler", $"{baslangic:dd.MM.yyyy} - {bitis:dd.MM.yyyy} arası, {satirlar.Count} işlem. İşlem ücretleri dahil değildir.",
            "Bu tarihler arasında işlem yok.", satirlar,
            [85, 227, 65, 110, 115, 125],
            ["Tarih", "Varlık", "İşlem", "Miktar", "Birim fiyat (TL)", "Tutar (TL)"],
            [nameof(IslemSatiri.Tarih), nameof(IslemSatiri.Varlik), nameof(IslemSatiri.Tur), nameof(IslemSatiri.Miktar),
                nameof(IslemSatiri.Fiyat), nameof(IslemSatiri.Tutar)],
            solaYasli: 3, out _);

    // Başlığı, sütunları ve satırlarıyla bir liste bölümü hazırlar.
    // Alan adları, her satırda hangi bilginin hangi hücreye yazılacağını söyler.
    private static DetailReportBand ListeOlustur<T>(string baslik, string aciklama, string bosYazi, List<T> satirlar,
        float[] genislikler, string[] basliklar, string[] alanlar, int solaYasli, out XRTableRow veriSatiri)
    {
        var bolum = new DetailReportBand { DataSource = satirlar };

        var ust = new ReportHeaderBand { HeightF = 58 };
        ust.Controls.Add(YaziOlustur(baslik, 13, 0, 12, Genislik, 24, kalin: true));
        ust.Controls.Add(YaziOlustur(satirlar.Count == 0 ? bosYazi : aciklama, 9, 0, 36, Genislik, 18, SolukYazi));
        bolum.Bands.Add(ust);

        // Sütun başlıkları her sayfada yeniden yazılır.
        var sutunlar = new GroupHeaderBand { RepeatEveryPage = true, HeightF = 26, Visible = satirlar.Count > 0 };
        XRTable baslikTablosu = TabloOlustur(0, 0, Genislik);
        SatirEkle(baslikTablosu, genislikler, basliklar, baslik: true, solaYasli);
        baslikTablosu.EndInit();
        sutunlar.Controls.Add(baslikTablosu);
        bolum.Bands.Add(sutunlar);

        // Bu tek satır listedeki her kayıt için tekrar yazdırılır.
        var detay = new DetailBand { HeightF = 26, Visible = satirlar.Count > 0 };
        XRTable tablo = TabloOlustur(0, 0, Genislik);
        veriSatiri = SatirEkle(tablo, genislikler, new string[alanlar.Length], baslik: false, solaYasli);
        for (int i = 0; i < alanlar.Length; i++)
            veriSatiri.Cells[i].ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", $"[{alanlar[i]}]"));
        tablo.EndInit();
        detay.Controls.Add(tablo);
        bolum.Bands.Add(detay);
        return bolum;
    }

    // Her sayfanın altında fiyatların tarihi, uyarı ve sayfa numarası yazar.
    private static PageFooterBand AltBilgiOlustur(PortfoyOzeti ozet)
    {
        List<DateTime> tarihler = ozet.Eldekiler.Select(p => p.Varlik.FiyatTarihi).OfType<DateTime>().ToList();
        string fiyatlar = tarihler.Count == 0 ? "" : $"Fiyatların zamanı: {tarihler.Min():dd.MM.yyyy HH:mm} - {tarihler.Max():dd.MM.yyyy HH:mm}. ";

        var bant = new PageFooterBand { HeightF = 34 };
        bant.Controls.Add(YaziOlustur($"{fiyatlar}Yatırım tavsiyesi değildir.", 8, 0, 12, 600, 20, SolukYazi));
        bant.Controls.Add(new XRPageInfo
        {
            BoundsF = new RectangleF(600, 12, Genislik - 600, 20),
            PageInfo = PageInfo.NumberOfTotal,
            TextFormatString = "Sayfa {0} / {1}",
            TextAlignment = TextAlignment.MiddleRight,
            Font = new DXFont("Segoe UI", 8),
            ForeColor = SolukYazi
        });
        return bant;
    }

    // Boş tablo oluşturur. Satırlar eklendikten sonra EndInit çağrılır.
    private static XRTable TabloOlustur(float sol, float ust, float genislik)
    {
        var tablo = new XRTable();
        tablo.BeginInit();
        tablo.LocationF = new PointF(sol, ust);
        tablo.WidthF = genislik;
        return tablo;
    }

    // Tabloya satır ekler. İlk sütunlar sola, sayılar sağa yaslanır.
    private static XRTableRow SatirEkle(XRTable tablo, float[] genislikler, string[] metinler, bool baslik, int solaYasli)
    {
        var satir = new XRTableRow { HeightF = 26 };
        for (int i = 0; i < metinler.Length; i++)
        {
            satir.Cells.Add(new XRTableCell
            {
                Text = metinler[i],
                WidthF = genislikler[i],
                TextAlignment = i < solaYasli ? TextAlignment.MiddleLeft : TextAlignment.MiddleRight,
                Font = new DXFont(baslik ? "Segoe UI Semibold" : "Segoe UI", 9),
                ForeColor = baslik ? SolukYazi : Yazi,
                BackColor = baslik ? BaslikZemini : Color.Transparent,
                Borders = BorderSide.Bottom,
                BorderColor = Cizgi,
                Padding = new PaddingInfo(6, 6, 2, 2)
            });
        }

        tablo.Rows.Add(satir);
        tablo.HeightF = 26 * tablo.Rows.Count;
        return satir;
    }

    // Verilen yere yazı yerleştirir.
    private static XRLabel YaziOlustur(string metin, float boyut, float sol, float ust, float genislik, float yukseklik,
        Color? renk = null, bool kalin = false, TextAlignment hiza = TextAlignment.MiddleLeft) => new()
    {
        Text = metin,
        Font = new DXFont(kalin ? "Segoe UI Semibold" : "Segoe UI", boyut),
        ForeColor = renk ?? Yazi,
        BoundsF = new RectangleF(sol, ust, genislik, yukseklik),
        TextAlignment = hiza,
        Padding = new PaddingInfo(0, 0, 0, 0)
    };

    // Zarar kırmızı, kâr yeşil, sıfır normal renkte yazılır.
    private static Color KarRengi(decimal tutar) => tutar == 0 ? Yazi : tutar < 0 ? Kirmizi : Yesil;
}
