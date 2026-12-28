using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using PortfoyTakip.Varliklar;

namespace PortfoyTakip.Arayuz;

// Varlık ve işlem tablolarının ortak üst sınıfı. DevExpress tablosunu temamıza göre çizer.
// T, tablonun bir satırında gösterilen sınıftır.
public abstract class TemelTablo<T> : GridControl where T : class
{
    // Yazıların hücre içindeki yerleşimi.
    protected const TextFormatFlags Sola = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
    protected const TextFormatFlags Saga = TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
    protected const TextFormatFlags Ortaya = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;

    // Tabloda kullanılan yazı tipleri.
    protected readonly Font Normal = new("Segoe UI", 10.5f);
    protected readonly Font Kalin = new("Segoe UI Semibold", 11);
    protected readonly Font Kucuk = new("Segoe UI", 10);
    protected readonly Font EtiketFontu = new("Segoe UI Semibold", 10);
    private readonly Font _simgeFontu = new("Segoe MDL2 Assets", 9);

    // Tablonun satır ve sütunlarını yöneten görünüm.
    protected readonly GridView Gorunum;

    // Tıklanan satır vurgulansın mı?
    private readonly bool _satirSecilir;

    // Tablo boşken gösterilecek yazı.
    private string _bosYazi = "";

    // Tabloyu sade görünümle oluşturur. Sütunları alt sınıf ekler.
    protected TemelTablo(bool satirSecilir)
    {
        _satirSecilir = satirSecilir;
        Dock = DockStyle.Fill;
        Gorunum = new GridView(this);
        MainView = Gorunum;

        // Tablo yalnızca okunur, çizgiler ve gruplama alanı gizlenir.
        Gorunum.BorderStyle = BorderStyles.NoBorder;
        Gorunum.OptionsBehavior.Editable = false;
        Gorunum.OptionsBehavior.AutoPopulateColumns = false;
        Gorunum.OptionsMenu.EnableColumnMenu = false;
        Gorunum.OptionsCustomization.AllowFilter = false;
        Gorunum.OptionsView.ShowGroupPanel = false;
        Gorunum.OptionsView.ShowIndicator = false;
        Gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        Gorunum.OptionsView.ShowHorizontalLines = DefaultBoolean.False;
        Gorunum.FocusRectStyle = DrawFocusRectStyle.None;
        Gorunum.OptionsSelection.EnableAppearanceFocusedRow = false;
        Gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        Gorunum.Appearance.Row.BackColor = Tema.Secili.Kart;
        Gorunum.Appearance.Row.Options.UseBackColor = true;
        Gorunum.Appearance.Empty.BackColor = Tema.Secili.Kart;
        Gorunum.Appearance.Empty.Options.UseBackColor = true;
        Gorunum.RowHeight = 64;
        Gorunum.ColumnPanelRowHeight = 36;

        Gorunum.CustomDrawColumnHeader += BaslikCiz;
        Gorunum.MouseDown += SuzmeListesiniAc;
        Gorunum.CustomDrawCell += ZeminiVeHucreyiCiz;
        Gorunum.CustomDrawEmptyForeground += BosYaziCiz;
    }

    // Tablodaki satırları değiştirir. Liste boşsa verilen yazı görünür.
    public void Goster(IReadOnlyList<T> satirlar, string bosYazi)
    {
        // Fiyatlar yenilenince kullanıcının baktığı yer ve seçtiği satır değişmesin.
        int ustSatir = Gorunum.TopRowIndex;
        int seciliSatir = Gorunum.FocusedRowHandle;

        _bosYazi = bosYazi;

        // Satırlar aynıysa yalnızca yazılar yenilenir, böylece açılıp kapatılan gruplar bozulmaz.
        if (DataSource is IReadOnlyList<T> eskiler && eskiler.SequenceEqual(satirlar))
        {
            Gorunum.RefreshData();
            return;
        }

        T? secili = SeciliSatir();
        DataSource = satirlar;
        Gorunum.RefreshData();
        Gorunum.ExpandAllGroups();

        // Seçili kayıt hâlâ listedeyse yeri değişse bile seçili kalır.
        int sira = secili is null ? -1 : satirlar.ToList().IndexOf(secili);
        int yeniSatir = sira < 0 ? GridControl.InvalidRowHandle : Gorunum.GetRowHandle(sira);
        Gorunum.FocusedRowHandle = Gorunum.IsValidRowHandle(yeniSatir) ? yeniSatir : Math.Min(seciliSatir, Gorunum.DataRowCount - 1);
        Gorunum.TopRowIndex = ustSatir;
    }

    // Seçili satırdaki kayıt. Tablo boşsa veya grup başlığı seçiliyse null döner.
    protected T? SeciliSatir() =>
        Gorunum.IsDataRow(Gorunum.FocusedRowHandle) ? Gorunum.GetFocusedRow() as T : null;

    // Hücrenin içini alt sınıf çizer.
    protected abstract void HucreCiz(Graphics cizim, string alan, Rectangle hucre, T satir);

    // Tabloya bir sütun ekler.
    protected GridColumn SutunEkle(string alan, string baslik, int genislik)
    {
        GridColumn sutun = Gorunum.Columns.AddField(alan);
        sutun.Caption = baslik;
        sutun.Width = genislik;
        sutun.VisibleIndex = Gorunum.Columns.Count - 1;
        return sutun;
    }

    // Bu sütunun başlığı sola mı yaslı? Sayı sütunları sağa yaslanır.
    protected abstract bool SolaYasli(string alan);

    // Renkli daire içinde baş harfi, yanında varlığın adını, sembolünü ve türünü çizer.
    protected void VarlikCiz(Graphics cizim, Rectangle hucre, Varlik varlik)
    {
        Color renk = Tema.TurRengi(varlik.Tur);
        int cap = LogicalToDeviceUnits(38);
        var daire = new Rectangle(hucre.X + LogicalToDeviceUnits(8), hucre.Y + (hucre.Height - cap) / 2, cap, cap);
        using (var firca = new SolidBrush(Color.FromArgb(Tema.Secili.Koyu ? 60 : 34, renk)))
            cizim.FillEllipse(firca, daire);
        TextRenderer.DrawText(cizim, varlik.Ad[..1], Kalin, daire, renk, Ortaya);

        int sol = daire.Right + LogicalToDeviceUnits(6);
        int orta = hucre.Y + hucre.Height / 2;
        int satir = LogicalToDeviceUnits(22);
        TextRenderer.DrawText(cizim, varlik.Ad, Kalin,
            new Rectangle(sol, orta - satir, hucre.Right - sol, satir), Tema.Secili.Yazi, Sola);
        TextRenderer.DrawText(cizim, $"{varlik.Sembol} · {varlik.Tur}", Kucuk,
            new Rectangle(sol, orta, hucre.Right - sol, satir), Tema.Secili.SolukYazi, Sola);
    }

    // Sağa yaslı yazı çizer.
    protected static void SayiCiz(Graphics cizim, Rectangle hucre, string metin, Font font) =>
        TextRenderer.DrawText(cizim, metin, font, IcAlan(hucre), Tema.Secili.Yazi, Saga);

    // Yuvarlak köşeli renkli etiket çizer.
    protected void EtiketCiz(Graphics cizim, Rectangle etiket, string metin, Color yazi, Color zemin)
    {
        using GraphicsPath yol = Kart.YuvarlakKutu(etiket, etiket.Height / 2f);
        using var firca = new SolidBrush(zemin);
        cizim.FillPath(firca, yol);
        TextRenderer.DrawText(cizim, metin, EtiketFontu, etiket, yazi, Ortaya);
    }

    // Etiketin yazıya göre genişliği.
    protected int EtiketGenisligi(string metin) =>
        TextRenderer.MeasureText(metin, EtiketFontu).Width + LogicalToDeviceUnits(6);

    // Hücrenin kenarlarında boşluk bırakır.
    protected static Rectangle IcAlan(Rectangle hucre) => Rectangle.Inflate(hucre, -6, 0);

    // Sütun başlığını sade biçimde çizer. Sıralanan sütunda ok, süzülebilen sütunda huni simgesi görünür.
    private void BaslikCiz(object sender, ColumnHeaderCustomDrawEventArgs e)
    {
        using var zemin = new SolidBrush(Tema.Secili.Kart);
        e.Graphics.FillRectangle(zemin, e.Bounds);
        if (e.Column is not null)
        {
            TextRenderer.DrawText(e.Graphics, BaslikYazisi(e.Column), Kucuk, IcAlan(e.Bounds), Tema.Secili.SolukYazi,
                SolaYasli(e.Column.FieldName) ? Sola : Saga);

            // Huni simgesi süzme listesini açar, sütun süzülmüşse mavi olur.
            if (e.Column.OptionsFilter.AllowFilter && Gorunum.OptionsCustomization.AllowFilter)
            {
                bool suzuldu = !string.IsNullOrEmpty(e.Column.FilterInfo.FilterString);
                using var huniRengi = new SolidBrush(suzuldu ? Tema.Vurgu : Tema.Secili.SolukYazi);
                using var ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                // Küçük simgenin kenarları renklenmesin diye yalnızca gri tonlarla yumuşatılır, sonra eski ayara dönülür.
                TextRenderingHint eskiAyar = e.Graphics.TextRenderingHint;
                e.Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                e.Graphics.DrawString("\uE71C", _simgeFontu, huniRengi, HuniAlani(e.Column, e.Bounds), ortala);
                e.Graphics.TextRenderingHint = eskiAyar;
            }
        }

        e.Handled = true;
    }

    // Sütun başlığının yazısı. Sıralama varsa yönünü gösteren ok eklenir.
    private static string BaslikYazisi(GridColumn sutun) => sutun.Caption + sutun.SortOrder switch
    {
        ColumnSortOrder.Ascending => " ↑",
        ColumnSortOrder.Descending => " ↓",
        _ => ""
    };

    // Huni simgesinin başlıktaki yeri, yazının hemen sağıdır.
    private Rectangle HuniAlani(GridColumn sutun, Rectangle baslik)
    {
        int yaziGenisligi = TextRenderer.MeasureText(BaslikYazisi(sutun), Kucuk, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
        return new Rectangle(IcAlan(baslik).X + yaziGenisligi + LogicalToDeviceUnits(2), baslik.Y, LogicalToDeviceUnits(24), baslik.Height);
    }

    // Huni simgesine basılınca sütunun süzme listesini açar.
    private void SuzmeListesiniAc(object? sender, MouseEventArgs e)
    {
        GridHitInfo yer = Gorunum.CalcHitInfo(e.Location);
        if (e.Button != MouseButtons.Left || !yer.InColumn || yer.Column is null
            || !yer.Column.OptionsFilter.AllowFilter || !Gorunum.OptionsCustomization.AllowFilter)
            return;

        Rectangle baslik = ((GridViewInfo)Gorunum.GetViewInfo()).ColumnsInfo[yer.Column].Bounds;
        if (!HuniAlani(yer.Column, baslik).Contains(e.Location))
            return;

        // Aynı tıklama sütunu bir de sıralamasın.
        DXMouseEventArgs.GetMouseArgs(e).Handled = true;
        Gorunum.ShowFilterPopup(yer.Column);
    }

    // Satırın zeminini ve ayırıcı çizgisini çizer, içini alt sınıfa bırakır.
    private void ZeminiVeHucreyiCiz(object sender, RowCellCustomDrawEventArgs e)
    {
        if (Gorunum.GetRow(e.RowHandle) is not T satir)
            return;

        bool secili = _satirSecilir && e.RowHandle == Gorunum.FocusedRowHandle;
        using (var zemin = new SolidBrush(secili ? Tema.Secili.SeciliSatir : Tema.Secili.Kart))
            e.Graphics.FillRectangle(zemin, e.Bounds);
        using (var kalem = new Pen(Tema.Secili.Cizgi))
            e.Graphics.DrawLine(kalem, e.Bounds.Left, e.Bounds.Top, e.Bounds.Right, e.Bounds.Top);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        HucreCiz(e.Graphics, e.Column.FieldName, e.Bounds, satir);
        e.Handled = true;
    }

    // Tablo boşsa ortasına açıklama yazar.
    private void BosYaziCiz(object sender, CustomDrawEventArgs e)
    {
        if (Gorunum.RowCount > 0)
            return;

        // Kayıt var ama arama veya süzme hepsini gizlediyse bu söylenir.
        string yazi = DataSource is IReadOnlyList<T> { Count: > 0 } ? "Aramaya veya filtreye uyan kayıt yok." : _bosYazi;
        TextRenderer.DrawText(e.Graphics, yazi, Normal, e.Bounds, Tema.Secili.SolukYazi, Ortaya | TextFormatFlags.WordBreak);
    }

    // Tablo kapanınca yazı tiplerini de bırakır.
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            Normal.Dispose();
            Kalin.Dispose();
            Kucuk.Dispose();
            EtiketFontu.Dispose();
            _simgeFontu.Dispose();
        }
    }
}
