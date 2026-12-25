using System.Drawing.Drawing2D;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.Arayuz;

// Eldeki varlıkları gösteren DevExpress tablosu. Hücreleri kendi tasarımımızla çizer.
public class VarlikTablosu : GridControl
{
    // Sütunların bağlandığı alan adları.
    private const string AdAlani = "Varlik.Ad", FiyatAlani = "Varlik.SonFiyat";

    // Yazıların hücre içindeki yerleşimi.
    private const TextFormatFlags Sola = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
    private const TextFormatFlags Saga = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
    private const TextFormatFlags Ortaya = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;

    // Tabloda kullanılan yazı tipleri.
    private readonly Font _normal = new("Segoe UI", 10.5f);
    private readonly Font _kalin = new("Segoe UI Semibold", 11);
    private readonly Font _kucuk = new("Segoe UI", 10);
    private readonly Font _etiket = new("Segoe UI Semibold", 10);

    // Tablonun satır ve sütunlarını yöneten görünüm.
    private readonly GridView _gorunum;

    // Tablo boşken gösterilecek yazı.
    private string _bosYazi = "";

    // Tabloyu sütunlarıyla oluşturur.
    public VarlikTablosu()
    {
        Dock = DockStyle.Fill;
        _gorunum = new GridView(this);
        MainView = _gorunum;

        // Tablo yalnızca okunur, çizgiler ve gruplama alanı gizlenir.
        _gorunum.BorderStyle = BorderStyles.NoBorder;
        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsBehavior.AutoPopulateColumns = false;
        _gorunum.OptionsMenu.EnableColumnMenu = false;
        _gorunum.OptionsCustomization.AllowFilter = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        _gorunum.OptionsView.ShowHorizontalLines = DefaultBoolean.False;
        _gorunum.FocusRectStyle = DrawFocusRectStyle.None;
        _gorunum.OptionsSelection.EnableAppearanceFocusedRow = false;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.Appearance.Row.BackColor = Tema.Secili.Kart;
        _gorunum.Appearance.Row.Options.UseBackColor = true;
        _gorunum.RowHeight = 64;
        _gorunum.ColumnPanelRowHeight = 36;
        _gorunum.Appearance.Empty.BackColor = Tema.Secili.Kart;
        _gorunum.Appearance.Empty.Options.UseBackColor = true;

        SutunEkle(AdAlani, "Varlık", 196);
        SutunEkle(nameof(Pozisyon.Miktar), "Miktar", 105);
        SutunEkle(nameof(Pozisyon.OrtalamaMaliyet), "Ort. maliyet", 114);
        SutunEkle(FiyatAlani, "Son fiyat", 114);
        SutunEkle(nameof(Pozisyon.GuncelDeger), "Değer", 104);
        SutunEkle(nameof(Pozisyon.GuncelKar), "Kâr/Zarar", 108);

        _gorunum.CustomDrawColumnHeader += BaslikCiz;
        _gorunum.CustomDrawCell += HucreCiz;
        _gorunum.CustomDrawEmptyForeground += BosYaziCiz;
    }

    // Tablodaki varlıkları değiştirir. Liste boşsa verilen yazı görünür.
    public void Goster(IReadOnlyList<Pozisyon> pozisyonlar, string bosYazi)
    {
        _bosYazi = bosYazi;
        DataSource = pozisyonlar;
        _gorunum.RefreshData();
    }

    // Tabloya bir sütun ekler.
    private void SutunEkle(string alan, string baslik, int genislik)
    {
        GridColumn sutun = _gorunum.Columns.AddField(alan);
        sutun.Caption = baslik;
        sutun.Width = genislik;
        sutun.VisibleIndex = _gorunum.Columns.Count - 1;
    }

    // Sütun başlığını sade biçimde çizer. Sıralanan sütunda ok görünür.
    private void BaslikCiz(object sender, ColumnHeaderCustomDrawEventArgs e)
    {
        using var zemin = new SolidBrush(Tema.Secili.Kart);
        e.Graphics.FillRectangle(zemin, e.Bounds);
        if (e.Column is not null)
        {
            string ok = e.Column.SortOrder switch
            {
                ColumnSortOrder.Ascending => " ↑",
                ColumnSortOrder.Descending => " ↓",
                _ => ""
            };
            TextRenderer.DrawText(e.Graphics, e.Column.Caption + ok, _kucuk, IcAlan(e.Bounds), Tema.Secili.SolukYazi,
                e.Column.FieldName == AdAlani ? Sola : Saga);
        }

        e.Handled = true;
    }

    // Hücreyi sütununa göre çizer.
    private void HucreCiz(object sender, RowCellCustomDrawEventArgs e)
    {
        if (_gorunum.GetRow(e.RowHandle) is not Pozisyon pozisyon)
            return;

        // Zemin ve satırları ayıran ince çizgi.
        using (var zemin = new SolidBrush(Tema.Secili.Kart))
            e.Graphics.FillRectangle(zemin, e.Bounds);
        using (var kalem = new Pen(Tema.Secili.Cizgi))
            e.Graphics.DrawLine(kalem, e.Bounds.Left, e.Bounds.Top, e.Bounds.Right, e.Bounds.Top);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        switch (e.Column.FieldName)
        {
            case AdAlani:
                VarlikCiz(e.Graphics, e.Bounds, pozisyon);
                break;
            case nameof(Pozisyon.Miktar):
                SayiCiz(e, Bicim.Miktar(pozisyon.Miktar, pozisyon.Varlik.Birim), _normal);
                break;
            case nameof(Pozisyon.OrtalamaMaliyet):
                SayiCiz(e, $"{pozisyon.OrtalamaMaliyet:N2}", _normal);
                break;
            case FiyatAlani:
                SayiCiz(e, pozisyon.Varlik.SonFiyat is decimal fiyat ? $"{fiyat:N2}" : "-", _normal);
                break;
            case nameof(Pozisyon.GuncelDeger):
                SayiCiz(e, pozisyon.GuncelDeger is decimal deger ? $"{deger:N2}" : "-", _kalin);
                break;
            case nameof(Pozisyon.GuncelKar):
                KarCiz(e, pozisyon);
                break;
        }

        e.Handled = true;
    }

    // Renkli daire içinde baş harfi, yanında varlığın adını, sembolünü ve türünü çizer.
    private void VarlikCiz(Graphics cizim, Rectangle hucre, Pozisyon pozisyon)
    {
        Color renk = Tema.TurRengi(pozisyon.Varlik.Tur);
        int cap = LogicalToDeviceUnits(38);
        var daire = new Rectangle(hucre.X + LogicalToDeviceUnits(8), hucre.Y + (hucre.Height - cap) / 2, cap, cap);
        using (var firca = new SolidBrush(Color.FromArgb(Tema.Secili.Koyu ? 60 : 34, renk)))
            cizim.FillEllipse(firca, daire);
        TextRenderer.DrawText(cizim, pozisyon.Varlik.Ad[..1], _kalin, daire, renk, Ortaya);

        int sol = daire.Right + LogicalToDeviceUnits(6);
        int orta = hucre.Y + hucre.Height / 2;
        int satir = LogicalToDeviceUnits(22);
        TextRenderer.DrawText(cizim, pozisyon.Varlik.Ad, _kalin,
            new Rectangle(sol, orta - satir, hucre.Right - sol, satir), Tema.Secili.Yazi, Sola);
        TextRenderer.DrawText(cizim, $"{pozisyon.Varlik.Sembol} · {pozisyon.Varlik.Tur}", _kucuk,
            new Rectangle(sol, orta, hucre.Right - sol, satir), Tema.Secili.SolukYazi, Sola);
    }

    // Sağa yaslı sayı çizer.
    private static void SayiCiz(RowCellCustomDrawEventArgs e, string metin, Font font) =>
        TextRenderer.DrawText(e.Graphics, metin, font, IcAlan(e.Bounds), Tema.Secili.Yazi, Saga);

    // Kâr veya zararı, altında yüzdesinin yazdığı renkli etiketle çizer.
    private void KarCiz(RowCellCustomDrawEventArgs e, Pozisyon pozisyon)
    {
        if (pozisyon.GuncelKar is not decimal kar || pozisyon.GuncelKarYuzdesi is not decimal yuzde)
        {
            SayiCiz(e, "-", _normal);
            return;
        }

        Rectangle alan = IcAlan(e.Bounds);
        int orta = alan.Y + alan.Height / 2;
        int satir = LogicalToDeviceUnits(22);
        Color renk = Tema.Secili.KarRengi(kar);
        TextRenderer.DrawText(e.Graphics, Bicim.Isaretli(kar), _kalin,
            new Rectangle(alan.X, orta - satir - 1, alan.Width, satir), renk, Saga);

        string metin = Bicim.Yuzde(yuzde);
        int genislik = TextRenderer.MeasureText(metin, _etiket).Width + LogicalToDeviceUnits(6);
        var etiket = new Rectangle(alan.Right - genislik, orta + 1, genislik, satir);
        using GraphicsPath yol = Kart.YuvarlakKutu(etiket, etiket.Height / 2f);
        using var firca = new SolidBrush(kar < 0 ? Tema.Secili.ZararZemini : Tema.Secili.KarZemini);
        e.Graphics.FillPath(firca, yol);
        TextRenderer.DrawText(e.Graphics, metin, _etiket, etiket, renk, Ortaya);
    }

    // Tablo boşsa ortasına açıklama yazar.
    private void BosYaziCiz(object sender, CustomDrawEventArgs e)
    {
        if (_gorunum.RowCount == 0)
            TextRenderer.DrawText(e.Graphics, _bosYazi, _normal, e.Bounds, Tema.Secili.SolukYazi, Ortaya | TextFormatFlags.WordBreak);
    }

    // Hücrenin kenarlarında boşluk bırakır.
    private static Rectangle IcAlan(Rectangle hucre) => Rectangle.Inflate(hucre, -6, 0);

    // Tablo kapanınca yazı tiplerini de bırakır.
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _normal.Dispose();
            _kalin.Dispose();
            _kucuk.Dispose();
            _etiket.Dispose();
        }
    }
}
