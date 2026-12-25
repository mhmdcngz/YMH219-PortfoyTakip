using DevExpress.Drawing;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.Arayuz;

// Varlık türlerinin payını DevExpress halka grafiğiyle gösteren kart.
public class DagilimKarti : Kart
{
    // Listedeki bir satırın yüksekliği.
    private const int SatirYuksekligi = 36;

    // Halka grafik.
    private readonly ChartControl _grafik = new() { Dock = DockStyle.Fill };

    // Grafiğin dilimleri.
    private readonly Series _dilimler = new("Dağılım", ViewType.Doughnut);

    // Grafiğin altındaki tür, tutar ve yüzde listesi.
    private readonly TableLayoutPanel _liste = new() { Dock = DockStyle.Bottom, ColumnCount = 4, BackColor = Color.Transparent };

    // Hedef penceresini açan düğme.
    private readonly SimpleButton _hedef = Kontroller.Dugme("Hedef", 76);

    // Hedef belirlenmek istendiğinde haber verir.
    public event Action? HedefIstendi;

    // Kartı boş grafikle oluşturur.
    public DagilimKarti()
    {
        Padding = new Padding(16, 10, 16, 14);

        _grafik.BackColor = Tema.Secili.Kart;
        _grafik.BorderOptions.Visibility = DefaultBoolean.False;
        _grafik.Legend.Visibility = DefaultBoolean.False;
        _dilimler.LabelsVisibility = DefaultBoolean.False;
        _grafik.Series.Add(_dilimler);

        // Dilimler kart rengindeki ince bir çizgiyle ayrılır, toplam ortada yazar.
        var gorunum = (DoughnutSeriesView)_dilimler.View;
        gorunum.HoleRadiusPercent = 68;
        gorunum.Border.Visibility = DefaultBoolean.True;
        gorunum.Border.Color = Tema.Secili.Kart;
        gorunum.Border.Thickness = 2;
        gorunum.TotalLabel.Visible = true;
        gorunum.TotalLabel.TextPattern = "{TV:N0} TL";
        gorunum.TotalLabel.DXFont = new DXFont("Segoe UI Semibold", 14);
        gorunum.TotalLabel.TextColor = Tema.Secili.Yazi;
        gorunum.TotalLabel.BackColor = Color.Transparent;

        // Sütunlar: renk, tür, tutar ve yüzde.
        _liste.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 13));
        _liste.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        _liste.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        _liste.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));

        Label baslik = Kontroller.Yazi("Dağılım", 13, Tema.Secili.Yazi, kalin: true);
        baslik.Dock = DockStyle.Fill;
        _hedef.Dock = DockStyle.Right;
        _hedef.Appearance.BackColor = Tema.Secili.Zemin;
        _hedef.Click += (_, _) => HedefIstendi?.Invoke();
        var ust = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
        ust.Controls.Add(baslik);
        ust.Controls.Add(_hedef);

        Controls.Add(_grafik);
        Controls.Add(_liste);
        Controls.Add(ust);
    }

    // Grafiği ve listeyi yeni değerlerle doldurur. Hedef varsa her türün altında sapması yazar.
    public void Goster(IReadOnlyList<TurDurumu> dagilim, bool hedefBelirlenebilir)
    {
        _hedef.Enabled = hedefBelirlenebilir;
        _grafik.Visible = dagilim.Any(d => d.Deger > 0);
        _dilimler.Points.Clear();

        _liste.SuspendLayout();
        while (_liste.Controls.Count > 0)
            _liste.Controls[0].Dispose();
        _liste.RowStyles.Clear();

        foreach (TurDurumu durum in dagilim)
        {
            Color renk = Tema.TurRengi(durum.Tur);
            if (durum.Deger > 0)
                _dilimler.Points.Add(new SeriesPoint(durum.Tur, (double)durum.Deger) { Color = renk });

            int satir = SatirAc(durum.Hedef is null ? SatirYuksekligi : 25);
            HucreEkle("●", 15, renk, true, ContentAlignment.MiddleLeft, 0, satir);
            HucreEkle(durum.Tur, 11, Tema.Secili.Yazi, true, ContentAlignment.MiddleLeft, 1, satir);
            HucreEkle($"{durum.Deger:N0} TL", 10.5f, Tema.Secili.SolukYazi, false, ContentAlignment.MiddleRight, 2, satir);
            HucreEkle($"%{durum.Pay:N1}", 11, Tema.Secili.Yazi, true, ContentAlignment.MiddleRight, 3, satir);

            if (durum is { Hedef: decimal hedef, Fark: decimal fark })
            {
                Label sapma = HucreEkle($"Hedef %{hedef:0.##} · {FarkYazisi(fark)}", 9.5f, Tema.Secili.SolukYazi, false,
                    ContentAlignment.TopLeft, 1, SatirAc(22));
                _liste.SetColumnSpan(sapma, 3);
            }
        }

        _liste.RowCount = _liste.RowStyles.Count;
        _liste.Height = (int)_liste.RowStyles.Cast<RowStyle>().Sum(s => s.Height);
        _liste.ResumeLayout();
    }

    // Hedeften sapmayı yazıya çevirir. Bu bir öneri değildir, yalnızca farkı söyler.
    private static string FarkYazisi(decimal fark)
    {
        decimal puan = decimal.Round(Math.Abs(fark), 1);
        return puan == 0 ? "hedefte" : $"{puan:0.0} puan {(fark > 0 ? "fazla" : "eksik")}";
    }

    // Listeye verilen yükseklikte satır açar ve sırasını döndürür.
    private int SatirAc(int yukseklik)
    {
        _liste.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(yukseklik)));
        return _liste.RowStyles.Count - 1;
    }

    // Listeye bir yazı ekler.
    private Label HucreEkle(string metin, float boyut, Color renk, bool kalin, ContentAlignment hiza, int sutun, int satir)
    {
        Label yazi = Kontroller.Yazi(metin, boyut, renk, kalin);
        yazi.Dock = DockStyle.Fill;
        yazi.Margin = Padding.Empty;
        yazi.TextAlign = hiza;
        _liste.Controls.Add(yazi, sutun, satir);
        return yazi;
    }
}
