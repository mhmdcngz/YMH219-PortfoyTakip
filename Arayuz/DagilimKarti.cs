using DevExpress.Drawing;
using DevExpress.Utils;
using DevExpress.XtraCharts;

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
        baslik.Dock = DockStyle.Top;
        baslik.Height = 36;

        Controls.Add(_grafik);
        Controls.Add(_liste);
        Controls.Add(baslik);
    }

    // Grafiği ve listeyi yeni değerlerle doldurur.
    public void Goster(IReadOnlyList<(string Tur, decimal Deger)> dagilim)
    {
        decimal toplam = dagilim.Sum(d => d.Deger);
        _grafik.Visible = dagilim.Count > 0;
        _dilimler.Points.Clear();

        _liste.SuspendLayout();
        while (_liste.Controls.Count > 0)
            _liste.Controls[0].Dispose();
        _liste.RowStyles.Clear();
        _liste.RowCount = dagilim.Count;
        _liste.Height = LogicalToDeviceUnits(SatirYuksekligi) * dagilim.Count;

        for (int satir = 0; satir < dagilim.Count; satir++)
        {
            (string tur, decimal deger) = dagilim[satir];
            Color renk = Tema.TurRengi(tur);
            _dilimler.Points.Add(new SeriesPoint(tur, (double)deger) { Color = renk });

            _liste.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            HucreEkle("●", 15, renk, true, ContentAlignment.MiddleLeft, 0, satir);
            HucreEkle(tur, 11, Tema.Secili.Yazi, true, ContentAlignment.MiddleLeft, 1, satir);
            HucreEkle($"{deger:N0} TL", 10.5f, Tema.Secili.SolukYazi, false, ContentAlignment.MiddleRight, 2, satir);
            HucreEkle($"%{deger / toplam * 100:N1}", 11, Tema.Secili.Yazi, true, ContentAlignment.MiddleRight, 3, satir);
        }

        _liste.ResumeLayout();
    }

    // Listeye bir yazı ekler.
    private void HucreEkle(string metin, float boyut, Color renk, bool kalin, ContentAlignment hiza, int sutun, int satir)
    {
        Label yazi = Kontroller.Yazi(metin, boyut, renk, kalin);
        yazi.Dock = DockStyle.Fill;
        yazi.Margin = Padding.Empty;
        yazi.TextAlign = hiza;
        _liste.Controls.Add(yazi, sutun, satir);
    }
}
