using System.Globalization;
using DevExpress.Data;
using DevExpress.Export;
using DevExpress.Export.Xl;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using DevExpress.XtraPrinting;
using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.Arayuz;

// Portföydeki bütün alış ve satışları gösteren tablo.
public class IslemTablosu : TemelTablo<Islem>
{
    // Varlık adının bağlandığı alan.
    private const string AdAlani = "Varlik.Ad";

    // Görünmeyen, yalnızca gruplamada kullanılan alan.
    private const string VarlikTuruAlani = "VarlikTuru";

    // Aramada büyük/küçük harf ayrılmaz, ü yerine u yazılsa da bulunur. Türkçe kültürde u ve ü ayrı harf sayılır, bu yüzden kullanılmaz.
    private static readonly CompareInfo Karsilastirma = CultureInfo.InvariantCulture.CompareInfo;

    // Seçilebilen gruplamalar ve bağlı oldukları alanlar. İlki gruplamayı kaldırır.
    private static readonly Dictionary<string, string?> Gruplamalar = new()
    {
        ["Gruplama yok"] = null,
        ["Varlık türüne göre"] = VarlikTuruAlani,
        ["Varlığa göre"] = AdAlani,
        ["Alış ve satışa göre"] = nameof(Islem.Tur),
        ["Aylara göre"] = nameof(Islem.Tarih)
    };

    // Arama kutusuna yazılan yazı.
    private string _aranan = "";

    // Bir işleme çift tıklandığında haber verir.
    public event Action? IslemAcildi;

    // Seçili işlem değiştiğinde haber verir.
    public event Action? SecimDegisti;

    // Tabloyu sütunlarıyla oluşturur.
    public IslemTablosu() : base(satirSecilir: true)
    {
        SutunEkle(nameof(Islem.Tarih), "Tarih", 100);
        SutunEkle(AdAlani, "Varlık", 230);
        SutunEkle(nameof(Islem.Tur), "İşlem", 90);
        SutunEkle(nameof(Islem.Miktar), "Miktar", 120);
        SutunEkle(nameof(Islem.BirimFiyat), "Birim fiyat", 130);
        SutunEkle(nameof(Islem.Tutar), "Tutar", 130);

        // Hücreleri kendimiz çizdiğimiz için bu biçimler yalnızca Excel dosyasında kullanılır.
        BicimVer(nameof(Islem.Tarih), FormatType.DateTime, "dd.MM.yyyy");
        BicimVer(nameof(Islem.Miktar), FormatType.Numeric, "#,##0.########");
        BicimVer(nameof(Islem.BirimFiyat), FormatType.Numeric, "#,##0.00######");
        BicimVer(nameof(Islem.Tutar), FormatType.Numeric, "#,##0.00");


        // Tür her varlık sınıfında yeniden tanımlandığı için tabloya bağlanamaz, değeri olayla verilir.
        GridColumn varlikTuru = SutunEkle(VarlikTuruAlani, "Tür", 100);
        varlikTuru.UnboundDataType = typeof(string);
        varlikTuru.Visible = false;
        Gorunum.CustomUnboundColumnData += (_, e) =>
        {
            if (e.IsGetData && e.Column == varlikTuru && e.Row is Islem islem)
                e.Value = islem.Varlik.Tur;
        };
        Gorunum.CustomColumnDisplayText += YaziyiDuzelt;

        // Aylara göre gruplanınca aynı aydaki işlemler birleşir, en yeni işlem hep üsttedir.
        GridColumn tarih = Gorunum.Columns[nameof(Islem.Tarih)];
        tarih.GroupInterval = ColumnGroupInterval.DateMonth;
        tarih.SortOrder = ColumnSortOrder.Descending;

        SuzmeyiAyarla();
        ToplamlariAyarla();
        GruplariAyarla();

        Gorunum.FocusedRowChanged += (_, _) => SecimDegisti?.Invoke();
        Gorunum.ColumnFilterChanged += (_, _) => SuzmeBitti();
        Gorunum.RowCellClick += (_, e) =>
        {
            if (e.Clicks == 2)
                IslemAcildi?.Invoke();
        };
    }

    // Tabloda seçili olan işlem. Tablo boşsa null döner.
    public Islem? SeciliIslem() => SeciliSatir();

    // Gruplama seçeneklerinin adları.
    public static IEnumerable<string> GruplamaAdlari => Gruplamalar.Keys;

    // İşlemleri adı verilen seçeneğe göre gruplar.
    public void Grupla(string ad)
    {
        Gorunum.BeginSort();
        try
        {
            Gorunum.ClearGrouping();
            Gorunum.ClearSorting();
            if (Gruplamalar[ad] is string alan)
                Gorunum.Columns[alan].GroupIndex = 0;

            // Gruplama kalkınca DevExpress sütunu görünür yapar, tür sütunu yine gizlenir.
            Gorunum.Columns[VarlikTuruAlani].Visible = false;

            // Grupların içi ve gruplanmamış liste yeniden eskiye sıralanır.
            Gorunum.Columns[nameof(Islem.Tarih)].SortOrder = ColumnSortOrder.Descending;
        }
        finally
        {
            Gorunum.EndSort();
        }

        Gorunum.ExpandAllGroups();
    }

    // Adında, sembolünde veya türünde verilen yazı geçen işlemleri bırakır. Yazı boşsa hepsi görünür.
    public void Ara(string metin)
    {
        _aranan = AramayaHazirla(metin.Trim());
        Gorunum.RefreshData();
        SuzmeBitti();
    }

    // Süzme bitince kalan grupları açar ve seçimin değiştiğini bildirir.
    private void SuzmeBitti()
    {
        Gorunum.ExpandAllGroups();
        SecimDegisti?.Invoke();
    }

    // Aranan yazıya uymayan satırları gizler.
    private void AramayaGoreGizle(object sender, RowFilterEventArgs e)
    {
        if (_aranan.Length == 0 || DataSource is not IReadOnlyList<Islem> islemler)
            return;

        Islem islem = islemler[e.ListSourceRow];
        string yazi = AramayaHazirla($"{islem.Varlik.Ad} {islem.Varlik.Sembol} {islem.Varlik.Tur} {TurYazisi(islem.Tur)}");
        if (Karsilastirma.IndexOf(yazi, _aranan, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
            return;

        e.Visible = false;
        e.Handled = true;
    }

    // Noktalı ve noktasız ı farkını kaldırır, böylece "altin" yazınca da altın bulunur.
    private static string AramayaHazirla(string yazi) => yazi.Replace('ı', 'i').Replace('I', 'i').Replace('İ', 'i');

    // Aramayı ve sütun başlıklarındaki süzme listelerini ayarlar.
    private void SuzmeyiAyarla()
    {
        Gorunum.CustomRowFilter += AramayaGoreGizle;
        Gorunum.OptionsCustomization.AllowFilter = true;

        // Hangi sütunun süzüldüğü başlıktaki huninin renginden anlaşılır, alttaki İngilizce filtre satırı gerekmez.
        Gorunum.OptionsView.ShowFilterPanelMode = ShowFilterPanelMode.Never;

        // Yalnızca listeden seçmenin anlamlı olduğu sütunlar süzülür.
        foreach (GridColumn sutun in Gorunum.Columns)
        {
            sutun.OptionsFilter.AllowFilter = SolaYasli(sutun.FieldName);
            sutun.OptionsFilter.FilterPopupMode = FilterPopupMode.CheckedList;
        }
    }

    // Tablonun altındaki toplamları ekler. Toplamlar yalnızca görünen işlemleri sayar.
    private void ToplamlariAyarla()
    {
        Gorunum.OptionsView.ShowFooter = true;
        Gorunum.Columns[AdAlani].Summary.Add(SummaryItemType.Count, AdAlani, "{0} işlem");

        // Alış ve satış birbirine eklenmesin diye tutarları ayrı toplanır.
        Gorunum.Columns[nameof(Islem.BirimFiyat)].Summary.Add(
            new GridColumnSummaryItem(SummaryItemType.Custom, nameof(Islem.Tutar), "Alış: {0:N2}") { Tag = IslemTuru.Alis });
        Gorunum.Columns[nameof(Islem.Tutar)].Summary.Add(
            new GridColumnSummaryItem(SummaryItemType.Custom, nameof(Islem.Tutar), "Satış: {0:N2}") { Tag = IslemTuru.Satis });
        Gorunum.CustomSummaryCalculate += TutariTopla;
        Gorunum.CustomDrawFooter += AltSatirZeminiCiz;
        Gorunum.CustomDrawFooterCell += ToplamCiz;
    }

    // Grup başlıklarının görünümünü ve yanında yazan işlem sayısını ayarlar.
    private void GruplariAyarla()
    {
        Gorunum.OptionsView.ShowGroupedColumns = true;
        Gorunum.GroupRowHeight = 40;
        Gorunum.GroupFormat = "{1}  {2}";
        Gorunum.GroupSummary.Add(SummaryItemType.Count, AdAlani, null, "({0} işlem)");
        Gorunum.Appearance.GroupRow.Font = Kalin;
        Gorunum.Appearance.GroupRow.ForeColor = Tema.Secili.Yazi;
        Gorunum.Appearance.GroupRow.BackColor = Tema.Secili.Zemin;
    }

    // Alt satırın zeminini kart rengiyle, üst çizgisini tablodaki çizgilerle aynı çizer.
    private static void AltSatirZeminiCiz(object sender, RowObjectCustomDrawEventArgs e)
    {
        using var zemin = new SolidBrush(Tema.Secili.Kart);
        using var kalem = new Pen(Tema.Secili.Cizgi);
        e.Graphics.FillRectangle(zemin, e.Bounds);
        e.Graphics.DrawLine(kalem, e.Bounds.Left, e.Bounds.Top, e.Bounds.Right, e.Bounds.Top);
        e.Handled = true;
    }

    // Toplamı sütunuyla aynı hizada yazar.
    private void ToplamCiz(object sender, FooterCellCustomDrawEventArgs e)
    {
        // Alt satırın hücreleri biraz dardır, yatay yer sütun başlığından alınır.
        Rectangle baslik = ((GridViewInfo)Gorunum.GetViewInfo()).ColumnsInfo[e.Column].Bounds;
        var alan = new Rectangle(baslik.X, e.Bounds.Y, baslik.Width, e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, e.Info.DisplayText, Kalin, IcAlan(alan), Tema.Secili.Yazi,
            SolaYasli(e.Column.FieldName) ? Sola : Saga);
        e.Handled = true;
    }

    // Bir toplam hücresi için yalnızca kendi türündeki işlemlerin tutarını toplar.
    private void TutariTopla(object sender, CustomSummaryEventArgs e)
    {
        if (e.Item is not GridSummaryItem { Tag: IslemTuru tur })
            return;

        if (e.SummaryProcess == CustomSummaryProcess.Start)
            e.TotalValue = 0m;
        else if (e.SummaryProcess == CustomSummaryProcess.Calculate && Gorunum.GetRow(e.RowHandle) is Islem islem && islem.Tur == tur)
            e.TotalValue = (decimal)e.TotalValue + islem.Tutar;
    }

    // Kodda Türkçe harfsiz yazılan alış ve satışı listelerde ve gruplarda doğru yazar.
    private static void YaziyiDuzelt(object sender, CustomColumnDisplayTextEventArgs e)
    {
        if (e.Value is IslemTuru tur)
            e.DisplayText = TurYazisi(tur);
    }

    // İşlem türünün ekranda ve dosyada görünen adı.
    private static string TurYazisi(IslemTuru tur) => tur == IslemTuru.Alis ? "Alış" : "Satış";

    // Tabloda görünen işlemleri Excel dosyası olarak kaydeder. Arama veya filtre varsa yalnızca kalanlar yazılır.
    public void ExceleAktar(string dosyaYolu)
    {
        var ayarlar = new XlsxExportOptionsEx
        {
            SheetName = "İşlemler",
            ExportType = ExportType.DataAware,

            // Seçim listeleri kapatılmazsa dosyaya ikinci bir sayfa eklenir.
            AllowLookupValues = DefaultBoolean.False,

            // Dosya düz bir liste olur, gruplar ve toplamlar yazılmaz.
            AllowGrouping = DefaultBoolean.False,
            ShowTotalSummaries = DefaultBoolean.False,
            ShowGroupSummaries = DefaultBoolean.False
        };

        // Alış ve satış kodda Türkçe harfsiz yazılır, dosyada doğru yazılışıyla görünür.
        ayarlar.CustomizeCell += e =>
        {
            if (e.AreaType != SheetAreaType.DataArea || e.ColumnFieldName != nameof(Islem.Tur))
                return;

            e.Value = e.Value?.ToString() == nameof(IslemTuru.Alis) ? "Alış" : "Satış";
            e.Handled = true;
        };
        Gorunum.ExportToXlsx(dosyaYolu, ayarlar);
    }

    // Bir sütunun dosyadaki sayı veya tarih biçimini belirler.
    private void BicimVer(string alan, FormatType tur, string bicim)
    {
        Gorunum.Columns[alan].DisplayFormat.FormatType = tur;
        Gorunum.Columns[alan].DisplayFormat.FormatString = bicim;
    }

    // Tarih, varlık ve işlem türü sola yaslıdır.
    protected override bool SolaYasli(string alan) => alan is nameof(Islem.Tarih) or AdAlani or nameof(Islem.Tur);

    // Hücreyi sütununa göre çizer.
    protected override void HucreCiz(Graphics cizim, string alan, Rectangle hucre, Islem islem)
    {
        switch (alan)
        {
            case nameof(Islem.Tarih):
                TextRenderer.DrawText(cizim, $"{islem.Tarih:dd.MM.yyyy}", Normal, IcAlan(hucre), Tema.Secili.Yazi, Sola);
                break;
            case AdAlani:
                VarlikCiz(cizim, hucre, islem.Varlik);
                break;
            case nameof(Islem.Tur):
                TurCiz(cizim, hucre, islem.Tur);
                break;
            case nameof(Islem.Miktar):
                SayiCiz(cizim, hucre, Bicim.Miktar(islem.Miktar, islem.Varlik.Birim), Normal);
                break;
            case nameof(Islem.BirimFiyat):
                SayiCiz(cizim, hucre, Bicim.Fiyat(islem.BirimFiyat), Normal);
                break;
            case nameof(Islem.Tutar):
                SayiCiz(cizim, hucre, $"{islem.Tutar:N2}", Kalin);
                break;
        }
    }

    // Alışı mavi, satışı gri etiketle gösterir. Kâr ve zararla karışmasın diye yeşil ve kırmızı kullanılmaz.
    private void TurCiz(Graphics cizim, Rectangle hucre, IslemTuru tur)
    {
        string metin = TurYazisi(tur);
        int yukseklik = LogicalToDeviceUnits(24);
        var etiket = new Rectangle(IcAlan(hucre).X, hucre.Y + (hucre.Height - yukseklik) / 2,
            EtiketGenisligi(metin) + LogicalToDeviceUnits(8), yukseklik);

        EtiketCiz(cizim, etiket, metin, tur == IslemTuru.Alis ? Color.White : Tema.Secili.Yazi,
            tur == IslemTuru.Alis ? Tema.Vurgu : Tema.Secili.Cizgi);
    }
}
